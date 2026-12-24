#Requires -Version 7.0
$ErrorActionPreference = 'Stop'

$sourcePath = Join-Path $PSScriptRoot '../Assets/Features/Heroes/StarterDefenderAttack.cs'
Add-Type -Path $sourcePath

function Assert-Rule([bool] $condition, [string] $message) {
    if (!$condition) {
        throw $message
    }
}

function Assert-OutOfRange([scriptblock] $operation, [string] $parameterName) {
    try {
        & $operation
        throw "Expected ArgumentOutOfRangeException for $parameterName."
    }
    catch [System.ArgumentOutOfRangeException] {
        Assert-Rule ($_.Exception.ParamName -eq $parameterName) "Expected the exception to identify $parameterName."
    }
}

$attack = [Survive.Heroes.StarterDefenderAttack]::new(1.0, 7)
$hits = [Collections.Generic.List[int]]::new()
$applyDamage = [Action[int]] { param($amount) $hits.Add($amount) }

$attack.Tick(2.0, $null)
$attack.Tick(0.0, $applyDamage)
Assert-Rule ($hits.Count -eq 1 -and $hits[0] -eq 7) 'The first eligible tick must immediately apply the configured damage.'

$attack.Tick(0.75, $applyDamage)
Assert-Rule ($hits.Count -eq 1) 'The defender must wait for the full attack interval.'
$attack.Tick(0.25, $applyDamage)
Assert-Rule ($hits.Count -eq 2) 'The defender must attack at the cooldown boundary.'

$attack.Tick(1.0, $null)
Assert-Rule ($hits.Count -eq 2) 'An idle tick must leave the hit count unchanged.'
$attack.Tick(0.0, $applyDamage)
Assert-Rule ($hits.Count -eq 3) 'An idle tick must advance cooldown so the defender can attack when a target arrives.'

$attack.Tick(5.0, $applyDamage)
Assert-Rule ($hits.Count -eq 4) 'A long tick must apply at most one hit.'

$otherAttack = [Survive.Heroes.StarterDefenderAttack]::new(1.0, 3)
$otherAttack.Tick(0.0, $applyDamage)
Assert-Rule ($hits.Count -eq 5 -and $hits[4] -eq 3) 'A second defender must use its own damage and cooldown.'
$attack.Tick(0.0, $applyDamage)
Assert-Rule ($hits.Count -eq 5) 'The first defender must still be cooling down.'

foreach ($interval in @(0.0, -1.0, [double]::NaN, [double]::PositiveInfinity)) {
    Assert-OutOfRange { $null = [Survive.Heroes.StarterDefenderAttack]::new($interval, 7) } 'attackIntervalSeconds'
}
foreach ($damage in @(0, -1)) {
    Assert-OutOfRange { $null = [Survive.Heroes.StarterDefenderAttack]::new(1.0, $damage) } 'damagePerAttack'
}
foreach ($elapsed in @(-1.0, [double]::NaN, [double]::PositiveInfinity)) {
    Assert-OutOfRange { $attack.Tick($elapsed, $applyDamage) } 'elapsedSeconds'
}
Assert-Rule ($hits.Count -eq 5) 'Invalid tick inputs must leave the hit count unchanged.'
$attack.Tick(1.0, $applyDamage)
Assert-Rule ($hits.Count -eq 6 -and $hits[5] -eq 7) 'The defender must continue attacking on a valid tick after invalid inputs.'

Write-Output 'All starter defender attack checks passed.'
