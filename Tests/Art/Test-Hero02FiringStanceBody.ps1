$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$candidatePath = Join-Path $PSScriptRoot '../../ArtReview/Heroes/Hero02/RigLayers/FiringStanceBody.png'
$bitmap = [System.Drawing.Bitmap]::new($candidatePath)

try {
    if ($bitmap.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid) {
        throw 'Expected a decodable PNG.'
    }
    if ($bitmap.Width -ne 1221 -or $bitmap.Height -ne 1289) {
        throw "Expected a 1221 x 1289 canvas, found $($bitmap.Width) x $($bitmap.Height)."
    }
    if (-not [System.Drawing.Image]::IsAlphaPixelFormat($bitmap.PixelFormat)) {
        throw 'Expected an alpha channel.'
    }

    $rightEdge = $bitmap.Width - 1
    $bottomEdge = $bitmap.Height - 1
    # Native image generation can leave a one-step alpha fringe at the edge.
    $paddingAlphaLimit = 1
    for ($x = 0; $x -lt $bitmap.Width; $x++) {
        if ($bitmap.GetPixel($x, 0).A -gt $paddingAlphaLimit -or
            $bitmap.GetPixel($x, $bottomEdge).A -gt $paddingAlphaLimit) {
            throw "Expected transparent vertical padding at x=$x."
        }
    }
    for ($y = 0; $y -lt $bitmap.Height; $y++) {
        if ($bitmap.GetPixel(0, $y).A -gt $paddingAlphaLimit -or
            $bitmap.GetPixel($rightEdge, $y).A -gt $paddingAlphaLimit) {
            throw "Expected transparent horizontal padding at y=$y."
        }
    }

    $minX = $bitmap.Width
    $minY = $bitmap.Height
    $maxX = -1
    $maxY = -1
    $visiblePixels = 0
    for ($y = 1; $y -lt $bottomEdge; $y++) {
        for ($x = 1; $x -lt $rightEdge; $x++) {
            if ($bitmap.GetPixel($x, $y).A -lt 128) {
                continue
            }

            $minX = [Math]::Min($minX, $x)
            $minY = [Math]::Min($minY, $y)
            $maxX = [Math]::Max($maxX, $x)
            $maxY = $y
            $visiblePixels++
        }
    }

    $canvasArea = $bitmap.Width * $bitmap.Height
    if ($visiblePixels -lt 0.1 * $canvasArea -or $visiblePixels -gt 0.6 * $canvasArea) {
        throw "Expected a padded figure silhouette, found $visiblePixels half-alpha pixels."
    }
    if ($minX -ne 101 -or $minY -ne 22 -or $maxX -ne 1108 -or $maxY -ne 1260) {
        throw "Artwork bounds changed to ($minX,$minY)-($maxX,$maxY). Check the rig anchors."
    }

    # Near the sole line, the two planted boots have a substantial clear gap.
    $bootRow = 1240
    for ($x = 335; $x -le 830; $x++) {
        if ($bitmap.GetPixel($x, $bootRow).A -ne 0) {
            throw "Expected empty space between the boots at ($x, $bootRow)."
        }
    }

    $rearBootX = 213
    $leadBootX = 976
    if ($bitmap.GetPixel($rearBootX, $bootRow).A -lt 128 -or
        $bitmap.GetPixel($leadBootX, $bootRow).A -lt 128) {
        throw "Expected two opaque boots at y=$bootRow."
    }

    Write-Output "PASS Hero02 armless firing-stance PNG, $($bitmap.Width) x $($bitmap.Height), half-alpha bounds ($minX,$minY)-($maxX,$maxY), padded silhouette and two planted boots."
}
finally {
    $bitmap.Dispose()
}

$source = [System.Drawing.Bitmap]::new($candidatePath)
$thresholdPath = Join-Path (Split-Path -Parent $candidatePath) 'FiringStanceBody-Threshold.png'
$threshold = [System.Drawing.Bitmap]::new($thresholdPath)
try {
    if ($threshold.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid -or
        $threshold.Size -ne $source.Size -or
        -not [System.Drawing.Image]::IsAlphaPixelFormat($threshold.PixelFormat)) {
        throw 'Expected the threshold derivative to be a PNG with the source canvas and alpha channel.'
    }

    $minX = $threshold.Width
    $minY = $threshold.Height
    $maxX = -1
    $maxY = -1
    for ($y = 0; $y -lt $threshold.Height; $y++) {
        for ($x = 0; $x -lt $threshold.Width; $x++) {
            $pixel = $threshold.GetPixel($x, $y)
            if ($y -le 620 -and $pixel.ToArgb() -ne $source.GetPixel($x, $y).ToArgb()) {
                throw "Upper-body pixel changed at ($x,$y)."
            }
            if ($pixel.A -lt 128) {
                continue
            }

            $minX = [Math]::Min($minX, $x)
            $minY = [Math]::Min($minY, $y)
            $maxX = [Math]::Max($maxX, $x)
            $maxY = $y

            # The boots are translated at full strength below the deformation ramp.
            if ($y -ge 1055) {
                $originalX = $x + 139
                if ($x -lt 595) {
                    $originalX = $x - 139
                }
                if ($pixel.ToArgb() -ne $source.GetPixel($originalX, $y).ToArgb()) {
                    throw "Boot pixel was altered at ($x,$y)."
                }
            }
        }
    }

    if ($minX -ne 240 -or $minY -ne 22 -or $maxX -ne 969 -or $maxY -ne 1260) {
        throw "Unexpected threshold bounds ($minX,$minY)-($maxX,$maxY). Check the ledge fit."
    }

    Write-Output "PASS Threshold stance PNG, bounds ($minX,$minY)-($maxX,$maxY), exact upper-body pixels and boot translation."
}
finally {
    $threshold.Dispose()
    $source.Dispose()
}
