$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$walker = Join-Path $PSScriptRoot '../../Assets/Features/Enemies/Walker'
$frames = @(Get-ChildItem "$walker/Frames/walker_walk_*.png" | Sort-Object Name)
if ($frames.Count -ne 24) { throw 'Expected two 12-frame steps.' }

$guids = @()
$hashes = @()
$previousTop = $null
$referenceSole = $null
for ($index = 0; $index -lt $frames.Count; $index++) {
    $frame = $frames[$index]
    if ($frame.Name -ne ('walker_walk_{0:D2}.png' -f ($index + 1))) {
        throw "Unexpected frame $($frame.Name)."
    }
    $hashes += (Get-FileHash $frame.FullName).Hash
    $meta = Get-Content "$($frame.FullName).meta" -Raw
    if ($meta -notmatch '(?m)^guid: ([0-9a-f]{32})\r?$') {
        throw "Missing GUID for $($frame.Name)."
    }
    $guids += $Matches[1]
    if ($meta -notmatch 'spritePixelsToUnits: 335\b' -or
        $meta -notmatch 'spritePivot: \{x: 0\.5, y: 0\.035714287\}' -or
        $meta -notmatch 'alignment: 9\b') {
        throw "Unexpected import settings for $($frame.Name)."
    }

    $image = [Drawing.Bitmap]::new($frame.FullName)
    try {
        if ($image.RawFormat.Guid -ne [Drawing.Imaging.ImageFormat]::Png.Guid -or
            $image.Width -ne 608 -or $image.Height -ne 448 -or
            -not [Drawing.Image]::IsAlphaPixelFormat($image.PixelFormat)) {
            throw "Expected a 608 x 448 PNG with alpha for $($frame.Name)."
        }

        $contact = @()
        for ($x = 0; $x -lt $image.Width; $x++) {
            if ($image.GetPixel($x, 431).A -ge 128) { $contact += $x }
            for ($y = 432; $y -lt $image.Height; $y++) {
                if ($image.GetPixel($x, $y).A -ge 128) {
                    throw "Foot below ground in $($frame.Name)."
                }
            }
        }
        if ($contact.Count -eq 0) { throw "Floating pose in $($frame.Name)." }

        # Both boots touch down at the beginning of each step. During the
        # flat part of the stance the sole travels 15 px per frame.
        $phase = $index % 12
        if ($phase -eq 0 -and ($contact[-1] - $contact[0]) -lt 90) {
            throw "Expected two separated boots in $($frame.Name)."
        }
        if ($phase -eq 2) { $referenceSole = $contact[0] }
        if ($phase -ge 2 -and $phase -le 9 -and
            [Math]::Abs($contact[0] + 15 * ($phase - 2) - $referenceSole) -gt 1) {
            throw "Planted foot slides in $($frame.Name)."
        }

        $top = 0
        while ($top -lt 60 -and $image.GetPixel(400, $top).A -lt 128) { $top++ }
        if ($top -lt 35 -or $top -gt 55 -or
            ($null -ne $previousTop -and [Math]::Abs($top - $previousTop) -gt 5)) {
            throw "Unexpected head position in $($frame.Name)."
        }
        if ($index -eq 0) { $firstTop = $top }
        $previousTop = $top
    }
    finally {
        $image.Dispose()
    }
}
if ([Math]::Abs($previousTop - $firstTop) -gt 5) { throw 'Head jumps at loop boundary.' }
if (($guids | Sort-Object -Unique).Count -ne 24 -or ($hashes | Sort-Object -Unique).Count -ne 24) {
    throw 'Repeated GUID or pose.'
}

$animation = Get-Content "$walker/WalkerAnimationSet.asset" -Raw
$atlas = Get-Content "$walker/WalkerAtlas.spriteatlasv2" -Raw
foreach ($references in @(($animation -split '_walkStride:')[0], $atlas)) {
    $entries = [regex]::Matches($references, 'fileID: 21300000, guid: ([0-9a-f]{32})')
    for ($index = 0; $index -lt 24; $index++) {
        if ($entries[$index].Groups[1].Value -ne $guids[$index]) {
            throw "Incorrect walk reference at frame $($index + 1)."
        }
    }
}
Write-Output 'Passed 24 Walker poses, two 180 px steps, grounding, import settings and ordered references.'
