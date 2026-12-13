#!/usr/bin/env pwsh
# Smoke-tests a compiled mdsharp executable (PROJECT.md "Compiled executable smoke tests").
# The PowerShell equivalent of build/smoke.sh, for Windows runners; it also runs on macOS and Linux.
# Usage: pwsh build/smoke.ps1 path/to/mdsharp.exe
param([Parameter(Mandatory)][string]$Binary)
$ErrorActionPreference = 'Stop'

$bin = (Resolve-Path $Binary).Path
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
# The work directory is left in the system temp directory for inspection.
$work = Join-Path ([IO.Path]::GetTempPath()) ("mdsharp-smoke-" + [Guid]::NewGuid().ToString('N'))
$doc = Join-Path $work 'doc'
$homeDir = Join-Path $work 'home'
New-Item -ItemType Directory -Path $doc, $homeDir | Out-Null

function Fail([string]$message) { Write-Error "smoke: FAIL: $message"; exit 1 }
function Pass([string]$message) { Write-Host "smoke: ok: $message" }

# An isolated home and cache, and a browser stub that records the URL it receives.
$env:HOME = $homeDir
$env:USERPROFILE = $homeDir
$env:LOCALAPPDATA = Join-Path $homeDir 'AppData\Local'
$env:XDG_CACHE_HOME = Join-Path $homeDir '.cache'
$env:STUB_LOG = Join-Path $work 'stub.log'
if ($IsWindows) {
    $stub = Join-Path $work 'browser-stub.cmd'
    Set-Content -Path $stub -Encoding ascii -Value "@echo off`r`necho %~1>> `"%STUB_LOG%`"`r`nping -n 2 127.0.0.1 > nul`r`n"
} else {
    $stub = Join-Path $work 'browser-stub'
    Set-Content -Path $stub -Value "#!/bin/sh`nprintf '%s\n' `"`$1`" >> `"`$STUB_LOG`"`nsleep 0.3`n"
    chmod +x $stub
}
$env:BROWSER = $stub

Copy-Item (Join-Path $repo 'tests/fixtures/smoke.md') (Join-Path $doc 'smoke.md')
Copy-Item (Join-Path $repo 'tests/fixtures/images') (Join-Path $doc 'images') -Recurse

# 1. The executable starts.
$version = & $bin --version
if ($LASTEXITCODE -ne 0 -or $version -notmatch '^mdsharp \d+\.\d+\.\d+') { Fail "--version: $version" }
Pass "starts: $version"

# 2. It renders the fixture. Watch for listeners while the browser stub runs.
Push-Location $doc
try {
    $stdoutFile = Join-Path $work 'stdout'
    $stderrFile = Join-Path $work 'stderr'
    $process = Start-Process -FilePath $bin -ArgumentList 'smoke.md' -NoNewWindow -PassThru `
        -RedirectStandardOutput $stdoutFile -RedirectStandardError $stderrFile
    for ($i = 0; $i -lt 100 -and -not (Test-Path $env:STUB_LOG); $i++) { Start-Sleep -Milliseconds 50 }
    if ($IsWindows -and (Get-Command Get-NetTCPConnection -ErrorAction SilentlyContinue)) {
        $sockets = Get-NetTCPConnection -OwningProcess $process.Id -ErrorAction SilentlyContinue
        if ($sockets) { Fail "mdsharp has TCP connections open" }
        Pass "no TCP sockets while opening"
    }
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { Fail "exit code $($process.ExitCode): $(Get-Content $stderrFile -Raw)" }
    if ((Get-Item $stderrFile).Length -gt 0) { Fail "unexpected stderr: $(Get-Content $stderrFile -Raw)" }
    $out = (Get-Content $stdoutFile -Raw).Trim()
    if (-not (Test-Path $out -PathType Leaf)) { Fail "printed path is not a file: $out" }
    Pass "generated $out"

    # 3 and 4. The highlighter and Mermaid engine ran, and GFM rendered.
    $html = Get-Content $out -Raw -Encoding utf8
    $expected = [ordered]@{
        'GFM table' = '<table>'; 'task list' = 'type="checkbox"'; 'strikethrough' = '<del>strikethrough</del>'
        'alert' = 'markdown-alert-note'; 'embedded image' = 'data:image/svg+xml;base64,'
        'highlighted code' = '<span class="hl'; 'Mermaid diagram' = '<div class="mdsharp-diagram">'
        'inline SVG' = '<svg'; 'CSP' = 'Content-Security-Policy'
    }
    foreach ($item in $expected.GetEnumerator()) {
        if (-not $html.Contains($item.Value)) { Fail "missing $($item.Key)" }
    }
    if ($html -match '(?i)<script') { Fail 'page contains a script' }
    Pass 'GFM, highlighted code, and Mermaid SVG present'

    # 5. The browser opener was intercepted with the file URL.
    $opened = @(Get-Content $env:STUB_LOG | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if ($opened.Count -ne 1 -or $opened[0] -notmatch '^file://.*/smoke\.html$') { Fail "stub got: $opened" }
    Pass "browser stub received $($opened[0])"

    # 6. Nothing is left running.
    Start-Sleep -Milliseconds 1500
    if (Get-Process -Id $process.Id -ErrorAction SilentlyContinue) { Fail 'mdsharp is still running' }
    $leftovers = if ($IsWindows) {
        Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -and $_.CommandLine.Contains($work) }
    } else {
        Get-Process | Where-Object { $_.CommandLine -and $_.CommandLine.Contains($work) }
    }
    if ($leftovers) { Fail "processes left running: $($leftovers.CommandLine)" }
    Pass 'no processes left running'

    # Error paths: input error (2) opens nothing; --no-open opens nothing.
    Remove-Item $env:STUB_LOG
    & $bin missing.md 2> $null
    if ($LASTEXITCODE -ne 2) { Fail "missing file gave exit $LASTEXITCODE, expected 2" }
    & $bin --no-open smoke.md | Out-Null
    if ($LASTEXITCODE -ne 0) { Fail "--no-open gave exit $LASTEXITCODE" }
    if (Test-Path $env:STUB_LOG) { Fail 'browser opened after an input error or with --no-open' }
    Pass 'exit 2 for input errors; --no-open does not open'
} finally {
    Pop-Location
}

Write-Host 'smoke: PASS'
