$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$art = Join-Path $PSScriptRoot '../../ArtReview'
$base = [Drawing.Bitmap]::new((Resolve-Path "$art/ShelterCutaway-NarrowOpenings-v1.png").Path)
$image = [Drawing.Bitmap]::new((Resolve-Path "$art/ShelterCutaway-NarrowOpenings-v2.png").Path)
try {
    if ($image.RawFormat.Guid -ne [Drawing.Imaging.ImageFormat]::Png.Guid -or
        $image.Width -ne $base.Width -or $image.Height -ne $base.Height) {
        throw 'Expected a PNG matching the approved reference dimensions.'
    }

    $floors = @(233, 350, 465)
    $firstChangedRows = @(153, 312, 389)
    $lastChangedRows = @(201, 318, 433)
    for ($y = 0; $y -lt $image.Height; $y++) {
        for ($x = 0; $x -lt $image.Width; $x++) {
            if ($x -ge 586 -and $x -le 608 -and (
                ($y -ge $firstChangedRows[0] -and $y -le $lastChangedRows[0]) -or
                ($y -ge $firstChangedRows[1] -and $y -le $lastChangedRows[1]) -or
                ($y -ge $firstChangedRows[2] -and $y -le $lastChangedRows[2]))) { continue }
            if ($image.GetPixel($x, $y).ToArgb() -ne $base.GetPixel($x, $y).ToArgb()) {
                throw "Unexpected pixel change at ($x, $y)."
            }
        }
    }
    Write-Output 'PASS Exact v1 match outside three upper edit bands, including the doorway and backdrop.'

    $muzzleX = 584
    $targetX = 960
    $targetY = 559
    foreach ($floor in $floors) {
        $sill = $floor - 31
        $lintel = $sill - 41
        for ($y = $lintel; $y -lt $sill; $y++) {
            $purple = $base.GetPixel(620, $y)
            for ($x = 586; $x -le 608; $x++) {
                $pixel = $image.GetPixel($x, $y)
                if ($pixel.A -ne 255 -or $pixel.ToArgb() -ne $purple.ToArgb()) {
                    throw "Expected the existing opaque backdrop at ($x, $y)."
                }
            }
        }
        foreach ($y in ($lintel - 1), $sill) {
            $brick = $image.GetPixel(595, $y)
            if ($brick.R -lt 135 -or $brick.R - $brick.B -lt 35) {
                throw "Expected brick immediately outside the gap at y=$y."
            }
        }
        $muzzleY = $floor - 62
        $slope = ($targetY - $muzzleY) / ($targetX - $muzzleX)
        $outerShotY = $muzzleY + (609 - $muzzleX) * $slope
        $innerShotY = $muzzleY + (586 - $muzzleX) * $slope
        $sillClearance = $sill - $outerShotY
        if ($innerShotY -le $lintel -or $sillClearance -lt 5) {
            throw "Modeled shot misses the clearance requirement at floor baseline y=$floor."
        }
        Write-Output ('PASS Floor y={0}: 41 px opening, 31 px sill, {1:N1} px outer sill clearance.' -f $floor, $sillClearance)
    }
}
finally {
    $image.Dispose()
    $base.Dispose()
}
