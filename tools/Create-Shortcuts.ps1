<#
.SYNOPSIS  Creates desktop shortcuts: start, stop, restart, status, and one per web app.
.EXAMPLE   .\Create-Shortcuts.ps1
.EXAMPLE   .\Create-Shortcuts.ps1 -Remove
#>
param([switch]$Remove)

$ErrorActionPreference = "Stop"
Import-Module (Join-Path $PSScriptRoot "MesTools.psm1") -Force

$desktopFolder = [Environment]::GetFolderPath("Desktop")
$shortcutFolder = Join-Path $desktopFolder "SUDARASHAN-MES"
if ($Remove) {
    if (Test-Path $shortcutFolder) { Remove-Item $shortcutFolder -Recurse -Force }
    Write-Host "Shortcuts removed."
    return
}

New-Item -ItemType Directory -Force -Path $shortcutFolder | Out-Null
$shell = New-Object -ComObject WScript.Shell

function New-MesShortcut {
    param([string]$Name, [string]$TargetPath, [string]$Arguments, [string]$Description)
    $shortcut = $shell.CreateShortcut((Join-Path $shortcutFolder "$Name.lnk"))
    $shortcut.TargetPath = $TargetPath
    $shortcut.Arguments = $Arguments
    $shortcut.WorkingDirectory = $PSScriptRoot
    $shortcut.Description = $Description
    $shortcut.Save()
}

$scriptShortcuts = @(
    @{ Name = "1 Start all";   Script = "Start-All.ps1 -OpenBrowser" },
    @{ Name = "2 Stop all";    Script = "Stop-All.ps1" },
    @{ Name = "3 Restart all"; Script = "Restart-All.ps1 -OpenBrowser" },
    @{ Name = "4 Status";      Script = "Status.ps1" },
    @{ Name = "5 Health check"; Script = "Health-Check.ps1" }
)
foreach ($entry in $scriptShortcuts) {
    # -NoExit keeps the window open so the result can be read.
    $arguments = "-NoProfile -ExecutionPolicy Bypass -NoExit -File `"{0}`"" -f (Join-Path $PSScriptRoot $entry.Script.Split(" ")[0])
    $extra = $entry.Script.Substring($entry.Script.Split(" ")[0].Length)
    New-MesShortcut -Name $entry.Name -TargetPath "powershell.exe" -Arguments ($arguments + $extra) -Description $entry.Script
}

foreach ($service in (Get-MesServiceList)) {
    if ([int]$service.port -le 0 -or -not $service.openPath) { continue }
    $address = "http://localhost:{0}{1}" -f $service.port, $service.openPath
    New-MesShortcut -Name ("Open " + $service.title) -TargetPath $address -Arguments "" -Description $address
}

Write-Host "Shortcuts created in $shortcutFolder"
