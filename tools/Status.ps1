<#
.SYNOPSIS  Shows which services are running, their port and whether they answer.
#>
param([string[]]$Only)

$ErrorActionPreference = "Stop"
Import-Module (Join-Path $PSScriptRoot "MesTools.psm1") -Force

$services = Get-MesServiceList -Keys $Only -IncludeOptional
$services | ForEach-Object { Get-MesServiceStatus -Service $_ } | Format-Table Service, Port, State, Health, ProcessId -AutoSize
