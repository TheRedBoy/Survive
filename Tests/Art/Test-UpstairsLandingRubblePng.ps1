# Run with PowerShell on Windows. Pass the path to the rubble review PNG.
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $PngPath
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$png = Get-Item -LiteralPath $PngPath
$stream = $png.OpenRead()
try {
    $image = [System.Drawing.Image]::FromStream($stream, $false, $true)
    try {
        if ($image.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid) {
            throw 'The decoded image must be a PNG.'
        }
        if ($image.Width -ne 1774 -or $image.Height -ne 887) {
            throw "Expected 1774 x 887 pixels. Found $($image.Width) x $($image.Height)."
        }
        if (-not [System.Drawing.Image]::IsAlphaPixelFormat($image.PixelFormat)) {
            throw 'The decoded PNG must have an alpha channel.'
        }

        # Check the four corners for a clear background.
        foreach ($x in @(0, ($image.Width - 1))) {
            foreach ($y in @(0, ($image.Height - 1))) {
                if ($image.GetPixel($x, $y).A -ne 0) {
                    throw "Expected transparent background at ($x, $y)."
                }
            }
        }

        # An empty PNG or a handful of opaque pixels must not pass.
        $visibleSamples = 0
        $sampleCount = 0
        for ($y = 0; $y -lt $image.Height; $y += 8) {
            for ($x = 0; $x -lt $image.Width; $x += 8) {
                if ($image.GetPixel($x, $y).A -ge 240) {
                    $visibleSamples++
                }
                $sampleCount++
            }
        }
        if ($visibleSamples -lt ($sampleCount * 0.1)) {
            throw 'Expected near-opaque artwork in at least 10% of the sampled pixels.'
        }
        Write-Output "PASS: decoded 1774 x 887 rubble PNG with transparent corners and $visibleSamples of $sampleCount near-opaque samples."
    }
    finally {
        $image.Dispose()
    }
}
finally {
    $stream.Dispose()
}
