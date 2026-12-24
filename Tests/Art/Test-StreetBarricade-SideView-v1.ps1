param([switch] $GeometryJson)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$file = Resolve-Path (Join-Path $PSScriptRoot '../../ArtReview/StreetBarricade-SideView-v1.png')
$sprite = [Drawing.Bitmap]::new($file.Path)
try {
    if ($sprite.RawFormat.Guid -ne [Drawing.Imaging.ImageFormat]::Png.Guid -or
        -not [Drawing.Image]::IsAlphaPixelFormat($sprite.PixelFormat)) {
        throw 'Expected a decodable PNG with alpha.'
    }

    $topByColumn = [int[]]::new($sprite.Width)
    $bottomByColumn = [int[]]::new($sprite.Width)
    $solid = 0
    $clear = 0
    for ($x = 0; $x -lt $sprite.Width; $x++) {
        $topByColumn[$x] = -1
        for ($y = 0; $y -lt $sprite.Height; $y++) {
            $alpha = $sprite.GetPixel($x, $y).A
            if ($alpha -le 1) { $clear++ }
            if ($alpha -gt 1 -and ($x -eq 0 -or $x -eq ($sprite.Width - 1) -or
                $y -eq 0 -or $y -eq ($sprite.Height - 1))) {
                throw "Expected a clear exterior border at ($x, $y)."
            }
            if ($alpha -lt 128) { continue }
            $solid++
            if ($topByColumn[$x] -eq -1) { $topByColumn[$x] = $y }
            $bottomByColumn[$x] = $y
        }
    }
    $area = $sprite.Width * $sprite.Height
    if ($solid -lt 0.25 * $area -or $clear -lt 0.15 * $area) {
        throw 'Expected a substantial silhouette and visible transparent padding.'
    }
    $left = [Array]::FindIndex($topByColumn, [Predicate[int]]{ param($y) $y -ge 0 })
    $right = [Array]::FindLastIndex($topByColumn, [Predicate[int]]{ param($y) $y -ge 0 })
    $top = ($topByColumn[$left..$right] | Measure-Object -Minimum).Minimum
    $bottom = ($bottomByColumn[$left..$right] | Measure-Object -Maximum).Maximum
    $pixelWidth = $right - $left + 1
    $pixelHeight = $bottom - $top + 1
    $first = [int]($left + 0.15 * $pixelWidth)
    $last = [int]($right - 0.15 * $pixelWidth)
    $crest = $topByColumn[$first..$last] | Measure-Object -Minimum -Maximum
    $base = $bottomByColumn[$first..$last] | Measure-Object -Minimum -Maximum
    if ($crest.Minimum -lt 0 -or $crest.Maximum - $crest.Minimum -gt 0.025 * $pixelHeight -or
        $base.Maximum - $base.Minimum -gt 0.025 * $pixelHeight -or $bottom - $base.Minimum -gt 0.03 * $pixelHeight) {
        throw "Expected level central crown and ground contact. Crown $($crest.Minimum)–$($crest.Maximum); base $($base.Minimum)–$($base.Maximum), lowest pixel $bottom."
    }

    # Native landmarks from FiveSteps-v1 and its aim guide. Art bounds come
    # from the candidate silhouette. All artwork in the preview uses 66 px/unit.
    $pixelsPerUnit = 66.0
    $streetY = 620.0
    $floorY = 587.0
    $muzzleX = 584.0
    $muzzleY = $floorY - 62
    $lastTreadRight = 695.0
    $barricadeX = 700.0
    $worldHeight = 0.685
    $barricadeHeight = $worldHeight * $pixelsPerUnit
    $scale = $barricadeHeight / $pixelHeight
    $barricadeWidth = $pixelWidth * $scale
    $zombie = @{ Left = 159; Top = 88; Width = 865; Height = 1155; HandX = 269; HandY = 846; TorsoX = 655; TorsoY = 460 }
    $zombieHeight = 1.05 * $pixelsPerUnit
    $zombieScale = $zombieHeight / $zombie.Height
    $handY = $streetY - $zombieHeight + ($zombie.HandY - $zombie.Top) * $zombieScale
    $contactRow = $top + [int](($handY - ($streetY - $barricadeHeight)) / $scale)
    $contactColumn = $right
    while ($contactColumn -ge $left -and $sprite.GetPixel($contactColumn, $contactRow).A -lt 128) {
        $contactColumn--
    }
    if ($contactColumn -lt $left) { throw 'Expected solid barricade at contact height.' }
    $attackEdge = $barricadeX + ($contactColumn - $left + 1) * $scale
    $zombieX = $attackEdge - ($zombie.HandX - $zombie.Left) * $zombieScale
    $targetX = $zombieX + ($zombie.TorsoX - $zombie.Left) * $zombieScale
    $targetY = $streetY - $zombieHeight + ($zombie.TorsoY - $zombie.Top) * $zombieScale
    $minGap = [double]::PositiveInfinity
    for ($x = $left; $x -le $right; $x++) {
        if ($topByColumn[$x] -lt 0) { continue }
        $previewX = $barricadeX + ($x - $left + 0.5) * $scale
        $aimY = $muzzleY + ($targetY - $muzzleY) * ($previewX - $muzzleX) / ($targetX - $muzzleX)
        $silhouetteY = $streetY - $barricadeHeight + ($topByColumn[$x] - $top) * $scale
        if ($silhouetteY - $aimY -lt $minGap) {
            $minGap = $silhouetteY - $aimY
            $gapX = $previewX
            $gapTop = $aimY
        }
    }
    if ($barricadeX -le $lastTreadRight -or $targetY -le $muzzleY -or $targetX -le $attackEdge -or
        $barricadeWidth / $pixelsPerUnit -lt 1.15 -or $barricadeWidth / $pixelsPerUnit -gt 1.30 -or
        $handY -lt ($streetY - $barricadeHeight) -or $handY -ge $streetY -or $minGap -lt 5) {
        throw ("Preview fit fails. Width {0:N3} units, silhouette gap {1:N1} px." -f ($barricadeWidth / $pixelsPerUnit), $minGap)
    }
    if ($GeometryJson) {
        @{ Pixels = @{ Left = $left; Top = $top; Width = $pixelWidth; Height = $pixelHeight }
           MuzzleX = $muzzleX; MuzzleY = $muzzleY; StreetY = $streetY; FloorY = $floorY
           BarricadeX = $barricadeX; BarricadeWidth = $barricadeWidth; BarricadeHeight = $barricadeHeight
           AttackEdge = $attackEdge; TargetX = $targetX; TargetY = $targetY; HandY = $handY
           Zombie = $zombie; ZombieX = $zombieX; ZombieHeight = $zombieHeight; MinGap = $minGap
           GapX = $gapX; GapTop = $gapTop
           PixelsPerUnit = $pixelsPerUnit } | ConvertTo-Json
    } else {
        "PASS PNG $($sprite.Width) x $($sprite.Height); clear exterior; level crown and base; visible box $pixelWidth x $pixelHeight px."
        'PASS placement {0:F3} W × {1:F3} H units; attack edge x={2:F1}; minimum closest-shot gap {3:F1} px ({4:F3} units).' -f
            ($barricadeWidth / $pixelsPerUnit), $worldHeight, $attackEdge, $minGap, ($minGap / $pixelsPerUnit)
    }
} finally {
    $sprite.Dispose()
}
