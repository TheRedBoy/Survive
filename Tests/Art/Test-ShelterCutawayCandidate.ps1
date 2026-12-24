$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$candidatePath = Join-Path $PSScriptRoot '../../ArtReview/ShelterCutaway.png'
$bitmap = [System.Drawing.Bitmap]::new((Resolve-Path -LiteralPath $candidatePath).Path)

try {
    if ($bitmap.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid) {
        throw 'Shelter cutaway candidate must decode as PNG.'
    }

    if ($bitmap.Width -ne 1295 -or $bitmap.Height -ne 1214) {
        throw "Expected 1295 x 1214 pixels. Got $($bitmap.Width) x $($bitmap.Height)."
    }

    if (-not [System.Drawing.Image]::IsAlphaPixelFormat($bitmap.PixelFormat)) {
        throw 'Shelter cutaway candidate must have an alpha channel.'
    }

    # Sample the exterior and the four street-facing openings.
    $transparentPoints = @(
        @{ Name = 'Exterior'; X = 0; Y = 0 }
        @{ Name = 'Top floor opening'; X = 1100; Y = 420 }
        @{ Name = 'Third floor opening'; X = 1100; Y = 630 }
        @{ Name = 'Second floor opening'; X = 1100; Y = 840 }
        @{ Name = 'Ground floor door'; X = 1080; Y = 1060 }
    )
    foreach ($point in $transparentPoints) {
        if ($bitmap.GetPixel($point.X, $point.Y).A -ne 0) {
            throw "Expected full transparency at $($point.Name) ($($point.X), $($point.Y))."
        }
    }

    # Require broad artwork coverage so isolated opaque pixels cannot pass.
    $opaqueSamples = 0
    for ($y = 4; $y -lt $bitmap.Height; $y += 8) {
        for ($x = 4; $x -lt $bitmap.Width; $x += 8) {
            if ($bitmap.GetPixel($x, $y).A -ge 250) {
                $opaqueSamples++
            }
        }
    }

    if ($opaqueSamples -lt 10000) {
        throw "Expected at least 10000 near-opaque artwork samples. Got $opaqueSamples."
    }

    Write-Output "PASS ShelterCutaway.png (1295 x 1214, alpha channel, five transparent points, $opaqueSamples near-opaque artwork samples)."
}
finally {
    $bitmap.Dispose()
}
