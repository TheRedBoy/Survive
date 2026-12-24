$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$files = @(Get-ChildItem (Join-Path $PSScriptRoot 'Frames') -Filter 'Runner_Run_*.png' | Sort-Object Name)
$tests = 0
function Check($condition, $message) { $script:tests++; if (-not $condition) { throw "FAIL: $message" }; Write-Output "PASS: $message" }
Check ($files.Count -eq 6) 'six frames'
$bottoms = @()
foreach ($file in $files) {
    $image = [System.Drawing.Bitmap]::FromFile($file.FullName)
    try {
        Check ($image.Width -eq 400 -and $image.Height -eq 650) "$($file.Name) canvas 400 x 650"
        Check ([System.Drawing.Image]::IsAlphaPixelFormat($image.PixelFormat) -and $image.GetPixel(0,0).A -eq 0) "$($file.Name) alpha and transparent corner"
        $minX = 400; $maxX = -1; $minY = 650; $maxY = -1; $count = 0
        for ($y=0; $y -lt 650; $y+=2) { for ($x=0; $x -lt 400; $x+=2) { if ($image.GetPixel($x,$y).A -gt 20) { $count++; $minX=[Math]::Min($minX,$x); $maxX=[Math]::Max($maxX,$x); $minY=[Math]::Min($minY,$y); $maxY=[Math]::Max($maxY,$y) } } }
        Check ($count -gt 10000 -and $minX -ge 2 -and $maxX -le 397 -and $minY -gt 2 -and $maxY -lt 648 -and [Math]::Abs(($minX+$maxX)/2-200) -le 3) "$($file.Name) centered, populated and unclipped"
        $bottoms += $maxY
    } finally { $image.Dispose() }
}
Check (@($bottoms | Where-Object { $_ -ge 546 -and $_ -le 558 }).Count -ge 2) 'multiple contact poses near baseline y=554'
Check (@($bottoms | Where-Object { $_ -lt 540 }).Count -ge 1) 'airborne pose above baseline'
Check (@($bottoms | Where-Object { $_ -gt 558 }).Count -eq 0) 'no pose below baseline tolerance'
Write-Output "$tests checks passed; 0 failed"
