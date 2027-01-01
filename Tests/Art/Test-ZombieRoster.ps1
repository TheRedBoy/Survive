$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

# Top-left source coordinates and exclusive bounds. Keep the ground shadows but omit the labels.
$crops = @{
    Runner      = 350, 5, 690, 402
    Brute       = 718, 5, 1060, 402
    Spitter     = 1090, 21, 1420, 402
    Screamer    = 1428, 0, 1744, 402
    Armored     = 15, 446, 310, 816
    Exploder    = 330, 455, 660, 816
    Crawler     = 630, 562, 1028, 815
    InfectedDog = 1035, 572, 1419, 814
    Variant     = 1419, 454, 1745, 816
}

$source = [Drawing.Bitmap]::new((Join-Path $PSScriptRoot '../../ArtReview/Zombies/ZombieSheet01.png'))
try {
    foreach ($key in $crops.Keys) {
        $path = Join-Path $PSScriptRoot "../../Assets/Features/Enemies/$key/Frames/$key.png"
        $sprite = [Drawing.Bitmap]::new($path)
        try {
            $left, $top, $right, $bottom = $crops[$key]
            $padding = 4
            if ($sprite.RawFormat.Guid -ne [Drawing.Imaging.ImageFormat]::Png.Guid -or
                -not [Drawing.Image]::IsAlphaPixelFormat($sprite.PixelFormat) -or
                $sprite.Width -ne $right - $left + 2 * $padding -or
                $sprite.Height -ne $bottom - $top + 2 * $padding) {
                throw "$key must be a padded PNG with alpha."
            }

            for ($y = 0; $y -lt $sprite.Height; $y++) {
                $sy = $top + $y - $padding
                for ($x = 0; $x -lt $sprite.Width; $x++) {
                    $sx = $left + $x - $padding
                    $expected = 0
                    # Crawler's rear foot crosses the lower right of Exploder's rectangle.
                    if ($sx -ge $left -and $sx -lt $right -and $sy -ge $top -and $sy -lt $bottom -and
                        -not ($key -eq 'Exploder' -and $sx -ge 630 -and $sy -ge 700)) {
                        $pixel = $source.GetPixel($sx, $sy)
                        if ($pixel.A -ge 16) { $expected = $pixel.ToArgb() }
                    }
                    if ($sprite.GetPixel($x, $y).ToArgb() -ne $expected) {
                        throw "$key differs from the cleaned source crop at ($x, $y)."
                    }
                }
            }
        }
        finally {
            $sprite.Dispose()
        }
        Write-Output "PASS $key"
    }
}
finally {
    $source.Dispose()
}
