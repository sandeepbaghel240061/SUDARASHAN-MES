<#
.SYNOPSIS  Opens the running web apps in the browser.
.EXAMPLE   .\Open-Apps.ps1            # all running web apps
.EXAMPLE   .\Open-Apps.ps1 -Only web
#>
param([string[]]$Only)

$ErrorActionPreference = "Stop"
Import-Module (Join-Path $PSScriptRoot "MesTools.psm1") -Force

foreach ($service in (Get-MesServiceList -Keys $Only)) {
    if ([int]$service.port -le 0 -or -not $service.openPath) { continue }
    if ((Get-MesServiceStatus -Service $service).State -eq "RUNNING") {
        Start-Process ("http://localhost:{0}{1}" -f $service.port, $service.openPath)
    }
    else {
        Write-Host ("{0} is not running; skipped." -f $service.title)
    }
}
