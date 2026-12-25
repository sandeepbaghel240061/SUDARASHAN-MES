<#
.SYNOPSIS
    Installs SUDARASHAN-MES on a Windows server or PC as Windows services.

.DESCRIPTION
    Run from the unpacked release package, in an elevated (administrator) PowerShell. The script
      - copies the API, the portal and (optionally) the Process Builder to the install directory,
      - stores the settings and secrets as environment variables of each service (not in a file in the install folder),
      - creates the Windows services with automatic restart, opens the firewall ports,
      - starts the API (which applies the database migrations and creates the first administrator),
      - then the portal and the Process Builder, and checks their /health addresses.

    Prepare first: an empty live database (for example sudarashanPDS) and, if you want history archiving, an empty
    history database (for example SudarshanODS), both reachable with the connection strings you pass.

.EXAMPLE
    .\install.ps1 -DatabaseProvider SqlServer `
        -ConnectionString "Server=.;Database=sudarashanPDS;Integrated Security=true;TrustServerCertificate=true" `
        -ArchiveConnectionString "Server=.;Database=SudarshanODS;Integrated Security=true;TrustServerCertificate=true" `
        -AdminPassword (Read-Host -AsSecureString "First administrator password")

.EXAMPLE
    .\install.ps1 -ConnectionString "..." -AdminPassword $secure -WhatIf     # shows what would happen
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [ValidateSet('SqlServer', 'PostgreSql', 'Oracle')]
    [string] $DatabaseProvider = 'SqlServer',

    [Parameter(Mandatory = $true)]
    [string] $ConnectionString,

    # The history database. Leave empty to run without archiving.
    [string] $ArchiveConnectionString = '',

    # The password of the first administrator (the portal makes the administrator change it at first sign-in).
    [Parameter(Mandatory = $true)]
    [securestring] $AdminPassword,

    # 32 or more characters. Generated when left out; keep the same key when you reinstall, or users are signed out.
    [string] $JwtSigningKey = '',

    [string] $InstallDirectory = (Join-Path $env:ProgramFiles 'Sudarashan MES'),
    [string] $DataDirectory = (Join-Path $env:ProgramData 'Sudarashan MES'),

    [int] $ApiPort = 5101,
    [int] $WebPort = 5100,
    [int] $ProcessBuilderPort = 5102,
    [int] $GlobalProcessManagerPort = 5103,
    [int] $ConfigurationManagerPort = 5104,

    [switch] $SkipProcessBuilder,
    [switch] $SkipGlobalProcessManager,
    [switch] $SkipConfigurationManager,
    [switch] $SkipFirewall,

    # Put the demonstration data (a simulated torque machine TRQ-0001) in the database. Never in production.
    [switch] $DemoData
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$serviceNames = [ordered]@{
    Api            = 'SudarshanMES-Api'
    Web            = 'SudarshanMES-Web'
    ProcessBuilder = 'SudarshanMES-ProcessBuilder'
    GlobalProcessManager = 'SudarshanMES-GlobalProcessManager'
    ConfigurationManager = 'SudarshanMES-ConfigurationManager'
}

function Test-Administrator {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object Security.Principal.WindowsPrincipal($identity)
    return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function ConvertTo-PlainText([securestring] $secureText) {
    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureText)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer) }
}

function New-RandomKey {
    $bytes = New-Object byte[] 48
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    return [Convert]::ToBase64String($bytes)
}

# The settings of a service are kept in the registry value "Environment" of the service key.
# Only administrators can read it, and the service sees the entries as environment variables.
function Set-ServiceEnvironment([string] $serviceName, [hashtable] $settings) {
    $lines = @()
    foreach ($name in ($settings.Keys | Sort-Object)) {
        $lines += ('{0}={1}' -f $name, $settings[$name])
    }
    $registryPath = "HKLM:\SYSTEM\CurrentControlSet\Services\$serviceName"
    Set-ItemProperty -Path $registryPath -Name 'Environment' -Type MultiString -Value $lines
}

function Install-MesService {
    param(
        [string] $ServiceName,
        [string] $DisplayName,
        [string] $Description,
        [string] $ApplicationDirectory,
        [string] $ExecutableName,
        [hashtable] $Settings
    )

    $executablePath = Join-Path $ApplicationDirectory $ExecutableName
    $existing = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
    if ($existing) {
        Write-Host "  Stopping the existing service $ServiceName"
        if ($PSCmdlet.ShouldProcess($ServiceName, 'Stop service')) {
            Stop-Service -Name $ServiceName -Force
            $existing.WaitForStatus('Stopped', [TimeSpan]::FromSeconds(60))
        }
    }

    Write-Host "  Copying files to $ApplicationDirectory"
    if ($PSCmdlet.ShouldProcess($ApplicationDirectory, 'Copy application files')) {
        New-Item -ItemType Directory -Force -Path $ApplicationDirectory | Out-Null
        Copy-Item -Path (Join-Path $script:SourceDirectory '*') -Destination $ApplicationDirectory -Recurse -Force
    }

    if (-not $existing) {
        Write-Host "  Creating the service $ServiceName"
        if ($PSCmdlet.ShouldProcess($ServiceName, 'Create service')) {
            New-Service -Name $ServiceName -BinaryPathName "`"$executablePath`"" -DisplayName $DisplayName `
                -Description $Description -StartupType Automatic | Out-Null
        }
    }

    if ($PSCmdlet.ShouldProcess($ServiceName, 'Write settings and recovery options')) {
        Set-ServiceEnvironment -serviceName $ServiceName -settings $Settings
        # Restart after 5 s, 15 s, and 60 s; forget failures after a day.
        & sc.exe failure $ServiceName reset= 86400 actions= restart/5000/restart/15000/restart/60000 | Out-Null
    }
}

