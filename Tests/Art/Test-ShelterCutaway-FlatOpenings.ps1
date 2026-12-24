$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$candidate = 'ShelterCutaway-FlatOpenings-v1.png'
$path = (Resolve-Path (Join-Path $PSScriptRoot "../../ArtReview/$candidate")).Path
$image = [System.Drawing.Bitmap]::new($path)
try {
    if ($image.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid -or
        -not [System.Drawing.Image]::IsAlphaPixelFormat($image.PixelFormat) -or
        $image.Width -ne 1295 -or $image.Height -ne 1215) {
        throw 'Expected a 1295 x 1215 PNG with alpha.'
    }

    # Upper bands cross the building silhouette into the adjacent street.
    # The doorway has a separate interior band between the two solid jambs.
    $regions = @{
        'Floor 4 street opening' = @(990, 360, 1270, 475)
        'Floor 3 street opening' = @(990, 575, 1270, 687)
        'Floor 2 street opening' = @(990, 788, 1270, 893)
        'Ground-floor doorway'   = @(1044, 1005, 1095, 1115)
        'Exterior to the right'  = @(1180, 0, 1294, 1214)
        'Exterior to the left'   = @(0, 0, 95, 1214)
    }
    foreach ($region in $regions.GetEnumerator()) {
        $left, $top, $right, $bottom = $region.Value
        for ($y = $top; $y -le $bottom; $y++) {
            for ($x = $left; $x -le $right; $x++) {
                if ($image.GetPixel($x, $y).A -gt 1) {
                    throw "$($region.Key) must have alpha at most 1 of 255 at ($x, $y)."
                }
            }
        }
        Write-Output "PASS $($region.Key) has alpha at most 1 of 255 throughout its check region."
    }

    foreach ($point in @(@(945, 420), @(945, 630), @(945, 840), @(1017, 1060), @(1130, 1060))) {
        $x, $y = $point
        if ($image.GetPixel($x, $y).A -lt 250) {
            throw "Expected a solid interior wall or door jamb at ($x, $y)."
        }
    }
    Write-Output "PASS $candidate decodes at 1295 x 1215 with alpha and solid structure beside all four openings."
}
finally {
    $image.Dispose()
}
