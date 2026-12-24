$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$folder = Join-Path $root 'Assets/Features/Shelter/Art/Barricade'
$sheetPath = Join-Path $root 'ArtReview/Barricade-UserUpgradeSheet.png'
$basePath = Join-Path $folder 'Base.png'

if ((Get-FileHash -LiteralPath $basePath).Hash -ne '7D821652C79986EB14534C0E0FA90CEC86CEFE1B99D78A5737B9F46DFC04A218' -or
    (Get-FileHash -LiteralPath $sheetPath).Hash -ne 'C7F2B4AC7B3902EE138B29C624DB2F2E793A24FD9C2F6892835071823DD63BDE') {
    throw 'The supplied source images must remain byte-identical.'
}

# Sheet-space origin, dimensions, and stem/foot coordinates. Skip the duplicate at (114,12).
$expected = @(
    @(0,0,1024,1536,512,1470),
    @(448,11,210,402,106,397),
    @(777,11,218,402,110,397),
    @(1113,11,216,402,109,397),
    @(1444,12,218,401,111,396),
    @(56,450,222,406,114,401),
    @(387,440,223,416,113,411),
    @(715,440,242,422,118,418),
    @(1046,440,245,423,119,418),
    @(1351,440,407,423,204,418)
)
$expectedGuids = @(
    '391c9f626ffe42cda436a9f03100a7e6', 'cbed783cf5a148a980acf3ff3beaed6c',
    'ce19df801e154d81b3794864f8282704', '12e9eefb6b174f3fbd71f1f5cece06c3',
    'f33fb0a45cc84e34aba8c36025e830fb', '0eb5c07662f64c988a72066a92d68ea4',
    '5c46216ff3f245f3974f8a713e7dd08e', 'fe5c0769995d441e99e871a3cf584928',
    '1cb790a62a0f4caea19d696e7135b9f3', '66aec71e056a4f4c9fb0dd897f4308ff'
)
$expectedNames = @('Base.png') + @(1..9 | ForEach-Object { 'Upgrade{0:D2}.png' -f $_ })
$resolvedNames = @(Get-ChildItem -LiteralPath $folder -File -Filter '*.png' | Sort-Object Name | ForEach-Object Name)
if (($expectedNames -join ',') -cne ($resolvedNames -join ',')) {
    throw "Expected precisely Base and Upgrade01 through Upgrade09. Found $resolvedNames."
}
$sheet = [Drawing.Bitmap]::new($sheetPath)
$guids = [Collections.Generic.HashSet[string]]::new()
$hashes = [Collections.Generic.HashSet[string]]::new()
try {
    for ($level = 0; $level -lt $expected.Count; $level++) {
        $name = if ($level -eq 0) { 'Base' } else { 'Upgrade{0:D2}' -f $level }
        $path = Join-Path $folder "$name.png"
        $image = [Drawing.Bitmap]::new($path)
        try {
            $sourceX,$sourceY,$width,$height,$centerX,$footBoundary = $expected[$level]
            if ($image.RawFormat.Guid -ne [Drawing.Imaging.ImageFormat]::Png.Guid -or
                -not [Drawing.Image]::IsAlphaPixelFormat($image.PixelFormat) -or
                $image.Width -ne $width -or $image.Height -ne $height) {
                throw "$name has unexpected format, alpha, or dimensions."
            }
            $hash = (Get-FileHash -LiteralPath $path).Hash
            if (!$hashes.Add($hash)) { throw "$name duplicates another PNG." }
            if ($level -eq 1 -and $hash -ne 'E987B3500FF0FFB4E784534BCB2B463F11D013E9CAE75FC2266E0CE4378E977D') {
                throw 'Expected the unchanged second source tile as Upgrade01.'
            }

            for ($x = 0; $x -lt $width; $x++) {
                if ($image.GetPixel($x,0).A -gt 1 -or $image.GetPixel($x,$height-1).A -gt 1) {
                    throw "$name has a visible canvas border."
                }
            }
            $footFound = $false
            for ($y = 0; $y -lt $height; $y++) {
                if ($image.GetPixel(0,$y).A -gt 1 -or $image.GetPixel($width-1,$y).A -gt 1) {
                    throw "$name has a visible canvas border."
                }
                if ($y -lt $footBoundary - 1) { continue }
                for ($x = 0; $x -lt $width; $x++) {
                    if ($image.GetPixel($x,$y).A -lt 128) { continue }
                    if ($y -ge $footBoundary) { throw "$name has a solid pixel below the pivot." }
                    $footFound = $true
                }
            }
            if (!$footFound) { throw "$name feet are missing at the pivot baseline." }

            if ($level -gt 0) {
                $compared = 0
                for ($y = 4; $y -lt $height; $y += 8) {
                    for ($x = 4; $x -lt $width; $x += 8) {
                        $pixel = $image.GetPixel($x,$y)
                        if ($pixel.A -ne 255) { continue }
                        if ($pixel.ToArgb() -ne $sheet.GetPixel($sourceX+$x,$sourceY+$y).ToArgb()) {
                            throw "$name differs from its row-major sheet region at ($x,$y)."
                        }
                        $compared++
                    }
                }
                if ($compared -lt 300) { throw "$name has too little preserved opaque source art." }
            }

            $meta = Get-Content -Raw -LiteralPath "$path.meta"
            $guid = [regex]::Match($meta,'(?m)^guid: ([0-9a-f]{32})$').Groups[1].Value
            $pivot = [regex]::Match($meta,'spritePivot: \{x: ([.\d]+), y: ([.\d]+)\}')
            $ppu = if ($level -eq 0) { 360 } else { 100 }
            if ($guid -ne $expectedGuids[$level] -or !$guids.Add($guid) -or !$pivot.Success -or
                $meta -notmatch '(?m)^  spriteMode: 1$' -or $meta -notmatch '(?m)^  alignment: 9$' -or
                $meta -notmatch '(?m)^  spriteMeshType: 0$' -or $meta -notmatch "(?m)^  spritePixelsToUnits: $ppu$" -or
                $meta -notmatch '(?m)^  alphaIsTransparency: 1$' -or
                [Math]::Abs(([double]$pivot.Groups[1].Value*$width)-$centerX) -gt 0.01 -or
                [Math]::Abs(([double]$pivot.Groups[2].Value*$height)-($height-$footBoundary)) -gt 0.01) {
                throw "$name has an invalid or duplicate Single Sprite import or foot pivot."
            }
            "PASS $name ($width x $height, $ppu PPU, foot pivot $centerX,$($height-$footBoundary))"
        } finally {
            $image.Dispose()
        }
    }
    'PASS 10 assets, byte-identical sources, exact paths, preserved GUIDs and corrected row-major order.'
} finally {
    $sheet.Dispose()
}