function Wait-ForHealth([string] $name, [string] $url, [int] $timeoutSeconds) {
    $deadline = (Get-Date).AddSeconds($timeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        try {
            $response = Invoke-WebRequest -Uri $url -UseBasicParsing -TimeoutSec 5
            if ($response.StatusCode -eq 200) {
                Write-Host "  $name is healthy ($url)"
                return
            }
        }
        catch {
            Start-Sleep -Seconds 3
        }
    }
    throw "$name did not become healthy within $timeoutSeconds seconds ($url). See the Windows event log and $DataDirectory\logs."
}

if (-not (Test-Administrator)) {
    throw 'Run this script in an elevated PowerShell (Run as administrator).'
}

$packageDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
foreach ($folderName in 'api', 'web') {
    if (-not (Test-Path (Join-Path $packageDirectory $folderName))) {
        throw "The folder '$folderName' is missing next to install.ps1. Run the script from the unpacked release package."
    }
}

if ($JwtSigningKey -eq '') {
    # Reuse the key of an earlier installation so that users stay signed in after an upgrade.
    $keyFile = Join-Path $DataDirectory 'jwt-signing-key.txt'
    if (Test-Path $keyFile) {
        $JwtSigningKey = (Get-Content -Path $keyFile -Raw).Trim()
    }
    else {
        $JwtSigningKey = New-RandomKey
        if ($PSCmdlet.ShouldProcess($keyFile, 'Save the generated signing key (administrators only)')) {
            New-Item -ItemType Directory -Force -Path $DataDirectory | Out-Null
            Set-Content -Path $keyFile -Value $JwtSigningKey -NoNewline
            & icacls.exe $keyFile /inheritance:r /grant:r 'Administrators:F' 'SYSTEM:F' | Out-Null
        }
    }
}
if ($JwtSigningKey.Length -lt 32) {
    throw 'The JWT signing key must be 32 characters or longer.'
}

$adminPasswordText = ConvertTo-PlainText $AdminPassword
$keysDirectory = Join-Path $DataDirectory 'dataprotection'
$logsDirectory = Join-Path $DataDirectory 'logs'
if ($PSCmdlet.ShouldProcess($DataDirectory, 'Create data folders')) {
    New-Item -ItemType Directory -Force -Path $keysDirectory, $logsDirectory | Out-Null
}

