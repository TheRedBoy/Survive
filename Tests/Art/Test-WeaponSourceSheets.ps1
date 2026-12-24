$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$artDirectory = Join-Path $PSScriptRoot '../../ArtReview/Weapons'
$sheets = @(
    @{ Name = 'Rifles.png'; Width = 1145; Height = 1374; Hash = '26BEA96211DFBCBEC1AF5914C384E269332B1E0AB7D2FFC4AC6F6C04410D8D8C' }
    @{ Name = 'ShotgunAndLeverAction.png'; Width = 1199; Height = 1312; Hash = '8C87896463775AFDF577ACD41234E9D68DEC167C742BB3A02DF194F8B21ED85B' }
    @{ Name = 'HandgunsAndLongGuns.png'; Width = 1024; Height = 1536; Hash = '6DF4E192E7A01B117CDB52F4E65604602A29C21369F65EDF54073DCF96C4AF5D' }
    @{ Name = 'CarbineAndRifles.png'; Width = 1024; Height = 1536; Hash = '25A02EF78927137CADB48711048053D04A0F24530235CABDED27B204BE98D351' }
    @{ Name = 'LegendaryWeapons.png'; Width = 1024; Height = 1536; Hash = 'F11D20C33B7DCBC03424A9D653A8A0F5C9A0953F572E1F1987990710C8F829F9' }
    @{ Name = 'WeaponMuzzleEffects.png'; Width = 1536; Height = 1024; Hash = '12883A22C5A60C7934E2D9A58FF4092622C458CA91800875E425F92C9757A644' }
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

        if ($bitmap.Width -ne $sheet.Width -or $bitmap.Height -ne $sheet.Height) {
            throw "Unexpected source dimensions for $($sheet.Name)."
        }

        if (-not [System.Drawing.Image]::IsAlphaPixelFormat($bitmap.PixelFormat) -or $bitmap.GetPixel(0, 0).A -ne 0) {
            throw "Expected an alpha channel and a transparent top-left pixel for $($sheet.Name)."
        }
    }
    finally {
        $bitmap.Dispose()
    }

    Write-Output "PASS $($sheet.Name)"
}
