#Requires -Version 7.0
$ErrorActionPreference = 'Stop'

$sourcePath = Join-Path $PSScriptRoot '../Assets/Features/Shelter/BarricadeHealth.cs'
$source = Get-Content -LiteralPath $sourcePath -Raw
# Stand-ins let the health rules run outside the Unity Editor.
$unityStubs = @'
namespace UnityEngine
{
    public class MonoBehaviour {}
    public class DisallowMultipleComponent : System.Attribute {}
    public class SerializeField : System.Attribute {}
    public class MinAttribute : System.Attribute { public MinAttribute(float value) {} }
    public static class Mathf { public static int Max(int a, int b) => System.Math.Max(a, b); }
}
'@
Add-Type -TypeDefinition ($source + [Environment]::NewLine + $unityStubs)

$barricade = [Survive.Shelter.BarricadeHealth]::new()
$otherBarricade = [Survive.Shelter.BarricadeHealth]::new()
$observedHealth = [Collections.Generic.List[int]]::new()
$barricade.add_Destroyed([Action] { $observedHealth.Add($barricade.CurrentHealth) })

if ($barricade.MaxHealth -ne 100 -or $barricade.CurrentHealth -ne 100 -or $barricade.IsDestroyed) {
    throw 'The barricade must start intact at its default maximum health.'
}

$barricade.TakeDamage(0)
$barricade.TakeDamage([int]::MinValue)
if ($barricade.CurrentHealth -ne 100 -or $observedHealth.Count -ne 0) {
    throw 'Nonpositive damage must leave health and destruction notifications unchanged.'
}

$barricade.TakeDamage(35)
if ($barricade.CurrentHealth -ne 65 -or $barricade.IsDestroyed -or $observedHealth.Count -ne 0) {
    throw 'A nonlethal hit must subtract damage without destroying the barricade.'
}

$barricade.TakeDamage([int]::MaxValue)
if ($barricade.CurrentHealth -ne 0 -or !$barricade.IsDestroyed -or
    $observedHealth.Count -ne 1 -or $observedHealth[0] -ne 0) {
    throw 'Overkill must clamp health to zero and publish destruction after updating health.'
}

$barricade.TakeDamage(1)
if ($barricade.CurrentHealth -ne 0 -or $observedHealth.Count -ne 1) {
    throw 'Damage after destruction must leave health at zero and must not notify again.'
}

if ($otherBarricade.CurrentHealth -ne 100 -or $otherBarricade.IsDestroyed) {
    throw 'Damage to one barricade must leave a separate instance intact.'
}

$otherBarricade.TakeDamage($otherBarricade.MaxHealth)
if ($otherBarricade.CurrentHealth -ne 0 -or !$otherBarricade.IsDestroyed) {
    throw 'Damage equal to current health must destroy the barricade.'
}

Write-Output 'All seven barricade health checks passed.'
