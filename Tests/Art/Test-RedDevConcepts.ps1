param(
    [ValidateSet('Concepts', 'Fury')]
    [string]$Set = 'Concepts'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function Get-WordmarkSamples([System.Drawing.Bitmap]$bitmap, [string]$name) {
    $wordmark = [System.Collections.Generic.List[int]]::new()
    $visible = 0
    for ($y = 800; $y -lt 1200; $y += 4) {
        for ($x = 0; $x -lt 1200; $x += 4) {
            $p = $bitmap.GetPixel($x, $y)
            if ($p.A -ge 250) { $visible++ }
            $wordmark.Add($p.ToArgb())
        }
    }
    if ($visible -lt $wordmark.Count * 0.005) { throw "Missing wordmark in $name." }
    return ,$wordmark
}

$branding = Join-Path $PSScriptRoot '../../ArtReview/Branding'
$folder = Join-Path $branding $Set
$pngs = @(Get-ChildItem -LiteralPath $folder -File -Filter '*.png')
$svgs = @(Get-ChildItem -LiteralPath $folder -File -Filter '*.svg')
if ($pngs.Count -ne 10 -or $svgs.Count -ne 10) {
    throw "Expected 10 concept pairs, found $($pngs.Count) PNGs and $($svgs.Count) SVGs."
}

$emblems = @{}
$reference = $null
if ($Set -eq 'Fury') {
    $original = @(Get-ChildItem -LiteralPath (Join-Path $branding 'Concepts') -File -Filter '01-*.png')
    if ($original.Count -ne 1) { throw 'Expected one Concepts/01-*.png reference.' }
    $source = [System.Drawing.Bitmap]::new($original[0].FullName)
    try { $reference = Get-WordmarkSamples $source $original[0].BaseName }
    finally { $source.Dispose() }
}
foreach ($number in 1..10) {
    $prefix = '{0:D2}-' -f $number
    $matchesForNumber = @($pngs | Where-Object { $_.BaseName -like "${prefix}?*" })
    if ($matchesForNumber.Count -ne 1) { throw "Expected one $prefix*.png." }
    $png = $matchesForNumber[0]
    $name = $png.BaseName
    [xml]$svg = Get-Content -LiteralPath (Join-Path $folder "$name.svg") -Raw
    if ($svg.DocumentElement.LocalName -cne 'svg' -or
        $svg.DocumentElement.NamespaceURI -cne 'http://www.w3.org/2000/svg') {
        throw "Expected an SVG document in $name.svg."
    }

    $bitmap = [System.Drawing.Bitmap]::new($png.FullName)
    try {
        if ($bitmap.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid -or
            $bitmap.Width -ne 1200 -or $bitmap.Height -ne 1200) {
            throw "Expected a 1200 x 1200 PNG for $name."
        }
        foreach ($x in 0, 1199) {
            foreach ($y in 0, 1199) {
                if ($bitmap.GetPixel($x, $y).A -ne 0) { throw "Opaque or tinted corner ($x, $y) in $name." }
            }
        }

        # Compare red silhouettes independently of shading and lettering.
        $mask = [System.Text.StringBuilder]::new()
        $red = 0
        for ($y = 0; $y -lt 760; $y += 8) {
            for ($x = 0; $x -lt 1200; $x += 8) {
                $p = $bitmap.GetPixel($x, $y)
                $isRed = $p.A -ge 250 -and $p.R -ge 160 -and $p.G -le 100 -and $p.B -le 100
                if ($isRed) { $red++ }
                [void]$mask.Append([int]$isRed)
            }
        }
        if ($red -lt $mask.Length * 0.005) { throw "Missing red emblem in $name." }
        $key = $mask.ToString()
        if ($emblems.ContainsKey($key)) { throw "$name duplicates the emblem in $($emblems[$key])." }
        $emblems[$key] = $name

        $wordmark = Get-WordmarkSamples $bitmap $name
        if ($null -eq $reference) { $reference = $wordmark }
        elseif (-not [System.Linq.Enumerable]::SequenceEqual($reference, $wordmark)) {
            throw "Wordmark in $name differs from concept 01."
        }
    }
    finally {
        $bitmap.Dispose()
    }
}
Write-Output 'PASS 10 PNG/SVG pairs, 1200 x 1200 PNGs, transparent corners, distinct red emblems and matching sampled wordmarks.'

