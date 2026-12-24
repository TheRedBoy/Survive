$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$candidatePath = Join-Path $PSScriptRoot '../../ArtReview/Defender-Idle-Candidate.png'
$bitmap = [System.Drawing.Bitmap]::new($candidatePath)

try {
    if ($bitmap.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid) {
        throw 'Expected a decodable PNG.'
    }

    if ($bitmap.Width -ne 1024 -or $bitmap.Height -ne 1536) {
        throw "Expected 1024 x 1536 pixels, found $($bitmap.Width) x $($bitmap.Height)."
    }

    if (-not [System.Drawing.Image]::IsAlphaPixelFormat($bitmap.PixelFormat)) {
        throw 'Expected an alpha channel.'
    }

    $right = $bitmap.Width - 1
    $bottom = $bitmap.Height - 1
    for ($x = 0; $x -lt $bitmap.Width; $x++) {
        if ($bitmap.GetPixel($x, 0).A -ne 0 -or $bitmap.GetPixel($x, $bottom).A -ne 0) {
            throw "Expected transparent top and bottom padding at x=$x."
        }
    }
    for ($y = 0; $y -lt $bitmap.Height; $y++) {
        if ($bitmap.GetPixel(0, $y).A -ne 0 -or $bitmap.GetPixel($right, $y).A -ne 0) {
            throw "Expected transparent left and right padding at y=$y."
        }
    }

    # Sample the interior on a regular grid to distinguish artwork from stray pixels.
    $visibleSamples = 0
    for ($y = 4; $y -lt $bottom; $y += 8) {
        for ($x = 4; $x -lt $right; $x += 8) {
            if ($bitmap.GetPixel($x, $y).A -ge 128) {
                $visibleSamples++
            }
        }
    }
    if ($visibleSamples -lt 1000) {
        throw "Expected at least 1000 visible artwork samples, found $visibleSamples."
    }

    Write-Output "PASS Defender idle PNG, 1024 x 1536, transparent perimeter, $visibleSamples visible artwork samples."
}
finally {
    $bitmap.Dispose()
}
