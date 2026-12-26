<#
.SYNOPSIS  Stops and starts the services again (rebuilds first unless -SkipBuild).
.EXAMPLE   .\Restart-All.ps1
.EXAMPLE   .\Restart-All.ps1 -Only api -SkipBuild
#>
param(
    [string[]]$Only,
    [switch]$IncludeOptional,
    [switch]$SkipBuild,
    [switch]$OpenBrowser
)

$ErrorActionPreference = "Stop"
& (Join-Path $PSScriptRoot "Stop-All.ps1") -Only $Only
Start-Sleep -Seconds 2
& (Join-Path $PSScriptRoot "Start-All.ps1") -Only $Only -IncludeOptional:$IncludeOptional -SkipBuild:$SkipBuild -OpenBrowser:$OpenBrowser
