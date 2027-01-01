# Checks an app before a merge: the computer, the contract, and the app against its own test server.
# Usage: ./check-app.ps1 -Workspace shop [-RealContract https://api.example.com/openapi.json]
# Needs Flutter. The programs are taken from the PATH, or from the usual folder on Windows.
param([Parameter(Mandatory)][string]$Workspace, [string]$RealContract)
$env:FDT_LANG = 'en'; $failed = @()
$place = "$env:LOCALAPPDATA/Programs/FlutterDevToolkit"; if (Test-Path $place) { $env:PATH = "$place$([IO.Path]::PathSeparator)$env:PATH" }
$program = if (Get-Command flutter-workspace -ErrorAction SilentlyContinue) { 'flutter-workspace' } else { 'workspace' }

function Step([string]$name, [scriptblock]$run) {
    "== $name"; & $run | ForEach-Object { "   $_" }
    if ($LASTEXITCODE) { "   exit code $LASTEXITCODE"; $script:failed += $name }
}

$file = Get-Content "$Workspace/workspace.json" -Raw -Encoding UTF8 | ConvertFrom-Json
Step 'Tools of this computer' { & $program doctor --offline --in $Workspace }
Step 'App and test server' { & $program test --in $Workspace }
if ($RealContract) { Step 'Real contract' { apicontract compare "$Workspace/$($file.Contract)" $RealContract } }
if ($failed) { "Failed: $($failed -join ', ')"; exit 1 }
'Everything fits.'
