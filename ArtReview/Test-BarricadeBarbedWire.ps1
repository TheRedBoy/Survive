$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$sprite = [Drawing.Bitmap]::new((Join-Path $PSScriptRoot 'BarricadeBarbedWire-v1.png'))
try {
    if ($sprite.RawFormat.Guid -ne [Drawing.Imaging.ImageFormat]::Png.Guid -or
        $sprite.PixelFormat -ne [Drawing.Imaging.PixelFormat]::Format32bppArgb) {
        throw 'Expected an RGBA PNG.'
    }
    foreach ($corner in @(@(0,0), @(($sprite.Width-1),0), @(0,($sprite.Height-1)), @(($sprite.Width-1),($sprite.Height-1)))) {
        if ($sprite.GetPixel($corner[0], $corner[1]).A -ne 0) { throw 'Expected transparent corner.' }
    }
    if ($sprite.GetPixel(485,250).A -lt 128) { throw 'Expected visible wire.' }
    Write-Output "PASS RGBA, transparent corners, and visible wire. $($sprite.Width)x$($sprite.Height)."
    foreach ($centerX in @(490,885,1280,1680)) {
        $clear = 0
        for ($y = 330; $y -le 390; $y++) {
            for ($x = $centerX - 45; $x -le $centerX + 45; $x++) {
                if ($sprite.GetPixel($x, $y).A -le 8) { $clear++ }
            }
        }
        $clearFraction = $clear / (61 * 91)
        if ($clearFraction -lt 0.95) { throw "Loop at x=$centerX has insufficient clear space." }
        Write-Output ('PASS loop at x={0}. Clear pixels {1:P1}.' -f $centerX, $clearFraction)
    }
}
finally {
    $sprite.Dispose()
}
