# Runs a test page from this folder in headless Edge against the real scripts and prints its checks. Default: editor-test.html.
param([string]$page = "editor-test.html")
$root = Resolve-Path "$PSScriptRoot\..\.."
$server = Start-Process python -ArgumentList "-m", "http.server", "8765", "--bind", "127.0.0.1" -WorkingDirectory $root -PassThru -WindowStyle Hidden
try {
    Start-Sleep 2
    $edge = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
    $profile = Join-Path $env:TEMP "myblog-edge-test"
    Remove-Item $profile -Recurse -Force -ErrorAction SilentlyContinue # a kept profile serves old scripts from its cache
    $dom = & $edge --headless=new --disable-gpu "--user-data-dir=$profile" --no-first-run --virtual-time-budget=5000 --dump-dom "http://127.0.0.1:8765/tests/web/$page" 2>$null | Out-String
    if ($dom -match '(?s)<pre id="out">(.*?)</pre>') { [System.Net.WebUtility]::HtmlDecode($Matches[1]) } else { "NO OUTPUT"; exit 1 }
    if ($dom -match '":false' -or $dom -match '<pre id="out">pending') { exit 1 } # pending: a script failed before the checks
} finally { Stop-Process -Id $server.Id -Force }
