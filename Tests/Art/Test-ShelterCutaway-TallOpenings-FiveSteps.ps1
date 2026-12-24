$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$art = Join-Path $PSScriptRoot '../../ArtReview'
$base = [Drawing.Bitmap]::new((Resolve-Path "$art/ShelterCutaway-NarrowOpenings-v2.png").Path)
$image = [Drawing.Bitmap]::new((Resolve-Path "$art/ShelterCutaway-TallOpenings-FiveSteps-v1.png").Path)
try {
    if ($image.RawFormat.Guid -ne [Drawing.Imaging.ImageFormat]::Png.Guid -or
        $image.Width -ne 755 -or $image.Height -ne 663) {
        throw 'Expected a 755 x 663 PNG.'
    }

    $windows = @(
        @{ Floor = 233; Top = 140; Sill = 202; Height = 62 }
        @{ Floor = 350; Top = 268; Sill = 328; Height = 60 }
        @{ Floor = 465; Top = 384; Sill = 444; Height = 60 }
    )
    foreach ($window in $windows) {
        for ($y = $window.Top; $y -lt $window.Sill; $y++) {
            $purple = $base.GetPixel(620, $y)
            for ($x = 586; $x -le 608; $x++) {
                if ($image.GetPixel($x, $y).ToArgb() -ne $purple.ToArgb() -or $purple.A -ne 255) {
                    throw "Expected the source backdrop in the opening at ($x, $y)."
                }
            }
        }
        foreach ($y in ($window.Top - 1), $window.Sill) {
            $brick = $image.GetPixel(595, $y)
            if ($brick.R -lt 100 -or $brick.R - $brick.B -lt 25) {
                throw "Expected structural brick bounding the opening at y=$y."
            }
        }
        $muzzleY = $window.Floor - 62
        $slope = (579 - $muzzleY) / (1000 - 584)
        $lintelClearance = ($muzzleY + (586 - 584) * $slope) - $window.Top
        $sillClearance = $window.Sill - ($muzzleY + (609 - 584) * $slope)
        if ($window.Sill - $window.Top -ne $window.Height -or
            $lintelClearance -lt 5 -or $sillClearance -lt 5) {
            throw "Measurements failed for floor baseline $($window.Floor)."
        }
        Write-Output ('PASS Floor y={0}: 23 x {1} px opening, outer sill clearance {2:N1} px.' -f
            $window.Floor, $window.Height, $sillClearance)
    }

    for ($y = 0; $y -lt 601; $y++) {
        for ($x = 0; $x -lt 685; $x++) {
            if (($x -ge 670 -and $y -lt 12) -or ($x -ge 610 -and $y -ge 587)) { continue }
            if ($x -ge 586 -and $x -le 608 -and (
                ($y -ge 140 -and $y -lt 202) -or ($y -ge 268 -and $y -lt 328) -or
                ($y -ge 384 -and $y -lt 444))) { continue }
            if ($image.GetPixel($x, $y).ToArgb() -ne $base.GetPixel($x, $y).ToArgb()) {
                throw "Unexpected source pixel change at ($x, $y)."
            }
        }
    }
    Write-Output 'PASS Exact v2 building and doorway match outside the three opening bands.'

    $treads = @(587, 594, 600, 607, 613, 620)
    $treadColor = [Drawing.Color]::FromArgb(190, 153, 129).ToArgb()
    $streetColor = [Drawing.Color]::FromArgb(112, 101, 110).ToArgb()
    for ($step = 0; $step -lt 5; $step++) {
        $left = 610 + 17 * $step
        $rise = $treads[$step + 1] - $treads[$step]
        if ($rise -lt 6 -or $rise -gt 7) { throw "Nonuniform riser at step $($step + 1)." }
        for ($x = $left; $x -lt $left + 17; $x++) {
            if ($image.GetPixel($x, $treads[$step]).ToArgb() -ne $treadColor -or
                $image.GetPixel($x, ($treads[$step] - 1)).ToArgb() -ne $base.GetPixel([Math]::Min($x, 684), ($treads[$step] - 1)).ToArgb() -and $x -lt 685) {
                throw "Expected a horizontal exposed tread at step $($step + 1), x=$x."
            }
        }
    }
    for ($x = 0; $x -lt $image.Width; $x++) {
        if ($image.GetPixel($x, 620).ToArgb() -ne $streetColor) {
            throw "Broken shared street baseline at x=$x."
        }
    }
    Write-Output 'PASS Five 17 px treads descend 33 px in 6–7 px raster risers to the shared street.'
}
finally {
    $image.Dispose()
    $base.Dispose()
}
