# Shared helpers for the SUDARASHAN-MES run scripts (Windows PowerShell 5.1 or PowerShell 7).
# Only processes that this module started (recorded in tools\.run\*.pid) or that belong to this
# solution folder are ever stopped. Nothing outside the solution is touched.

Set-StrictMode -Version Latest

$script:ToolsFolder = $PSScriptRoot
$script:SolutionFolder = Split-Path -Parent $script:ToolsFolder
$script:RunFolder = Join-Path $script:ToolsFolder ".run"
$script:LogFolder = Join-Path $script:RunFolder "logs"

function Get-MesSolutionFolder { return $script:SolutionFolder }

function Get-MesServiceList {
    param([string[]]$Keys, [switch]$IncludeOptional)

    $manifestPath = Join-Path $script:ToolsFolder "services.json"
    $manifest = Get-Content -Raw -Path $manifestPath | ConvertFrom-Json
    $services = @($manifest.services | Sort-Object startOrder)

    if ($Keys -and $Keys.Count -gt 0) {
        $unknownKeys = @($Keys | Where-Object { $services.key -notcontains $_ })
        if ($unknownKeys.Count -gt 0) {
            throw "Unknown service key(s): $($unknownKeys -join ', '). Valid keys: $($services.key -join ', ')"
        }
        return @($services | Where-Object { $Keys -contains $_.key })
    }

    if ($IncludeOptional) { return $services }
    return @($services | Where-Object { -not $_.PSObject.Properties["optional"] -or -not $_.optional })
}

function Get-MesSettings {
    $manifest = Get-Content -Raw -Path (Join-Path $script:ToolsFolder "services.json") | ConvertFrom-Json
    return $manifest
}

function Get-PidFilePath {
    param($Service)
    return (Join-Path $script:RunFolder ("{0}.pid" -f $Service.key))
}

function Get-RecordedProcess {
    # Returns the live process recorded for the service, or $null (also cleans a stale pid file).
    param($Service)

    $pidFilePath = Get-PidFilePath -Service $Service
    if (-not (Test-Path $pidFilePath)) { return $null }

    $recordedProcessId = [int](Get-Content -Raw -Path $pidFilePath).Trim()
    $process = Get-Process -Id $recordedProcessId -ErrorAction SilentlyContinue
    if ($null -eq $process) {
        Remove-Item $pidFilePath -Force -ErrorAction SilentlyContinue
        return $null
    }
    return $process
}

function Get-PortOwnerProcessId {
    param([int]$Port)
    if ($Port -le 0) { return $null }
    $connection = Get-NetTCPConnection -State Listen -LocalPort $Port -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($null -eq $connection) { return $null }
    return [int]$connection.OwningProcess
}

function Test-ProcessBelongsToSolution {
    # True only when the process command line or executable path points inside this solution folder.
    param([int]$ProcessId)

    $processInformation = Get-CimInstance Win32_Process -Filter "ProcessId = $ProcessId" -ErrorAction SilentlyContinue
    if ($null -eq $processInformation) { return $false }

    $commandLine = [string]$processInformation.CommandLine
    $executablePath = [string]$processInformation.ExecutablePath
    $solutionFolder = $script:SolutionFolder
    return ($commandLine.IndexOf($solutionFolder, [StringComparison]::OrdinalIgnoreCase) -ge 0) -or
           ($executablePath.IndexOf($solutionFolder, [StringComparison]::OrdinalIgnoreCase) -ge 0)
}

function Stop-ProcessTree {
    param([int]$ProcessId)
    # taskkill /T ends the dotnet host together with the server child it started.
    & taskkill.exe /PID $ProcessId /T /F 2>&1 | Out-Null
}

function Get-MesServiceStatus {
    param($Service)

    $recordedProcess = Get-RecordedProcess -Service $Service
    $portOwnerProcessId = Get-PortOwnerProcessId -Port ([int]$Service.port)
    $running = ($null -ne $recordedProcess) -or ($null -ne $portOwnerProcessId -and (Test-ProcessBelongsToSolution -ProcessId $portOwnerProcessId))

    $healthText = "-"
    if ($running -and [int]$Service.port -gt 0 -and $Service.healthPath) {
        $healthUrl = "http://localhost:{0}{1}" -f $Service.port, $Service.healthPath
        try {
            $response = Invoke-WebRequest -Uri $healthUrl -UseBasicParsing -TimeoutSec 3
            $healthText = "healthy ({0})" -f [int]$response.StatusCode
        }
        catch {
            # An HTTP error status (for example 404 on a service without /health) still means the server is up.
            if ($null -ne $_.Exception.Response) { $healthText = "answering" } else { $healthText = "not answering" }
        }
    }

    $busyByOther = ($null -ne $portOwnerProcessId) -and (-not $running)
    $stateText = if ($running) { "RUNNING" } elseif ($busyByOther) { "PORT USED BY OTHER PROGRAM" } else { "stopped" }

    return [pscustomobject]@{
        Key     = $Service.key
        Service = $Service.title
        Port    = if ([int]$Service.port -gt 0) { $Service.port } else { "-" }
        State   = $stateText
        Health  = $healthText
        ProcessId = if ($null -ne $recordedProcess) { $recordedProcess.Id } elseif ($running) { $portOwnerProcessId } else { "-" }
    }
}

