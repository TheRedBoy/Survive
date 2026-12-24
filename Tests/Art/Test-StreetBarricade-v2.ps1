param(
    [ValidateSet('StreetBarricade-v2.png', 'StreetBarricade-v3.png', 'StreetBarricade-v4.png')]
    [string] $Candidate = 'StreetBarricade-v2.png'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$assetPath = Join-Path $PSScriptRoot "../../ArtReview/$Candidate"
$image = [System.Drawing.Bitmap]::new((Resolve-Path -LiteralPath $assetPath).Path)
try {
    if ($image.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid) {
        throw 'Street barricade candidate must decode as PNG.'
    }
    if (-not [System.Drawing.Image]::IsAlphaPixelFormat($image.PixelFormat)) {
        throw 'Street barricade candidate must have an alpha channel.'
    }

    $solidPixels = 0
    $transparentPixels = 0
    for ($y = 0; $y -lt $image.Height; $y++) {
        for ($x = 0; $x -lt $image.Width; $x++) {
            $alpha = $image.GetPixel($x, $y).A
            if ($alpha -eq 0) {
                $transparentPixels++
            }
            elseif ($alpha -ge 250) {
                $solidPixels++
            }
            # An alpha value of 1 is below one percent opacity.
            if ($alpha -gt 1 -and ($x -eq 0 -or $x -eq ($image.Width - 1) -or
                $y -eq 0 -or $y -eq ($image.Height - 1))) {
                throw "Expected a transparent exterior. Found artwork on the border at ($x, $y)."
            }
        }
    }

    $area = $image.Width * $image.Height
    if ($solidPixels -lt 0.30 * $area -or $transparentPixels -lt 0.15 * $area) {
        throw "Expected at least 30% solid artwork and 15% transparent exterior. Got $solidPixels solid and $transparentPixels transparent pixels out of $area."
    }

    Write-Output "PASS $Candidate ($($image.Width) x $($image.Height), alpha channel, $solidPixels solid pixels, $transparentPixels transparent pixels, border alpha <= 1)"
}
finally {
    $image.Dispose()
}
