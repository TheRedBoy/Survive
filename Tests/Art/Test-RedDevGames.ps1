$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$path = Join-Path $PSScriptRoot '../../ArtReview/Branding/RedDevGames.png'
if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
    throw "Missing logo at $path"
}

$bitmap = [System.Drawing.Bitmap]::new($path)
try {
    if ($bitmap.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid) {
        throw 'Expected a PNG.'
    }

    $size = "$($bitmap.Width) x $($bitmap.Height)"
    if ([Math]::Max($bitmap.Width, $bitmap.Height) -lt 768) {
        throw "Expected a longest edge of at least 768 pixels, found $size."
    }

    foreach ($x in 0, ($bitmap.Width - 1)) {
        foreach ($y in 0, ($bitmap.Height - 1)) {
            if ($bitmap.GetPixel($x, $y).A -ne 0) {
                throw "Expected a fully transparent corner at ($x, $y)."
            }
        }
    }

    # Require each color to cover at least 0.5% of the sampled canvas.
    $red = $white = $samples = 0
    for ($y = 0; $y -lt $bitmap.Height; $y += 4) {
        for ($x = 0; $x -lt $bitmap.Width; $x += 4) {
            $samples++
            $pixel = $bitmap.GetPixel($x, $y)
            if ($pixel.A -lt 250) { continue }
            if ($pixel.R -ge 160 -and $pixel.G -le 100 -and $pixel.B -le 100) { $red++ }
            if ($pixel.R -ge 225 -and $pixel.G -ge 225 -and $pixel.B -ge 225) { $white++ }
        }
    }
    $minimum = [Math]::Ceiling($samples * 0.005)
    if ($red -lt $minimum -or $white -lt $minimum) {
        throw "Expected at least $minimum opaque samples per color, found $red red and $white white."
    }
    Write-Output "PASS RedDevGames PNG, $size, transparent corners, $red red and $white white samples of $samples."
}
finally {
    $bitmap.Dispose()
}
