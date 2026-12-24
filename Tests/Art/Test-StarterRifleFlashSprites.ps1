$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$sourcePath = Join-Path $PSScriptRoot '../../ArtReview/Weapons/WeaponMuzzleEffects.png'
$spriteFolder = Join-Path $PSScriptRoot '../../Assets/Features/Weapons/StarterRifle/MuzzleFire'
$sourceHash = '12883A22C5A60C7934E2D9A58FF4092622C458CA91800875E425F92C9757A644'
if ((Get-FileHash -LiteralPath $sourcePath -Algorithm SHA256).Hash -ne $sourceHash) {
    throw 'The original muzzle effect sheet changed.'
}

$frames = [ordered]@{
    BrightFlash = '9d2ec6f99b78420694974dd5dc976575'
    Ember = '19bc54f714da4b2da08f501cbc4c884d'
    Smoke = 'fca8cb2326284734a7c43e33c4ba7e03'
}

foreach ($frame in $frames.Keys) {
    $spritePath = Join-Path $spriteFolder "$frame.png"
    $sprite = [System.Drawing.Bitmap]::new($spritePath)
    try {
        if ($sprite.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid -or
            $sprite.Width -ne 192 -or $sprite.Height -ne 112 -or
            -not [System.Drawing.Image]::IsAlphaPixelFormat($sprite.PixelFormat)) {
            throw "$frame needs the shared 192 × 112 PNG canvas with alpha."
        }

        $left = $sprite.Width
        $right = 0
        $whiteHotPixels = 0
        $orangePixels = 0
        for ($y = 0; $y -lt $sprite.Height; $y++) {
            for ($x = 0; $x -lt $sprite.Width; $x++) {
                $pixel = $sprite.GetPixel($x, $y)
                if ($pixel.A -ne 0 -and
                    ($x -lt 12 -or $x -eq $sprite.Width - 1 -or $y -lt 3 -or $y -ge $sprite.Height - 3)) {
                    throw "$frame has pixels behind the muzzle or on a crop edge at ($x, $y)."
                }

                if ($pixel.A -ge 24) {
                    $left = [Math]::Min($left, $x)
                    $right = [Math]::Max($right, $x)
                }
                if ($pixel.A -ge 128 -and $pixel.R -gt 220 -and $pixel.G -gt 220 -and $pixel.B -gt 200) {
                    $whiteHotPixels++
                }
                if ($pixel.A -ge 100 -and $pixel.R -gt 180 -and ($pixel.R - $pixel.B) -gt 100) {
                    $orangePixels++
                }
            }
        }

        $visibleWidth = ($right - $left + 1) / 360.0
        if ($left -gt 16 -or $visibleWidth -lt 0.25 -or $visibleWidth -gt 0.40) {
            throw "$frame must start near the muzzle and span 0.25 to 0.40 Unity units at full scale."
        }
        switch ($frame) {
            'BrightFlash' {
                if ($whiteHotPixels -lt 500 -or $sprite.GetPixel(14, 56).A -lt 200) {
                    throw 'The bright frame lost its white-hot core at the muzzle.'
                }
            }
            'Ember' {
                if ($whiteHotPixels -gt 10 -or $orangePixels -lt 500) {
                    throw 'The ember frame needs visible orange sparks and a receded white core.'
                }
            }
            'Smoke' {
                $plume = $sprite.GetPixel(56, 56)
                if ($whiteHotPixels -ne 0 -or $orangePixels -gt 100 -or
                    $plume.A -lt 64 -or $plume.A -ge 192 -or ($plume.R - $plume.B) -gt 40) {
                    throw 'The smoke frame needs a translucent, low-saturation plume and sparse embers.'
                }
            }
        }
    }
    finally {
        $sprite.Dispose()
    }

    $importSettings = Get-Content -LiteralPath "$spritePath.meta" -Raw
    if ($importSettings -notmatch "(?m)^guid: $($frames[$frame])\s*$" -or
        $importSettings -notmatch '(?m)^  textureType: 8\s*$' -or
        $importSettings -notmatch '(?m)^  spriteMode: 1\s*$' -or
        $importSettings -notmatch '(?m)^  spriteMeshType: 0\s*$' -or
        $importSettings -notmatch '(?m)^  spritePixelsToUnits: 360\s*$' -or
        $importSettings -notmatch '(?m)^  alignment: 9\s*$' -or
        $importSettings -notmatch '(?m)^  spritePivot: \{x: 0\.0625, y: 0\.5\}\s*$') {
        throw "$frame needs its stable GUID, single full-rect import, 360 PPU, and shared muzzle pivot."
    }

    Write-Output "PASS $frame PNG, alignment, visual characteristics, and Unity import contract."
}

Write-Output 'Passed 3 of 3 prepared starter rifle effect frames.'
