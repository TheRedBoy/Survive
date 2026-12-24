$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$sourcePath = Join-Path $PSScriptRoot '../../ArtReview/Weapons/Rifles.png'
$spritePath = Join-Path $PSScriptRoot '../../Assets/Features/Weapons/StarterRifle/StarterRifle.png'
$sourceHash = '26BEA96211DFBCBEC1AF5914C384E269332B1E0AB7D2FFC4AC6F6C04410D8D8C'
if ((Get-FileHash -LiteralPath $sourcePath -Algorithm SHA256).Hash -ne $sourceHash) {
    throw 'The original rifle sheet changed.'
}

$source = [System.Drawing.Bitmap]::new($sourcePath)
$sprite = [System.Drawing.Bitmap]::new($spritePath)
try {
    if ($sprite.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid -or
        $sprite.Width -ne 1145 -or $sprite.Height -ne 416 -or
        -not [System.Drawing.Image]::IsAlphaPixelFormat($sprite.PixelFormat)) {
        throw 'Expected a 1145 × 416 PNG with alpha.'
    }

    $cropTop = 200
    for ($y = 0; $y -lt $sprite.Height; $y++) {
        for ($x = 0; $x -lt $sprite.Width; $x++) {
            if ($sprite.GetPixel($x, $y).ToArgb() -ne $source.GetPixel($x, ($cropTop + $y)).ToArgb()) {
                throw "Rifle crop differs from the original sheet at ($x, $y)."
            }
        }
    }

    # Pixel coordinates are top-origin here. These points should remain on the silhouette.
    if ($sprite.GetPixel(349, 207).A -lt 128 -or
        $sprite.GetPixel(770, 142).A -lt 128 -or
        $sprite.GetPixel(1125, 105).A -lt 128) {
        throw 'Expected visible art at the grip, handguard, and muzzle landmarks.'
    }
    if ($sprite.GetPixel(0, 0).A -ne 0 -or $sprite.GetPixel(1144, 415).A -ne 0) {
        throw 'Expected transparent crop corners.'
    }
}
finally {
    $sprite.Dispose()
    $source.Dispose()
}

$importSettings = Get-Content -LiteralPath "$spritePath.meta" -Raw
if ($importSettings -notmatch '(?m)^  textureType: 8\s*$' -or
    $importSettings -notmatch '(?m)^  spriteMode: 1\s*$' -or
    $importSettings -notmatch '(?m)^  spriteMeshType: 0\s*$' -or
    $importSettings -notmatch '(?m)^  alignment: 9\s*$' -or
    $importSettings -notmatch '(?m)^  spritePixelsToUnits: 1800\s*$') {
    throw 'Expected a single, full-rect Unity sprite with a custom pivot at 1800 pixels per unit.'
}

$pivot = [regex]::Match($importSettings, 'spritePivot: \{x: ([0-9.]+), y: ([0-9.]+)\}')
if (-not $pivot.Success -or
    [Math]::Abs(([double]$pivot.Groups[1].Value * 1145) - 349) -gt 0.01 -or
    [Math]::Abs(([double]$pivot.Groups[2].Value * 416) - 209) -gt 0.01) {
    throw 'Expected the custom sprite pivot at Unity pixel coordinates (349, 209).'
}

Write-Output 'PASS StarterRifle.png matches the owner crop and Unity attachment contract.'
