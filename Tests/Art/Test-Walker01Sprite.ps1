$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$sourcePath = Join-Path $PSScriptRoot '../../ArtReview/Zombies/ZombieSheet01.png'
$framesPath = Join-Path $PSScriptRoot '../../Assets/Features/Enemies/Walker/Frames'
$spritePath = Join-Path $framesPath 'Walker01.png'

if (Test-Path -LiteralPath (Join-Path $framesPath 'WalkerSource.png')) {
    throw 'The full Walker source sheet should only exist in ArtReview.'
}

$source = [System.Drawing.Bitmap]::new($sourcePath)
try {
    $sprite = [System.Drawing.Bitmap]::new($spritePath)
    try {
        if ($sprite.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid -or
            -not [System.Drawing.Image]::IsAlphaPixelFormat($sprite.PixelFormat) -or
            $sprite.Width -ne 280 -or $sprite.Height -ne 396) {
            throw 'Walker01 must be a 280 x 396 PNG with alpha.'
        }

        # Unity's original rectangle starts at (20, 491) from the bottom of the sheet.
        $left = 20
        $top = $source.Height - 491 - $sprite.Height
        for ($y = 0; $y -lt $sprite.Height; $y++) {
            for ($x = 0; $x -lt $sprite.Width; $x++) {
                if ($sprite.GetPixel($x, $y).ToArgb() -ne $source.GetPixel($left + $x, $top + $y).ToArgb()) {
                    throw "Walker01 differs from the original crop at ($x, $y)."
                }
            }
        }
    }
    finally {
        $sprite.Dispose()
    }
}
finally {
    $source.Dispose()
}

Write-Output 'PASS Walker01.png exactly matches the archived source crop.'
