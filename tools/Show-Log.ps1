<#
.SYNOPSIS  Shows the last lines of a service log (add -Follow to keep watching).
.EXAMPLE   .\Show-Log.ps1 api -Follow
#>
param(
    [Parameter(Mandatory = $true)][string]$Key,
    [int]$Lines = 60,
    [switch]$Follow,
    [switch]$Errors
)

$logName = if ($Errors) { "$Key.err.log" } else { "$Key.log" }
$logPath = Join-Path $PSScriptRoot ".run\logs\$logName"
if (-not (Test-Path $logPath)) { throw "No log yet: $logPath" }
if ($Follow) { Get-Content -Path $logPath -Tail $Lines -Wait } else { Get-Content -Path $logPath -Tail $Lines }
