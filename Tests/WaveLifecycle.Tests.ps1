#Requires -Version 7.0
$ErrorActionPreference = 'Stop'

$sourcePath = Join-Path $PSScriptRoot '../Assets/Features/Domain/WaveLifecycle.cs'
Add-Type -Path $sourcePath

function Assert-Rule([bool] $condition, [string] $message) {
    if (!$condition) {
        throw $message
    }
}

$wave = [Survive.Waves.WaveLifecycle]::new()
Assert-Rule ($wave.State -eq 'Ready') 'A new wave must be ready.'
Assert-Rule (!$wave.TryResolve($true, 0, $true) -and $wave.State -eq 'Ready') 'A wave must stay ready until started.'
Assert-Rule ($wave.TryStart() -and $wave.State -eq 'Active') 'The first start must activate the wave.'
Assert-Rule (!$wave.TryStart() -and $wave.State -eq 'Active') 'An active wave must reject another start.'

Assert-Rule (!$wave.TryResolve($false, 0, $false) -and $wave.State -eq 'Active') 'An empty lane between spawns must keep the wave active.'
Assert-Rule (!$wave.TryResolve($true, 1, $false) -and $wave.State -eq 'Active') 'A surviving enemy must keep the wave active after spawning ends.'
Assert-Rule ($wave.TryResolve($true, 0, $false) -and $wave.State -eq 'Victory') 'Clearing the last enemy after spawning ends must give victory.'
Assert-Rule (!$wave.TryResolve($true, 0, $false)) 'Repeated victory inputs must not signal completion twice.'
Assert-Rule (!$wave.TryResolve($true, 0, $true) -and !$wave.TryStart() -and $wave.State -eq 'Victory') 'Victory must remain final.'

$defeatedWave = [Survive.Waves.WaveLifecycle]::new()
Assert-Rule ($defeatedWave.TryStart()) 'The defeat case must start.'
Assert-Rule ($defeatedWave.TryResolve($false, 2, $true) -and $defeatedWave.State -eq 'Defeat') 'Barricade destruction must end the wave immediately.'
Assert-Rule (!$defeatedWave.TryResolve($false, 2, $true)) 'Repeated defeat inputs must not signal completion twice.'
Assert-Rule (!$defeatedWave.TryResolve($true, 0, $false) -and !$defeatedWave.TryStart() -and $defeatedWave.State -eq 'Defeat') 'Defeat must remain final.'

$simultaneousWave = [Survive.Waves.WaveLifecycle]::new()
Assert-Rule ($simultaneousWave.TryStart()) 'The simultaneous finish case must start.'
Assert-Rule ($simultaneousWave.TryResolve($true, 0, $true) -and $simultaneousWave.State -eq 'Defeat') 'Defeat must take precedence when both outcomes qualify.'

$invalidInputWave = [Survive.Waves.WaveLifecycle]::new()
Assert-Rule ($invalidInputWave.TryStart()) 'The invalid input case must start.'
try {
    $null = $invalidInputWave.TryResolve($true, -1, $true)
    throw 'A negative living enemy count must throw ArgumentOutOfRangeException.'
}
catch [System.ArgumentOutOfRangeException] {
    Assert-Rule ($_.Exception.ParamName -eq 'livingEnemyCount') 'The exception must identify the invalid argument.'
}
Assert-Rule ($invalidInputWave.State -eq 'Active') 'A rejected count must leave the wave active.'
Assert-Rule ($invalidInputWave.TryResolve($true, 0, $false) -and $invalidInputWave.State -eq 'Victory') 'Valid inputs must still be able to resolve the wave after a rejected count.'

Write-Output 'All 19 wave lifecycle checks passed.'
