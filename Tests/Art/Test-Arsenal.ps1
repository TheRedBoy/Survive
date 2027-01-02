param(
    [ValidateSet('AR01-05', 'AR06-10')]
    [string[]] $Sheet = @('AR01-05', 'AR06-10')
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

foreach ($name in $Sheet) {
    $path = Join-Path $PSScriptRoot "../../ArtReview/Weapons/Arsenal/$name.png"
    $bitmap = [System.Drawing.Bitmap]::new((Resolve-Path -LiteralPath $path).Path)
    try {
        if ($bitmap.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid -or
            -not [System.Drawing.Image]::IsAlphaPixelFormat($bitmap.PixelFormat)) {
            throw "$name requires a PNG with an alpha channel."
        }

        $width = $bitmap.Width
        $height = $bitmap.Height
        $bands = @()
        $bottom = -1
        $clearPixels = 0
        # Treat faint edge residue as empty. A 0.5% vertical gap starts a new weapon.
        for ($y = 0; $y -lt $height; $y++) {
            $first = $width
            $last = -1
            for ($x = 0; $x -lt $width; $x++) {
                $alpha = $bitmap.GetPixel($x, $y).A
                if ($alpha -eq 0) { $clearPixels++ }
                if ($alpha -lt 32) { continue }
                if ($first -eq $width) { $first = $x }
                $last = $x
            }
            if ($last -lt 0) { continue }
            if ($first -eq 0 -or $last -eq $width - 1 -or $y -eq 0 -or $y -eq $height - 1) {
                throw "$name has visible artwork touching the edge at row $y."
            }
            if ($bottom -lt 0 -or $y - $bottom - 1 -ge $height * 0.005) {
                $band = @{ Top = $y; Left = $first; Right = $last }
                $bands += $band
            }
            $band.Left = [Math]::Min($first, $band.Left)
            $band.Right = [Math]::Max($last, $band.Right)
            $bottom = $y
            $band.Height = $bottom - $band.Top + 1
        }
        if ($clearPixels -lt $width * $height * 0.1) { throw "$name lacks a transparent background." }
        if ($bands.Count -ne 5) { throw "$name has $($bands.Count) bands. Expected five separated weapons." }
        foreach ($band in $bands) {
            $span = $band.Right - $band.Left + 1
            if ($span -lt $width * 0.4 -or $span -lt 2 * $band.Height -or $band.Height -lt $height * 0.03) {
                throw "$name expected a wide weapon at row $($band.Top), found ${span}x$($band.Height)."
            }
        }
        Write-Output "PASS $name.png (${width}x${height}, five separated weapons)"
    }
    finally {
        $bitmap.Dispose()
    }
}
