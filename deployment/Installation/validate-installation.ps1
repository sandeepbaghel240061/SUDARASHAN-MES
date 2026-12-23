<#
.SYNOPSIS
    Checks a running SUDARASHAN-MES installation (installation qualification checks). Exit code 0 = all passed.
.EXAMPLE
    .\validate-installation.ps1
    .\validate-installation.ps1 -UserName admin -Password (Read-Host -AsSecureString)
#>
[CmdletBinding()]
param(
    [string] $ApiUrl = 'http://localhost:5101',
    [string] $WebUrl = 'http://localhost:5100',
    [string] $ProcessBuilderUrl = 'http://localhost:5102',
    [string] $UserName = 'admin',
    # Without a password only the checks that need no sign-in run.
    [securestring] $Password,
    [switch] $SkipProcessBuilder
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$results = New-Object System.Collections.Generic.List[object]

function Add-Result([string] $name, [bool] $passed, [string] $detail) {
    $results.Add([pscustomobject]@{ Check = $name; Passed = $passed; Detail = $detail })
    $mark = if ($passed) { 'PASS' } else { 'FAIL' }
    Write-Host ('[{0}] {1}  {2}' -f $mark, $name, $detail)
}

function Get-StatusCode([string] $url, [hashtable] $headers = @{}) {
    try {
        $response = Invoke-WebRequest -Uri $url -Headers $headers -UseBasicParsing -TimeoutSec 15
        return [int] $response.StatusCode
    }
    catch {
        if ($_.Exception.Response) { return [int] $_.Exception.Response.StatusCode }
        return 0
    }
}

$apiHealth = Get-StatusCode "$ApiUrl/health"
Add-Result 'API is healthy' ($apiHealth -eq 200) "GET /health returned $apiHealth"

$webHealth = Get-StatusCode "$WebUrl/health"
Add-Result 'Portal is healthy' ($webHealth -eq 200) "GET /health returned $webHealth"

if (-not $SkipProcessBuilder) {
    $builderStatus = Get-StatusCode "$ProcessBuilderUrl/"
    Add-Result 'Process Builder responds' ($builderStatus -eq 200) "GET / returned $builderStatus"
}

foreach ($protectedPath in '/api/v1/users', '/api/v1/machines/gateways', '/api/v1/reporting/datasets') {
    $status = Get-StatusCode "$ApiUrl$protectedPath"
    Add-Result "Anonymous call is refused: $protectedPath" ($status -eq 401) "returned $status (expected 401)"
}

$contractStatus = Get-StatusCode "$ApiUrl/openapi/v1.json"
Add-Result 'API contract is published' ($contractStatus -eq 200) "GET /openapi/v1.json returned $contractStatus"

if ($Password) {
    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($Password)
    try { $plainPassword = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer) }

    $headers = @{}
    try {
        $body = @{ userName = $UserName; password = $plainPassword } | ConvertTo-Json
        $login = Invoke-RestMethod -Method Post -Uri "$ApiUrl/api/v1/auth/login" -Body $body -ContentType 'application/json' -TimeoutSec 30
        $headers = @{ Authorization = "Bearer $($login.accessToken)" }
        Add-Result 'Sign-in works' $true "signed in as $UserName"
    }
    catch {
        Add-Result 'Sign-in works' $false $_.Exception.Message
    }

    if ($headers.Count -gt 0) {
        foreach ($path in '/api/v1/auth/me', '/api/v1/organization/tree', '/api/v1/reporting/datasets', '/api/v1/analytics/metrics') {
            $status = Get-StatusCode "$ApiUrl$path" $headers
            Add-Result "Signed-in call works: $path" ($status -eq 200) "returned $status"
        }
    }
}
else {
    Write-Host 'No password given: sign-in checks skipped.'
}

$failed = @($results | Where-Object { -not $_.Passed })
Write-Host ''
Write-Host ("{0} checks, {1} failed" -f $results.Count, $failed.Count)
if ($failed.Count -gt 0) { exit 1 }
exit 0
