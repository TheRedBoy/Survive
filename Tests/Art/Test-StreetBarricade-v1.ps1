$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$assetPath = Join-Path $PSScriptRoot '../../ArtReview/StreetBarricade-v1.png'
$image = [System.Drawing.Bitmap]::new((Resolve-Path -LiteralPath $assetPath).Path)
try {
    if ($image.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid) {
        throw 'Street barricade candidate must decode as PNG.'
    }
    if ($image.Width -ne 1312 -or $image.Height -ne 1199) {
        throw "Expected 1312 x 1199 pixels. Got $($image.Width) x $($image.Height)."
    }
    if (-not [System.Drawing.Image]::IsAlphaPixelFormat($image.PixelFormat)) {
        throw 'Street barricade candidate must have an alpha channel.'
    }

    $transparentPixels = 0
    $artworkPixels = 0
    for ($y = 0; $y -lt $image.Height; $y++) {
        for ($x = 0; $x -lt $image.Width; $x++) {
            $alpha = $image.GetPixel($x, $y).A
            if ($alpha -eq 0) {
                $transparentPixels++
            }
            elseif ($alpha -ge 250) {
                $artworkPixels++
            }
        }
    }

    # Require meaningful background and artwork coverage, even if edge pixels change.
    $minimumCoverage = $image.Width * $image.Height * 0.1
    if ($transparentPixels -lt $minimumCoverage -or $artworkPixels -lt $minimumCoverage) {
        throw "Expected at least 10% fully transparent pixels and 10% pixels with alpha >= 250. Got $transparentPixels transparent and $artworkPixels artwork pixels."
    }

    Write-Output "PASS StreetBarricade-v1.png (1312 x 1199, alpha channel, $transparentPixels transparent and $artworkPixels artwork pixels)"
}
finally {
    $image.Dispose()
}