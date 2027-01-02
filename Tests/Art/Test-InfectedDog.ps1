$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$folder = Join-Path $PSScriptRoot '../../Assets/Features/Enemies/InfectedDog/Frames'
$hashes = @()
$guids = @()
$reach = @()
foreach ($action in 'run', 'bite') {
    $width = if ($action -eq 'bite') { 560 } else { 512 }
    $pivotX = if ($action -eq 'bite') { '0.45714286' } else { '0.5' }
    $frames = @(Get-ChildItem "$folder/dog_${action}_*.png" | Sort-Object Name)
    if ($frames.Count -ne 16) { throw "Expected 16 $action frames." }

    for ($i = 1; $i -le 16; $i++) {
        $frame = $frames[$i - 1]
        if ($frame.Name -ne ('dog_{0}_{1:D2}.png' -f $action, $i)) { throw "Missing $action pose $i." }
        $hashes += (Get-FileHash $frame.FullName).Hash
        $meta = Get-Content "$($frame.FullName).meta" -Raw
        if ($meta -notmatch 'spritePixelsToUnits: 335\b' -or
            !$meta.Contains("spritePivot: {x: $pivotX, y: 0.05}") -or
            $meta -notmatch 'alignment: 9\b' -or
            $meta -notmatch '(?m)^guid: ([0-9a-f]{32})\r?$') {
            throw "Unexpected import settings for $frame."
        }
        $guids += $Matches[1]

        $image = [Drawing.Bitmap]::new($frame.FullName)
        try {
            if ($image.Width -ne $width -or $image.Height -ne 320) { throw "Invalid canvas for $frame." }
            $sole = @()
            for ($x = 0; $x -lt $width; $x++) {
                if ($image.GetPixel($x, 302).A -ge 128) { $sole += $x }
                if ($image.GetPixel($x, 0).A -or $image.GetPixel($x, 305).A) {
                    throw "Clipped ears or paw below ground in $frame."
                }
            }
            for ($y = 0; $y -lt 320; $y++) {
                if ($image.GetPixel(0, $y).A -or $image.GetPixel($width - 1, $y).A) { throw "Clipped $frame." }
            }

            if ($action -eq 'bite') {
                if ($i -eq 1) { $stance = $sole -join ',' }
                if ($sole.Count -lt 60 -or ($sole -join ',') -ne $stance) { throw "Paws moved in $frame." }
                $right = $width - 1
                while ($right -gt 400) {
                    for ($y = 60; $y -lt 220; $y++) {
                        if ($image.GetPixel($right, $y).A -ge 128) { break }
                    }
                    if ($y -lt 220) { break }
                    $right--
                }
                $reach += $right
            }
            else {
                # Each planted paw moves back by 1/16 of the 512 px stride.
                if ($i -in 3, 11) { $toe = $sole[-1] }
                if ($i -in 4, 5, 6, 12, 13, 14) {
                    $toe -= 32
                    if ([Math]::Abs($sole[-1] - $toe) -gt 1) { throw "Sliding paw in $frame." }
                }
                if ($i -in 8, 16 -and $sole.Count) { throw "Missing suspension phase in $frame." }
            }
        }
        finally { $image.Dispose() }
    }
}

if (($hashes | Sort-Object -Unique).Count -ne 32 -or ($guids | Sort-Object -Unique).Count -ne 32) {
    throw 'Repeated pose or sprite GUID.'
}
if ([Math]::Abs($reach[5] - 554) -gt 1 -or $reach[5] -ne ($reach | Measure-Object -Maximum).Maximum -or
    $reach[5] - $reach[2] -lt 120 -or [Math]::Abs($reach[15] - 450) -gt 3) {
    throw "Expected a crouch, maximum reach on frame 06 and return to rest. Got $reach."
}
Write-Output 'Passed 32 Infected Dog frames, import settings, stride, suspension, planted bite and frame 06 reach.'
