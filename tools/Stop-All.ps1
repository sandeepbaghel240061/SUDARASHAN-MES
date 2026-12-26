<#
.SYNOPSIS  Stops the SUDARASHAN-MES services (only processes of this solution folder).
.EXAMPLE   .\Stop-All.ps1
.EXAMPLE   .\Stop-All.ps1 -Only web
#>
param([string[]]$Only)

$ErrorActionPreference = "Stop"
Import-Module (Join-Path $PSScriptRoot "MesTools.psm1") -Force

# Stop in reverse start order: edge and apps first, API last.
$services = @(Get-MesServiceList -Keys $Only -IncludeOptional)
[array]::Reverse($services)
foreach ($service in $services) { Stop-MesService -Service $service }