function Build-MesSolution {
    param([string]$Configuration, [string[]]$ProjectFolders)

    foreach ($projectFolder in $ProjectFolders) {
        $projectPath = Join-Path $script:SolutionFolder $projectFolder
        Write-Host ("Building {0} ..." -f $projectFolder)
        & dotnet build $projectPath -c $Configuration --nologo -v quiet
        if ($LASTEXITCODE -ne 0) { throw "Build failed for $projectFolder. Fix the build, then start again." }
    }
}

function Start-MesService {
    param($Service, [string]$Configuration, [string]$EnvironmentName)

    $existingProcess = Get-RecordedProcess -Service $Service
    if ($null -ne $existingProcess) {
        Write-Host ("{0} is already running (process {1})." -f $Service.title, $existingProcess.Id)
        return
    }

    $portOwnerProcessId = Get-PortOwnerProcessId -Port ([int]$Service.port)
    if ($null -ne $portOwnerProcessId) {
        Write-Warning ("Port {0} is already in use (process {1}); {2} not started. Run Stop-All first if it is an old copy of this solution." -f $Service.port, $portOwnerProcessId, $Service.title)
        return
    }

    New-Item -ItemType Directory -Force -Path $script:RunFolder, $script:LogFolder | Out-Null

    $projectPath = Join-Path $script:SolutionFolder $Service.project
    $logPath = Join-Path $script:LogFolder ("{0}.log" -f $Service.key)
    $errorLogPath = Join-Path $script:LogFolder ("{0}.err.log" -f $Service.key)

    # Child processes inherit these environment variables.
    $env:DOTNET_ENVIRONMENT = $EnvironmentName
    $env:ASPNETCORE_ENVIRONMENT = $EnvironmentName
    if ([int]$Service.port -gt 0) {
        $env:ASPNETCORE_URLS = "http://localhost:{0}" -f $Service.port
    }
    else {
        Remove-Item Env:\ASPNETCORE_URLS -ErrorAction SilentlyContinue
    }

    $extraEnvironmentNames = @()
    if ($Service.PSObject.Properties["environment"]) {
        foreach ($property in $Service.environment.PSObject.Properties) {
            Set-Item -Path ("Env:\{0}" -f $property.Name) -Value $property.Value
            $extraEnvironmentNames += $property.Name
        }
    }

    $argumentList = @("run", "--no-build", "--no-launch-profile", "-c", $Configuration, "--project", "`"$projectPath`"")
    $process = Start-Process -FilePath "dotnet" -ArgumentList $argumentList -WorkingDirectory $projectPath `
        -WindowStyle Hidden -PassThru -RedirectStandardOutput $logPath -RedirectStandardError $errorLogPath

    foreach ($environmentName in $extraEnvironmentNames) { Remove-Item ("Env:\{0}" -f $environmentName) -ErrorAction SilentlyContinue }

    Set-Content -Path (Get-PidFilePath -Service $Service) -Value $process.Id
    Write-Host ("Started {0} (process {1}), log: {2}" -f $Service.title, $process.Id, $logPath)
}

function Stop-MesService {
    param($Service)

    $stoppedAnything = $false
    $recordedProcess = Get-RecordedProcess -Service $Service
    if ($null -ne $recordedProcess) {
        Stop-ProcessTree -ProcessId $recordedProcess.Id
        $stoppedAnything = $true
    }

    # A server started earlier by Visual Studio or dotnet run from this folder: stop it only if it is ours.
    $portOwnerProcessId = Get-PortOwnerProcessId -Port ([int]$Service.port)
    if ($null -ne $portOwnerProcessId -and (Test-ProcessBelongsToSolution -ProcessId $portOwnerProcessId)) {
        Stop-ProcessTree -ProcessId $portOwnerProcessId
        $stoppedAnything = $true
    }

    Remove-Item (Get-PidFilePath -Service $Service) -Force -ErrorAction SilentlyContinue

    if ($stoppedAnything) { Write-Host ("Stopped {0}." -f $Service.title) }
    else { Write-Host ("{0} was not running." -f $Service.title) }
}

function Wait-MesServiceHealthy {
    param($Service, [int]$TimeoutSeconds = 90)

    if ([int]$Service.port -le 0 -or -not $Service.healthPath) { return $true }
    $healthUrl = "http://localhost:{0}{1}" -f $Service.port, $Service.healthPath
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        try {
            $response = Invoke-WebRequest -Uri $healthUrl -UseBasicParsing -TimeoutSec 3
            if ([int]$response.StatusCode -lt 500) { return $true }
        }
        catch {
            if ($null -ne $_.Exception.Response) { return $true }
        }
        if ($null -eq (Get-RecordedProcess -Service $Service)) { return $false }
        Start-Sleep -Seconds 2
    }
    return $false
}

Export-ModuleMember -Function Get-MesSolutionFolder, Get-MesServiceList, Get-MesSettings, Get-MesServiceStatus, `
    Build-MesSolution, Start-MesService, Stop-MesService, Wait-MesServiceHealthy
