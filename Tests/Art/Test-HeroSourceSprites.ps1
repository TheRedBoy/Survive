$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$artDirectory = Join-Path $PSScriptRoot '../../ArtReview/Heroes'
$expectedHashes = [ordered]@{
    'Hero01.png' = '19D5598FA02A9DA43C9FBCBF6D34B2AF67765DF261E1419CD3A59A4419459951'
    'Hero02.png' = '56841FE22295D49889F236F2487468C0AEE3E5E4DEA8B9C48ED87B8E8CEFF4F5'
    'Hero03.png' = 'E3D04527CC10C6BF0AEDF4CD31470233A75F9D1CAF5E73A55601B4A62B40A2A0'
    'Hero04.png' = '1696CCD3C904A604F0B6D7E319AB2D742B526B1B229781A90733C6AF4F734FED'
    'Hero05.png' = '5F447E7431C024EC1FB5C24CA6A5F538A89D7856E31369EF573BACA7B7A921FE'
    'Hero06.png' = '3BF2365D351F9E06958E6082CD2FBCE8172F75C2D3DA45720CEBE2F914795372'
    'Hero07.png' = '31946C8681ABDA83FCABE68FA1B684167F981AFC0594A6993FE6257CA461EBDB'
    'Hero08.png' = '11CC76968FF7D10E4E092AF9680417324E7F0DDB987880AC84CCD991DA6C531C'
    'Hero09.png' = 'B0281DC8C89535C25F42B789D228C0F9853A5686319399AA8B0F5A4F1DEBFE80'
    'Hero10.png' = '59EE734ABBA87C94B0E6300805D4D7BDA9797AC3A49D4F4506B07E849915AF14'
    'Hero11.png' = 'ED9D5E35CEC12264D5B279AB8E876AD03FA451908506BE1001013BC07FC3C60E'
    'Hero12.png' = '71F235D1E7916785BF46E824F0870001ADC7025423F08F05176AF01029C234C2'
    'Hero13.png' = '3680113848055BA857D4B49F386324E626B34A906E9A9F59452F4D7101DE5D53'
    'Hero14.png' = '42D6F9E8EC53F014329A0CA356FFE9930BE65620E97E297E35A697BA1D7973A8'
    'Hero15.png' = '25C6D92AA687C86E6DAB19729F1E19E805CE1A028E6A685F1C89CB2F4238AEE9'
    'Hero16.png' = '6CB4A47FCA1E6688DE460A1E76A04D25C8F1D8F471D1761948C0A69B80EE0025'
    'Hero17.png' = 'FE7F9BA8FCECE8E2605D69528F24205F49EB71BCBC3CB27C7DECA9A431D980A8'
    'Hero18.png' = 'C1333C4E36FA67F61BA789FC22E52797E4C51489B80F69E5E165650C8647CF76'
    'Hero19.png' = 'CF888F88A25744312FBEB80655BB7A5487E31776761B670ABC7B7A226D8A1322'
    'Hero20.png' = '086C20432835099D303F0AB2CA937A2DD759EB4E3DA89876919A667C0034507B'
    'Legendary01.png' = '9D334EF22BF6BEA3118899D82234711726FD0625127DB1BA2758A88B34BB367D'
    'Legendary02.png' = '3D80CB6BB5A4FC91CAB527E7766820E2588F236A1CC38202DA1182FDB3348A2C'
    'Legendary03.png' = '032CC3689639FF58216B0EB7BF35A498E13EF6C71DEB88AF6B7CCB464AA7E158'
}

foreach ($name in $expectedHashes.Keys) {
    $heroFolder = Join-Path $artDirectory ([IO.Path]::GetFileNameWithoutExtension($name))
    $path = Join-Path $heroFolder $name
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $expectedHashes[$name]) {
        throw "Source bytes changed for $name."
    }

    $bitmap = [System.Drawing.Bitmap]::new($path)
    try {
        if ($bitmap.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid) {
            throw "Expected a PNG for $name."
        }

        if ($bitmap.Width -ne 1024 -or $bitmap.Height -ne 1536) {
            throw "Unexpected source dimensions for $name."
        }

        if (-not [System.Drawing.Image]::IsAlphaPixelFormat($bitmap.PixelFormat)) {
            throw "Expected an alpha channel for $name."
        }

        # A few original sheets have alpha values of 1 or 2 at the outer edge.
        $edgeAlpha = @(
            $bitmap.GetPixel(0, 0).A
            $bitmap.GetPixel(512, 0).A
            $bitmap.GetPixel(1023, 0).A
            $bitmap.GetPixel(0, 768).A
            $bitmap.GetPixel(1023, 768).A
            $bitmap.GetPixel(0, 1535).A
            $bitmap.GetPixel(512, 1535).A
            $bitmap.GetPixel(1023, 1535).A
        )
        if ($edgeAlpha | Where-Object { $_ -gt 2 }) {
            throw "Expected near-transparent perimeter samples for $name."
        }
    }
    finally {
        $bitmap.Dispose()
    }

    Write-Output "PASS $name"
}