$apiAddress = "http://localhost:$ApiPort"
$commonSettings = @{
    ASPNETCORE_ENVIRONMENT        = 'Production'
    'Database__Provider'          = $DatabaseProvider
    'ConnectionStrings__Mes'      = $ConnectionString
    'ConnectionStrings__MesArchive' = $ArchiveConnectionString
}

$apiSettings = $commonSettings.Clone()
$apiSettings['ASPNETCORE_URLS'] = "http://+:$ApiPort"
$apiSettings['Jwt__SigningKey'] = $JwtSigningKey
$apiSettings['Seed__AdminPassword'] = $adminPasswordText
$apiSettings['Seed__DemoData'] = if ($DemoData) { 'true' } else { 'false' }

$webSettings = $commonSettings.Clone()
$webSettings['ASPNETCORE_URLS'] = "http://+:$WebPort"
# The API applies the migrations; the portal must not race it.
$webSettings['Database__SkipInitialization'] = 'true'
$webSettings['DataProtection__KeysDirectory'] = $keysDirectory

$globalProcessManagerSettings = @{
    ASPNETCORE_ENVIRONMENT        = 'Production'
    ASPNETCORE_URLS               = "http://+:$GlobalProcessManagerPort"
    'MesApi__BaseUrl'             = $apiAddress
    'DataProtection__KeysDirectory' = (Join-Path $DataDirectory 'dataprotection-gpm')
}

# Answers only on this computer (loopback); no firewall rule is made for it.
$configurationManagerSettings = @{
    ASPNETCORE_ENVIRONMENT = 'Production'
    ASPNETCORE_URLS        = "http://localhost:$ConfigurationManagerPort"
}

$builderSettings = @{
    ASPNETCORE_ENVIRONMENT        = 'Production'
    ASPNETCORE_URLS               = "http://+:$ProcessBuilderPort"
    'MesApi__BaseUrl'             = $apiAddress
    'DataProtection__KeysDirectory' = (Join-Path $DataDirectory 'dataprotection-processbuilder')
}

Write-Host "Installing SUDARASHAN-MES to $InstallDirectory"

Write-Host '[1/3] API'
$script:SourceDirectory = Join-Path $packageDirectory 'api'
Install-MesService -ServiceName $serviceNames.Api -DisplayName 'SUDARASHAN-MES API' `
    -Description 'REST API, machine integration and background jobs of SUDARASHAN-MES.' `
    -ApplicationDirectory (Join-Path $InstallDirectory 'api') -ExecutableName 'MES.API.exe' -Settings $apiSettings
if ($PSCmdlet.ShouldProcess($serviceNames.Api, 'Start service')) {
    Start-Service -Name $serviceNames.Api
    # The first start applies the migrations, which can take a while.
    Wait-ForHealth 'API' "$apiAddress/health" 300
}

Write-Host '[2/3] Portal'
$script:SourceDirectory = Join-Path $packageDirectory 'web'
Install-MesService -ServiceName $serviceNames.Web -DisplayName 'SUDARASHAN-MES Portal' `
    -Description 'Web portal of SUDARASHAN-MES.' `
    -ApplicationDirectory (Join-Path $InstallDirectory 'web') -ExecutableName 'MES.Web.exe' -Settings $webSettings
if ($PSCmdlet.ShouldProcess($serviceNames.Web, 'Start service')) {
    Start-Service -Name $serviceNames.Web
    Wait-ForHealth 'Portal' "http://localhost:$WebPort/health" 120
}

if (-not $SkipProcessBuilder -and (Test-Path (Join-Path $packageDirectory 'processbuilder'))) {
    Write-Host '[3/3] Process Builder'
    $script:SourceDirectory = Join-Path $packageDirectory 'processbuilder'
    Install-MesService -ServiceName $serviceNames.ProcessBuilder -DisplayName 'SUDARASHAN-MES Process Builder' `
        -Description 'Visual process designer of SUDARASHAN-MES.' `
        -ApplicationDirectory (Join-Path $InstallDirectory 'processbuilder') -ExecutableName 'MES.ProcessBuilder.exe' `
        -Settings $builderSettings
    if ($PSCmdlet.ShouldProcess($serviceNames.ProcessBuilder, 'Start service')) {
        Start-Service -Name $serviceNames.ProcessBuilder
        Wait-ForHealth 'Process Builder' "http://localhost:$ProcessBuilderPort/" 120
    }
}
else {
    Write-Host '[3/3] Process Builder skipped'
}

if (-not $SkipGlobalProcessManager -and (Test-Path (Join-Path $packageDirectory 'globalprocessmanager'))) {
    Write-Host '[4/4] Global Process Manager'
    $script:SourceDirectory = Join-Path $packageDirectory 'globalprocessmanager'
    Install-MesService -ServiceName $serviceNames.GlobalProcessManager -DisplayName 'SUDARASHAN-MES Global Process Manager' `
        -Description 'Keeps processes and rules in step across the related sites of SUDARASHAN-MES.' `
        -ApplicationDirectory (Join-Path $InstallDirectory 'globalprocessmanager') -ExecutableName 'MES.GlobalProcessManager.exe' `
        -Settings $globalProcessManagerSettings
    if ($PSCmdlet.ShouldProcess($serviceNames.GlobalProcessManager, 'Start service')) {
        Start-Service -Name $serviceNames.GlobalProcessManager
        Wait-ForHealth 'Global Process Manager' "http://localhost:$GlobalProcessManagerPort/" 120
    }
}
else {
    Write-Host '[4/4] Global Process Manager skipped'
}

if (-not $SkipConfigurationManager -and (Test-Path (Join-Path $packageDirectory 'configurationmanager'))) {
    Write-Host '[5/5] Configuration Manager'
    $script:SourceDirectory = Join-Path $packageDirectory 'configurationmanager'
    Install-MesService -ServiceName $serviceNames.ConfigurationManager -DisplayName 'SUDARASHAN-MES Configuration Manager' `
        -Description 'Views, edits and saves the settings of all SUDARASHAN-MES services (this computer only).' `
        -ApplicationDirectory (Join-Path $InstallDirectory 'configurationmanager') -ExecutableName 'MES.ConfigurationManager.exe' `
        -Settings $configurationManagerSettings
    if ($PSCmdlet.ShouldProcess($serviceNames.ConfigurationManager, 'Start service')) {
        Start-Service -Name $serviceNames.ConfigurationManager
        Wait-ForHealth 'Configuration Manager' "http://localhost:$ConfigurationManagerPort/" 120
    }
}
else {
    Write-Host '[5/5] Configuration Manager skipped'
}

if (-not $SkipFirewall) {
    foreach ($rule in @(@{ Name = 'SUDARASHAN-MES API'; Port = $ApiPort }, @{ Name = 'SUDARASHAN-MES Portal'; Port = $WebPort }, @{ Name = 'SUDARASHAN-MES Process Builder'; Port = $ProcessBuilderPort }, @{ Name = 'SUDARASHAN-MES Global Process Manager'; Port = $GlobalProcessManagerPort })) {
        if ($PSCmdlet.ShouldProcess($rule.Name, "Allow inbound TCP $($rule.Port)")) {
            Get-NetFirewallRule -DisplayName $rule.Name -ErrorAction SilentlyContinue | Remove-NetFirewallRule
            New-NetFirewallRule -DisplayName $rule.Name -Direction Inbound -Protocol TCP -LocalPort $rule.Port -Action Allow | Out-Null
        }
    }
}

Write-Host ''
Write-Host 'Installed.'
Write-Host "  Portal:          http://localhost:$WebPort"
Write-Host "  API and Swagger: $apiAddress  (Swagger is off in production)"
Write-Host "  Process Builder: http://localhost:$ProcessBuilderPort"
Write-Host "  Global Process Manager: http://localhost:$GlobalProcessManagerPort"
Write-Host "  Configuration Manager: http://localhost:$ConfigurationManagerPort  (only on this computer; settings in $env:ProgramData\Sudarshan\MES\config)"
Write-Host '  Sign in as admin with the password you gave; you are asked to change it.'
Write-Host '  Put a TLS-terminating reverse proxy (IIS ARR, nginx, Caddy) in front before users outside this machine connect.'
Write-Host '  Check the installation: .\validate-installation.ps1'
