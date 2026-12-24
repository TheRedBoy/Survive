$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$assetPath = Join-Path $PSScriptRoot '../../ArtReview/StreetSidewalk-v1.png'
$image = [System.Drawing.Bitmap]::new((Resolve-Path -LiteralPath $assetPath).Path)
try {
    if ($image.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid) {
        throw 'Street and sidewalk candidate must decode as PNG.'
    }
    if ($image.Width -ne 2172 -or $image.Height -ne 724) {
        throw "Expected 2172 x 724 pixels. Got $($image.Width) x $($image.Height)."
    }
    if (-not [System.Drawing.Image]::IsAlphaPixelFormat($image.PixelFormat)) {
        throw 'Street and sidewalk candidate must have an alpha channel.'
    }

    $stripTop = 625
    $transparentBackgroundPixels = 0
    $visibleStripPixels = 0
    for ($y = 0; $y -lt $image.Height; $y++) {
        for ($x = 0; $x -lt $image.Width; $x++) {
            $alpha = $image.GetPixel($x, $y).A
            if ($y -lt $stripTop -and $alpha -eq 0) {
                $transparentBackgroundPixels++
            }
            elseif ($y -ge $stripTop -and $alpha -ge 240) {
                $visibleStripPixels++
            }
        }
    }

    # Allow edge antialiasing and the faint alpha residue in this review candidate.
    $backgroundPixels = $image.Width * $stripTop
    $stripPixels = $image.Width * ($image.Height - $stripTop)
    if ($transparentBackgroundPixels -lt 0.95 * $backgroundPixels) {
        throw "Expected at least 95% fully transparent background. Got $transparentBackgroundPixels of $backgroundPixels pixels."
    }
    if ($visibleStripPixels -lt 0.95 * $stripPixels) {
        throw "Expected alpha >= 240 for at least 95% of the strip. Got $visibleStripPixels of $stripPixels pixels."
    }

    Write-Output "PASS StreetSidewalk-v1.png (2172 x 724, alpha channel, $transparentBackgroundPixels transparent background pixels, $visibleStripPixels visible strip pixels)"
}
finally {
    $image.Dispose()
}
