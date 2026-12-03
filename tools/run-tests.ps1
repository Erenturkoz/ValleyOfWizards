<#
.SYNOPSIS
    Runs the Unity EditMode tests in batch mode and prints a one-line summary.
.EXAMPLE
    powershell -File tools/run-tests.ps1
#>
param(
    [ValidateSet('EditMode', 'PlayMode')]
    [string]$Platform = 'EditMode'
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot

$versionLine = Select-String -Path (Join-Path $repo 'ProjectSettings/ProjectVersion.txt') -Pattern '^m_EditorVersion:\s*(\S+)'
$version = $versionLine.Matches[0].Groups[1].Value
$unity = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
if (-not (Test-Path $unity)) {
    Write-Error "Unity $version not found at $unity. Install it from Unity Hub."
    exit 3
}

$openEditors = Get-CimInstance Win32_Process -Filter "Name = 'Unity.exe'" |
    Where-Object { $_.CommandLine -and $_.CommandLine -notmatch '-batchmode' }
if ($openEditors) {
    Write-Host 'Unity Editor is open. Close Unity first (Önce Unity''yi kapat), then run the tests again.'
    exit 3
}

$logs = Join-Path $repo 'Logs'
New-Item -ItemType Directory -Force $logs | Out-Null
$results = Join-Path $logs 'test-results.xml'
$log = Join-Path $logs 'test-run.log'
Remove-Item $results -ErrorAction SilentlyContinue

$unityArgs = @(
    '-batchmode', '-nographics',
    '-projectPath', "`"$repo`"",
    '-runTests', '-testPlatform', $Platform,
    '-testResults', "`"$results`"",
    '-logFile', "`"$log`""
)
$proc = Start-Process -FilePath $unity -ArgumentList $unityArgs -Wait -PassThru -NoNewWindow

if (-not (Test-Path $results)) {
    Write-Host "No test results produced (Unity exit code $($proc.ExitCode)). Compile errors?"
    Select-String -Path $log -Pattern 'error CS\d+|Scripts have compiler errors' | Select-Object -First 15 | ForEach-Object { $_.Line }
    Write-Host "Full log: $log"
    exit 3
}

[xml]$xml = Get-Content $results
$run = $xml.'test-run'
Write-Host "total=$($run.total) passed=$($run.passed) failed=$($run.failed) skipped=$($run.skipped)"

if ([int]$run.failed -gt 0) {
    $xml.SelectNodes("//test-case[@result='Failed']") | ForEach-Object {
        Write-Host "FAILED: $($_.fullname)"
        Write-Host "  $($_.failure.message.InnerText.Trim())"
    }
    exit 1
}
exit 0
