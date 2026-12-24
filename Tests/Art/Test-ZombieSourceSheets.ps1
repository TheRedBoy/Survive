$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$artDirectory = Join-Path $PSScriptRoot '../../ArtReview/Zombies'
$sheets = @(
    @{ Name = 'ZombieSheet01.png'; HasAlpha = $true; CornerArgb = 0; Hash = '466F2D6AC1959164739CA3308F60342EDA239FD38285793239F5C1E0C48676A5' }
    @{ Name = 'ZombieSheet02.png'; HasAlpha = $false; CornerArgb = -16777216; Hash = '81AAA173A95F58B391FC1E242E111C177AE2C57AED7D383CF773E762D37BB50C' }
    @{ Name = 'ZombieSheet03.png'; HasAlpha = $false; CornerArgb = -16777216; Hash = 'E992A938AEF1F73FF0F6EC0B954FA8C2DEE3826D03C15A5F8EA469E1B5FF8528' }
)

foreach ($sheet in $sheets) {
    $path = Join-Path $artDirectory $sheet.Name
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $sheet.Hash) {
        throw "Source bytes changed for $($sheet.Name)."
    }

    $bitmap = [System.Drawing.Bitmap]::new($path)
    try {
        if ($bitmap.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid) {
            throw "Expected a PNG for $($sheet.Name)."
        }

        if ($bitmap.Width -ne 1774 -or $bitmap.Height -ne 887) {
            throw "Expected 1774 x 887 pixels for $($sheet.Name)."
        }

        $hasAlpha = [System.Drawing.Image]::IsAlphaPixelFormat($bitmap.PixelFormat)
        if ($hasAlpha -ne $sheet.HasAlpha -or $bitmap.GetPixel(0, 0).ToArgb() -ne $sheet.CornerArgb) {
            throw "Unexpected alpha format or top-left pixel for $($sheet.Name)."
        }
    }
    finally {
        $bitmap.Dispose()
    }

    Write-Output "PASS $($sheet.Name)"
}
