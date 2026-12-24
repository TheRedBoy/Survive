#Requires -Version 7.0
$ErrorActionPreference = 'Stop'

$sourcePath = Join-Path $PSScriptRoot '../Assets/Features/Shelter/ShelterRoomState.cs'
Add-Type -Path $sourcePath

# Passing Missing uses the optional C# constructor argument's actual default.
$constructor = [Survive.Shelter.ShelterRoomState].GetConstructor([type[]] @([bool]))
$room = $constructor.Invoke([object[]] @([Type]::Missing))
$otherRoom = [Survive.Shelter.ShelterRoomState]::new($false)
$clearedRoom = [Survive.Shelter.ShelterRoomState]::new($true)

if ($room.IsCleared) {
    throw 'A room constructed with the default argument must start locked.'
}

if (!$room.TryClear() -or !$room.IsCleared) {
    throw 'The first clear must succeed and mark the room as cleared.'
}

if ($room.TryClear() -or !$room.IsCleared) {
    throw 'A repeated clear must fail and leave the room cleared.'
}

if (!$clearedRoom.IsCleared -or $clearedRoom.TryClear() -or !$clearedRoom.IsCleared) {
    throw 'An initially cleared room must reject a clear and remain cleared.'
}

if ($otherRoom.IsCleared) {
    throw 'Clearing one room must leave a different locked room locked.'
}

Write-Output 'All five shelter room state checks passed.'
