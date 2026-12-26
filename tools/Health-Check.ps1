<#
.SYNOPSIS  One-view health check-up of all SUDARASHAN-MES services.
.DESCRIPTION
  For each service: process alive, port listening, HTTP answer and response time, health text, recent errors in its log.
  Also checks the API-to-portal chain (portal can reach the API) and free disk space on the solution drive.
  Exit code 0 = everything healthy, 1 = something is down or unhealthy (usable from scripts).
.EXAMPLE   .\Health-Check.ps1
.EXAMPLE   .\Health-Check.ps1 -Watch 10     # repeat every 10 seconds, Ctrl+C to stop
#>
param(
    [int]$Watch = 0,
    [switch]$IncludeOptional
)

$ErrorActionPreference = "Stop"
Import-Module (Join-Path $PSScriptRoot "MesTools.psm1") -Force

function Get-RecentErrorCount {
    param([string]$ServiceKey)
    $errorLogPath = Join-Path $PSScriptRoot (".run\logs\{0}.err.log" -f $ServiceKey)
    if (-not (Test-Path $errorLogPath)) { return 0 }
    return @(Get-Content -Path $errorLogPath -Tail 200 -ErrorAction SilentlyContinue | Where-Object { $_ -match "fail|error|exception|crit" }).Count
}

function Invoke-HealthCheckOnce {
    $services = Get-MesServiceList -IncludeOptional:$IncludeOptional
    $rows = @()
    $problemCount = 0

    foreach ($service in $services) {
        $status = Get-MesServiceStatus -Service $service
        $responseMilliseconds = "-"
        $verdict = "OK"

        if ($status.State -ne "RUNNING") {
            $verdict = "DOWN"
        }
        elseif ([int]$service.port -gt 0) {
            $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
            try {
                $null = Invoke-WebRequest -Uri ("http://localhost:{0}{1}" -f $service.port, $service.healthPath) -UseBasicParsing -TimeoutSec 5
            }
            catch {
                if ($null -eq $_.Exception.Response) { $verdict = "NOT ANSWERING" }
            }
            $stopwatch.Stop()
            $responseMilliseconds = [int]$stopwatch.ElapsedMilliseconds
            if ($verdict -eq "OK" -and $responseMilliseconds -gt 2000) { $verdict = "SLOW" }
        }

        $errorCount = Get-RecentErrorCount -ServiceKey $service.key
        if ($verdict -eq "OK" -and $errorCount -gt 0) { $verdict = "OK (errors in log)" }
        if ($verdict -ne "OK" -and $verdict -ne "OK (errors in log)") { $problemCount++ }

        $rows += [pscustomobject]@{
            Service        = $service.title
            Port           = $status.Port
            Verdict        = $verdict
            "Answer (ms)"  = $responseMilliseconds
            "Log errors"   = $errorCount
            ProcessId      = $status.ProcessId
        }
    }

    # Chain check: the portal reports healthy only when it can also reach the API.
    $apiService = $services | Where-Object { $_.key -eq "api" }
    $webService = $services | Where-Object { $_.key -eq "web" }
    $chainText = "skipped"
    if ($apiService -and $webService) {
        try {
            $apiResponse = Invoke-WebRequest -Uri "http://localhost:$($apiService.port)/health" -UseBasicParsing -TimeoutSec 5
            $chainText = "API health body: " + ([string]$apiResponse.Content).Trim()
        }
        catch { $chainText = "API health call failed"; $problemCount++ }
    }

    $drive = Get-PSDrive -Name ((Get-MesSolutionFolder).Substring(0, 1)) -ErrorAction SilentlyContinue
    $freeGigabytes = if ($drive) { [math]::Round($drive.Free / 1GB, 1) } else { "?" }
    if ($drive -and $freeGigabytes -lt 2) { $problemCount++ }

    Write-Host ""
    Write-Host ("SUDARASHAN-MES health check-up  {0}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"))
    $rows | Format-Table -AutoSize
    Write-Host $chainText
    Write-Host ("Free disk space on solution drive: {0} GB" -f $freeGigabytes)
    if ($problemCount -eq 0) { Write-Host "RESULT: all services healthy" -ForegroundColor Green }
    else { Write-Host ("RESULT: {0} problem(s) found. Use Show-Log.ps1 <key> -Errors to see why." -f $problemCount) -ForegroundColor Red }
    return $problemCount
}

do {
    $problems = Invoke-HealthCheckOnce
    if ($Watch -gt 0) { Start-Sleep -Seconds $Watch }
} while ($Watch -gt 0)

exit ([int]($problems -gt 0))
