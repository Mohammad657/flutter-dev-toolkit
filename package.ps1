# Makes one archive with all the programs and windows for this system: .zip on Windows, .tar.gz elsewhere. It has its own .NET, so nothing has to be installed.
# Each archive is made on its own system, because only that system can test it. -Test unpacks the archive again and starts everything in it.
param([string]$Dotnet = 'dotnet', [switch]$Test, [string]$Out = "$PSScriptRoot/dist")
$ErrorActionPreference = 'Stop'
$windows = $env:OS -eq 'Windows_NT'; $exe = if ($windows) { '.exe' } else { '' }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'; $env:DOTNET_NOLOGO = '1'; $env:AVALONIA_TELEMETRY_OPTOUT = '1'
$arm = "$([Runtime.InteropServices.RuntimeInformation]::OSArchitecture)" -eq 'Arm64'
$rid = $(if ($windows) { 'win' } elseif ($IsMacOS) { 'osx' } else { 'linux' }) + $(if ($arm) { '-arm64' } else { '-x64' })
$name = "FlutterDevToolkit-$rid"
$programs = 'authgen', 'authserver', 'androidsdk', 'projectdoctor', 'apicontract', 'flutterenv', 'workspace'
$windowApps = [ordered]@{ AuthGeneratorApp = 'generator'; AuthServersApp = 'servers'; AndroidSdkApp = 'sdk'; ProjectDoctorApp = 'doctor'; WorkspaceApp = 'workspace' }
$work = Join-Path ([IO.Path]::GetTempPath()) ('fdp' + [Guid]::NewGuid().ToString('N').Substring(0, 6)); $folder = "$work/$name"
New-Item -ItemType Directory $folder, $Out -Force | Out-Null
$archive = "$((Resolve-Path $Out).Path)/$name" + $(if ($windows) { '.zip' } else { '.tar.gz' })

function Test-Package {
    $bad = 0; $place = "$work/a new place"; New-Item -ItemType Directory $place | Out-Null
    if ($windows) { Expand-Archive $archive $place } else { tar -xzf $archive -C $place }
    # Without the .NET of this computer, and with separate settings.
    $env:DOTNET_ROOT = ''; $env:FDT_LANG = 'en'; foreach ($v in 'APPDATA', 'LOCALAPPDATA', 'XDG_CONFIG_HOME', 'XDG_DATA_HOME') { [Environment]::SetEnvironmentVariable($v, "$work/account") }
    New-Item -ItemType Directory "$work/account" | Out-Null
    $config = Get-Content "$PSScriptRoot/examples/project.json" -Raw -Encoding UTF8 | ConvertFrom-Json; $config.OutputDir = "$work/made"; New-Item -ItemType Directory "$work/made" | Out-Null
    [IO.File]::WriteAllText("$work/project.json", ($config | ConvertTo-Json -Depth 9))
    $ErrorActionPreference = 'Continue'
    foreach ($t in @(@('authgen', 0, 'preview', "$work/project.json"), @('authserver', 2), @('androidsdk', 0, 'help'), @('projectdoctor', 0, '--help'), @('apicontract', 0, 'help'), @('flutterenv', 0, 'help'), @('workspace', 0, 'help'))) {
        $o = @{ FilePath = "$place/$name/$($t[0])$exe"; PassThru = $true; NoNewWindow = $true; RedirectStandardOutput = "$work/out.txt"; RedirectStandardError = "$work/err.txt" }
        if ($t.Count -gt 2) { $o.ArgumentList = @($t | Select-Object -Skip 2) }
        $p = Start-Process @o; [void]$p.Handle
        if (-not $p.WaitForExit(30000)) { $p.Kill(); $bad++; "FAIL  $($t[0]) does not end" } elseif ($p.ExitCode -ne $t[1]) { $bad++; "FAIL  $($t[0]), exit code $($p.ExitCode)" } else { "ok    $($t[0])" }
    }
    if ((Get-ChildItem "$work/made" -Recurse -File).Count -lt 30) { $bad++; 'FAIL  authgen wrote no project' }
    # A window that cannot start ends at once.
    $started = [ordered]@{}; foreach ($a in $windowApps.Keys) { $started[$a] = Start-Process "$place/$name/$a$exe" -PassThru -RedirectStandardError "$work/$a.err"; [void]$started[$a].Handle }
    Start-Sleep 8
    foreach ($a in $started.Keys) {
        $p = $started[$a]; $p.Refresh()
        if ($p.HasExited) { $bad++; "FAIL  $a ended with exit code $($p.ExitCode)"; Get-Content "$work/$a.err" | Select-Object -First 5 } else { "ok    $a"; $p.Kill(); $p.WaitForExit() }
    }
    if ($bad) { throw "$bad failed" }
}

try {
    foreach ($p in $programs) { & $Dotnet publish "$PSScriptRoot/cli/$p/$p.csproj" -c Release -r $rid --self-contained -o $folder -v q; if ($LASTEXITCODE) { throw "$p was not built" } }
    foreach ($a in $windowApps.Keys) { & $Dotnet publish "$PSScriptRoot/ui/$($windowApps[$a])/$a.csproj" -c Release -r $rid --self-contained -o $folder -v q; if ($LASTEXITCODE) { throw "$a was not built" } }
    $missing = @($programs + @($windowApps.Keys) | Where-Object { -not (Get-ChildItem $folder -File | Where-Object Name -ceq "$_$exe") }); if ($missing) { throw "Not in the package, or replaced by a file of the same name: $missing" }
    Get-ChildItem $folder -Filter *.pdb | Remove-Item
    Copy-Item "$PSScriptRoot/LICENSE" $folder
    if (Test-Path $archive) { Remove-Item $archive }
    if ($windows) { Add-Type -AssemblyName System.IO.Compression.FileSystem; [IO.Compression.ZipFile]::CreateFromDirectory($folder, $archive, 'Optimal', $true) } else { tar -czf $archive -C $work $name; if ($LASTEXITCODE) { throw 'tar failed' } }
    "$archive   $([int]((Get-Item $archive).Length / 1MB)) MB"
    if ($Test) { Test-Package }
} finally { Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue }
