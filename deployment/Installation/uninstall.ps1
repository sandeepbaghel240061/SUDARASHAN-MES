<#
.SYNOPSIS
    Removes the SUDARASHAN-MES services, firewall rules and program files. The databases are never touched.
.EXAMPLE
    .\uninstall.ps1                 # keeps the data folder (signing key, cookie keys, logs)
    .\uninstall.ps1 -RemoveData     # removes it too
#>
[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [string] $InstallDirectory = (Join-Path $env:ProgramFiles 'Sudarashan MES'),
    [string] $DataDirectory = (Join-Path $env:ProgramData 'Sudarashan MES'),
    [switch] $RemoveData
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
if (-not (New-Object Security.Principal.WindowsPrincipal($identity)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Run this script in an elevated PowerShell (Run as administrator).'
}

foreach ($serviceName in 'SudarshanMES-ConfigurationManager', 'SudarshanMES-GlobalProcessManager', 'SudarshanMES-ProcessBuilder', 'SudarshanMES-Web', 'SudarshanMES-Api') {
    $service = Get-Service -Name $serviceName -ErrorAction SilentlyContinue
    if (-not $service) { continue }
    if ($PSCmdlet.ShouldProcess($serviceName, 'Stop and delete service')) {
        if ($service.Status -ne 'Stopped') {
            Stop-Service -Name $serviceName -Force
            $service.WaitForStatus('Stopped', [TimeSpan]::FromSeconds(60))
        }
        & sc.exe delete $serviceName | Out-Null
        Write-Host "Removed service $serviceName"
    }
}

foreach ($ruleName in 'SUDARASHAN-MES API', 'SUDARASHAN-MES Portal', 'SUDARASHAN-MES Process Builder', 'SUDARASHAN-MES Global Process Manager') {
    $rule = Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue
    if ($rule -and $PSCmdlet.ShouldProcess($ruleName, 'Remove firewall rule')) {
        $rule | Remove-NetFirewallRule
    }
}

if ((Test-Path $InstallDirectory) -and $PSCmdlet.ShouldProcess($InstallDirectory, 'Delete program files')) {
    Remove-Item -Path $InstallDirectory -Recurse -Force
}

if ($RemoveData -and (Test-Path $DataDirectory) -and $PSCmdlet.ShouldProcess($DataDirectory, 'Delete data folder')) {
    Remove-Item -Path $DataDirectory -Recurse -Force
}

Write-Host 'Done. The databases were not changed.'
