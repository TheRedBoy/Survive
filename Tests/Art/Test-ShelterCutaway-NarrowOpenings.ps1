param([string] $AnnotatedSource)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$candidatePath = Join-Path $PSScriptRoot '../../ArtReview/ShelterCutaway-NarrowOpenings-v1.png'
$image = [Drawing.Bitmap]::new((Resolve-Path -LiteralPath $candidatePath).Path)
$source = $null
try {
    if ($image.RawFormat.Guid -ne [Drawing.Imaging.ImageFormat]::Png.Guid -or
        $image.Width -ne 685 -or $image.Height -ne 663) {
        throw 'Expected a 685 x 663 PNG cropped to the reference image.'
    }

    # Coordinates are in the candidate, six rows above their source positions.
    $gaps = @(
        @{ Floor = 4; Top = 153; Bottom = 200; WallAbove = 143; WallBelow = 212 }
        @{ Floor = 3; Top = 278; Bottom = 311; WallAbove = 269; WallBelow = 333 }
        @{ Floor = 2; Top = 389; Bottom = 429; WallAbove = 376; WallBelow = 445 }
        @{ Floor = 1; Top = 507; Bottom = 578; WallAbove = 494; WallBelow = 581 }
    )
    foreach ($gap in $gaps) {
        for ($y = $gap.Top; $y -le $gap.Bottom; $y++) {
            $backdrop = $image.GetPixel(620, $y)
            for ($x = 587; $x -le 608; $x++) {
                $pixel = $image.GetPixel($x, $y)
                if ($pixel.A -ne 255 -or $pixel.B -lt $pixel.R + 20 -or
                    [Math]::Abs($pixel.R - $backdrop.R) -gt 4 -or
                    [Math]::Abs($pixel.G - $backdrop.G) -gt 4 -or
                    [Math]::Abs($pixel.B - $backdrop.B) -gt 4) {
                    throw "Floor $($gap.Floor) gap must match the purple backdrop at ($x, $y)."
                }
            }
        }
        foreach ($y in $gap.WallAbove, $gap.WallBelow) {
            $brick = $image.GetPixel(595, $y)
            if ($brick.A -ne 255 -or $brick.R -lt 135 -or $brick.R - $brick.B -lt 35) {
                throw "Floor $($gap.Floor) must retain brick above and below the gap."
            }
        }
        Write-Output "PASS Floor $($gap.Floor) gap is opaque purple and neighboring brick remains."
    }

    for ($y = 149; $y -lt 590; $y++) {
        for ($x = 568; $x -lt $image.Width; $x++) {
            $pixel = $image.GetPixel($x, $y)
            if ($pixel.R -gt 140 -and $pixel.R -gt 3.2 * $pixel.G -and $pixel.R -gt 3.2 * $pixel.B) {
                throw "Found red markup at ($x, $y)."
            }
        }
    }
    Write-Output 'PASS No saturated guide or arrow pixels remain in the annotation area.'

    if ($AnnotatedSource) {
        $source = [Drawing.Bitmap]::new((Resolve-Path -LiteralPath $AnnotatedSource).Path)
        for ($y = 0; $y -lt $image.Height; $y++) {
            for ($x = 0; $x -lt $image.Width; $x++) {
                if ($x -ge 567 -and $y -ge 143 -and $y -le 594) { continue }
                if ($image.GetPixel($x, $y).ToArgb() -ne $source.GetPixel($x, ($y + 6)).ToArgb()) {
                    throw "Reference pixel changed outside the edit and annotation area at ($x, $y)."
                }
            }
        }
        Write-Output 'PASS All pixels outside the edit and annotation area match the reference crop.'
    }
}
finally {
    if ($source) { $source.Dispose() }
    $image.Dispose()
}
