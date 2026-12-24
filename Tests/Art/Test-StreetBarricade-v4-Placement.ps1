param([switch] $GeometryJson)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$scene = Get-Content -Raw (Join-Path $root 'Assets/Scenes/ShelterDefense.unity')

function Get-SceneBlock([int] $Id) {
    $match = [regex]::Match($scene, "(?ms)^--- !u!\d+ &$Id\r?$.*?(?=^---|\z)")
    if (-not $match.Success) { throw "Scene block $Id is missing." }
    return $match.Value
}

function Get-Pair([string] $Block, [string] $Field) {
    $match = [regex]::Match($Block, "(?m)^  ${Field}: \{x: (-?[\d.]+), y: (-?[\d.]+)")
    if (-not $match.Success) { throw "Scene field $Field is missing." }
    return @{ X = [double]$match.Groups[1].Value; Y = [double]$match.Groups[2].Value }
}

function Get-WorldPosition([int] $Id) {
    $world = @{ X = 0.0; Y = 0.0 }
    while ($Id -ne 0) {
        $block = Get-SceneBlock $Id
        $position = Get-Pair $block 'm_LocalPosition'
        if ($block -notmatch 'm_LocalRotation: \{x: 0, y: 0, z: 0, w: 1\}' -or
            $block -notmatch 'm_LocalScale: \{x: 1, y: 1, z: 1\}') {
            throw "Transform $Id is no longer translation-only."
        }
        $world.X += $position.X
        $world.Y += $position.Y
        $Id = [int]([regex]::Match($block, 'm_Father: \{fileID: (\d+)\}').Groups[1].Value)
    }
    return $world
}

$combat = Get-SceneBlock 9002
$pivotId = [int]([regex]::Match($combat, '_defenderAimPivot: \{fileID: (\d+)\}').Groups[1].Value)
$templateId = [int]([regex]::Match($combat, '_zombieTemplate: \{fileID: (\d+)\}').Groups[1].Value)
$templateObjectId = [int]([regex]::Match((Get-SceneBlock $templateId), 'm_GameObject: \{fileID: (\d+)\}').Groups[1].Value)
$templateTransformId = [int]([regex]::Match((Get-SceneBlock $templateObjectId), 'component: \{fileID: (\d+)\}').Groups[1].Value)
$aim = Get-WorldPosition $pivotId
$stop = Get-WorldPosition $templateTransformId
$offset = Get-Pair $combat '_enemyAimOffset'
$range = [double]([regex]::Match($combat, '_defenderRange: ([\d.]+)').Groups[1].Value)
$spawn = [double]([regex]::Match($combat, '_spawnX: (-?[\d.]+)').Groups[1].Value)
$defender = Get-WorldPosition 7451
$anchor = Get-WorldPosition 8261
$foot = Get-SceneBlock 8291
$footPosition = Get-Pair $foot 'm_LocalPosition'
$width = (Get-Pair $foot 'm_LocalScale').X

# Visible v4 bounds at alpha >= 128, inclusive.
$pixels = @{ X = 199; Y = 119; Width = 1271; Height = 695 }
$height = $width * $pixels.Height / $pixels.Width
$left = $anchor.X + $footPosition.X - $width / 2
$right = $left + $width
$bottom = $anchor.Y
$top = $bottom + $height
$closestX = $stop.X + $offset.X
$targetY = $stop.Y + $offset.Y
$verticalDelta = $targetY - $aim.Y
$farthestX = [Math]::Min($spawn + $offset.X, $aim.X + [Math]::Sqrt($range * $range - $verticalDelta * $verticalDelta))
if ($aim.X -ge $left -or $right -ge $closestX -or $closestX -gt $farthestX -or $verticalDelta -ge 0) {
    throw 'The preview requires a rightward ground lane and a torso target below the pivot.'
}

# For a constant target height below the pivot, the line rises across the
# barricade as target distance increases. Each line is lowest at the right edge.
$lowestLineY = $aim.Y + $verticalDelta * ($right - $aim.X) / ($closestX - $aim.X)
$clearance = $lowestLineY - $top
if ($clearance -lt 0.12 -or $top -ge ($defender.Y + 1.16)) {
    throw "The chosen barricade silhouette lacks clearance. Minimum gap: $clearance world units."
}

if ($GeometryJson) {
    @{ Aim = $aim; Stop = $stop; Defender = $defender; ClosestX = $closestX; TargetY = $targetY
       FarthestX = $farthestX; Left = $left; Right = $right; Top = $top; Bottom = $bottom
       Width = $width; Height = $height; Clearance = $clearance; Pixels = $pixels } | ConvertTo-Json
    return
}

'PASS v4 placement: {0:F3} x {1:F3} world units; x=[{2:F3}, {3:F3}]; baseline y={4:F3}; torso x=[{5:F3}, {6:F3}]; minimum gap={7:F3} world units.' -f
    $width, $height, $left, $right, $bottom, $closestX, $farthestX, $clearance
