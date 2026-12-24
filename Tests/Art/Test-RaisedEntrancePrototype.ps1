$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$path = Resolve-Path (Join-Path $PSScriptRoot '../../ArtReview/RaisedEntrance-Prototype.png')
$image = [System.Drawing.Bitmap]::new($path.Path)
try {
    if ($image.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid) {
        throw 'Expected a decodable PNG.'
    }

    $aspect = $image.Width / $image.Height
    if ($image.Width -lt 1000 -or $aspect -lt 1.7 -or $aspect -gt 2.4) {
        throw "Expected a wide review frame at least 1000 pixels across. Got $($image.Width) x $($image.Height)."
    }

    $colors = [Collections.Generic.HashSet[int]]::new()
    for ($row = 0; $row -le 16; $row++) {
        for ($column = 0; $column -le 24; $column++) {
            $x = [int](($image.Width - 1) * $column / 24)
            $y = [int](($image.Height - 1) * $row / 16)
            $pixel = $image.GetPixel($x, $y)
            if ($pixel.A -ne 255) { throw "Expected an opaque composition at ($x, $y)." }
            [void]$colors.Add($pixel.ToArgb())
        }
    }
    if ($colors.Count -lt 40) { throw 'Expected visible artwork across the review frame.' }

    "PASS RaisedEntrance-Prototype.png ($($image.Width) x $($image.Height), opaque sample grid, $($colors.Count) distinct sampled colors)"
} finally {
    $image.Dispose()
}
