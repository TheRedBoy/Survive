#Requires -Version 7.0
param(
    [string] $UnityPath = "$env:ProgramFiles/Unity 2022.1.24f1/Editor/Unity.exe"
)

$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
    throw "Unity Editor not found at $UnityPath. Pass its executable path with -UnityPath."
}

$repository = Split-Path -Parent $PSScriptRoot
$testProject = Join-Path $repository "Logs/ZombieMovementTests-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path "$testProject/Assets/Editor", "$testProject/Packages", "$testProject/ProjectSettings" | Out-Null
Copy-Item -LiteralPath "$repository/ProjectSettings/ProjectVersion.txt" -Destination "$testProject/ProjectSettings"
Copy-Item -LiteralPath "$repository/Assets/Features/Enemies/ZombieMovement.cs" -Destination "$testProject/Assets"
Copy-Item -LiteralPath "$PSScriptRoot/ZombieMovementRegression.cs" -Destination "$testProject/Assets/Editor"
'{"dependencies":{}}' | Set-Content -LiteralPath "$testProject/Packages/manifest.json"

$logPath = Join-Path $testProject 'unity.log'
$unityArguments = '-batchmode -nographics -projectPath "{0}" -executeMethod ZombieMovementRegression.Run -logFile "{1}"' -f $testProject, $logPath
$editor = Start-Process -FilePath $UnityPath -ArgumentList $unityArguments -WindowStyle Hidden -PassThru
if (!$editor.WaitForExit(120000)) {
    $editor.Kill()
    throw "Zombie movement tests timed out. Unity log is at $logPath."
}

if ($editor.ExitCode -ne 0 -or !(Select-String -LiteralPath $logPath -SimpleMatch -Quiet 'Zombie movement regressions passed')) {
    throw "Zombie movement tests failed (Unity exit code $($editor.ExitCode)). Unity log is at $logPath."
}

Write-Output "Zombie movement regressions passed. Unity log is at $logPath."
