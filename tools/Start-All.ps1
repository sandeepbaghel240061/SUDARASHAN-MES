<#
.SYNOPSIS  Builds (unless -SkipBuild) and starts the SUDARASHAN-MES services in the background.
.EXAMPLE   .\Start-All.ps1                      # all services except the optional OPC simulator
.EXAMPLE   .\Start-All.ps1 -Only api,web        # just these services
.EXAMPLE   .\Start-All.ps1 -IncludeOptional     # also the OPC UA demo simulator
#>
param(
    [string[]]$Only,
    [switch]$IncludeOptional,
    [switch]$SkipBuild,
    [switch]$OpenBrowser
)

$ErrorActionPreference = "Stop"
Import-Module (Join-Path $PSScriptRoot "MesTools.psm1") -Force

$settings = Get-MesSettings
$services = Get-MesServiceList -Keys $Only -IncludeOptional:$IncludeOptional

if (-not $SkipBuild) {
    Build-MesSolution -Configuration $settings.buildConfiguration -ProjectFolders ($services | ForEach-Object { $_.project })
}

foreach ($service in $services) {
    Start-MesService -Service $service -Configuration $settings.buildConfiguration -EnvironmentName $settings.environmentName
    if ($service.key -eq "api") {
        # The portal and the other apps call the API, so wait for it before starting them.
        if (-not (Wait-MesServiceHealthy -Service $service)) { Write-Warning "The API did not answer within 90 seconds; check tools\.run\logs\api.err.log" }
    }
}

Write-Host ""
Write-Host "Waiting for the services to answer ..."
foreach ($service in $services) {
    if (-not (Wait-MesServiceHealthy -Service $service -TimeoutSeconds 60)) {
        Write-Warning ("{0} is not answering yet; see tools\.run\logs\{1}.err.log" -f $service.title, $service.key)
    }
}

& (Join-Path $PSScriptRoot "Status.ps1") -Only ($services | ForEach-Object { $_.key })

if ($OpenBrowser) {
    foreach ($service in $services) {
        if ([int]$service.port -gt 0 -and $service.openPath) { Start-Process ("http://localhost:{0}{1}" -f $service.port, $service.openPath) }
    }
}
