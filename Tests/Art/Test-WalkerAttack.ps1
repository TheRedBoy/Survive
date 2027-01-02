$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$walker = Join-Path $PSScriptRoot '../../Assets/Features/Enemies/Walker'
$frames = @(Get-ChildItem "$walker/Frames/walker_attack_*.png" | Sort-Object Name)
if ($frames.Count -ne 18) { throw 'Expected an 18-frame strike.' }

$reach = @()
$guids = @()
foreach ($frame in $frames) {
    $guids += (Get-Content "$($frame.FullName).meta" | Select-String '^guid: ').Line.Substring(6)
    $image = [Drawing.Bitmap]::new($frame.FullName)
    try {
        if ($image.Width -ne 608 -or $image.Height -ne 448 -or
            -not [Drawing.Image]::IsAlphaPixelFormat($image.PixelFormat)) {
            throw "Incorrect canvas or transparency in $($frame.Name)."
        }
        $contact = @(foreach ($x in 0..607) {
            if ($image.GetPixel($x, 431).A -ge 128) { $x }
        })
        if ($contact[0] -ne 265 -or $contact[-1] -ne 371) {
            throw "Boots shifted in $($frame.Name)."
        }

        # Measure the extended hand and check the impact silhouette.
        $tip = 0
        foreach ($y in 180..319) {
            for ($x = 607; $x -gt $tip; $x--) {
                if ($image.GetPixel($x, $y).A -ge 128) {
                    $tip = $x
                    break
                }
            }
        }
        $reach += $tip
        if ($frame.Name -eq 'walker_attack_05.png') {
            if ($image.GetPixel(586, 217).A -lt 128) { throw 'Missing leading fingertip.' }
            $head = 0
            while ($head -lt 100 -and $image.GetPixel(465, $head).A -lt 128) { $head++ }
            if ($head -lt 65 -or $head -gt 85) { throw 'Unexpected head height at impact.' }
        }
    }
    finally {
        $image.Dispose()
    }
}
if ($reach[4] -lt 575 -or $reach[4] -ne ($reach | Measure-Object -Maximum).Maximum -or
    $reach[3] -ge $reach[4] -or $reach[5] -ge $reach[4] -or $reach[-1] -gt 420) {
    throw 'Expected full extension at frame 05 followed by recovery.'
}

$animation = Get-Content "$walker/WalkerAnimationSet.asset" -Raw
$atlas = Get-Content "$walker/WalkerAtlas.spriteatlasv2" -Raw
foreach ($asset in $animation, $atlas) {
    $references = [regex]::Matches($asset, 'fileID: 21300000, guid: ([0-9a-f]{32})')
    for ($i = 0; $i -lt $frames.Count; $i++) {
        if ($references[24 + $i].Groups[1].Value -ne $guids[$i]) {
            throw "Incorrect strike order for $($frames[$i].Name)."
        }
    }
}
Write-Output 'Passed 18 Walker attack poses, planted boots, impact reach and reference order.'
