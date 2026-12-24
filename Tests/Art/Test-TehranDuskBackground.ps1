[CmdletBinding()]
param(
    [string] $ImagePath = (Join-Path $PSScriptRoot '../../Logs/TehranDuskBackground.png')
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore

$stream = [IO.File]::OpenRead((Resolve-Path -LiteralPath $ImagePath).Path)
try {
    $decoder = [Windows.Media.Imaging.PngBitmapDecoder]::new(
        $stream,
        [Windows.Media.Imaging.BitmapCreateOptions]::PreservePixelFormat,
        [Windows.Media.Imaging.BitmapCacheOption]::OnLoad
    )
    $frame = $decoder.Frames[0]
    if ($frame.PixelWidth -ne 1672 -or $frame.PixelHeight -ne 941) {
        throw "Expected 1672 x 941 pixels. Found $($frame.PixelWidth) x $($frame.PixelHeight)."
    }

    $bitmap = [Windows.Media.Imaging.FormatConvertedBitmap]::new(
        $frame, [Windows.Media.PixelFormats]::Bgra32, $null, 0
    )
    $stride = $bitmap.PixelWidth * 4
    $pixels = [byte[]]::new($stride * $bitmap.PixelHeight)
    $bitmap.CopyPixels($pixels, $stride, 0)
}
finally {
    $stream.Dispose()
}

$hasColorVariation = $false
for ($offset = 0; $offset -lt $pixels.Length; $offset += 4) {
    if ($pixels[$offset + 3] -ne 255) {
        throw "Expected full opacity. Found a nonopaque pixel at index $($offset / 4)."
    }
    if ($pixels[$offset] -ne $pixels[0] -or
        $pixels[$offset + 1] -ne $pixels[1] -or
        $pixels[$offset + 2] -ne $pixels[2]) {
        $hasColorVariation = $true
    }
}

if (!$hasColorVariation) {
    throw 'Expected nonempty artwork. The decoded image is a single solid color.'
}

'PASS: Tehran dusk PNG decoded at 1672 x 941, fully opaque, with nonuniform artwork.'
