# Makes one installer with all the programs and windows for this system: .exe on Windows, .deb on Linux and .pkg on macOS. It has its own .NET.
# Each one is made on its own system, because only that system can test it. -Test starts everything that is in it. -Install also installs it on
# this computer, tries it and removes it again. That is for the computers of GitHub.
param([string]$Dotnet = 'dotnet', [switch]$Test, [switch]$Install, [string]$Out = "$PSScriptRoot/dist")
$ErrorActionPreference = 'Stop'
$windows = $env:OS -eq 'Windows_NT'; $exe = if ($windows) { '.exe' } else { '' }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'; $env:DOTNET_NOLOGO = '1'; $env:AVALONIA_TELEMETRY_OPTOUT = '1'
$arm = "$([Runtime.InteropServices.RuntimeInformation]::OSArchitecture)" -eq 'Arm64'
$rid = $(if ($windows) { 'win' } elseif ($IsMacOS) { 'osx' } else { 'linux' }) + $(if ($arm) { '-arm64' } else { '-x64' })
$name = "FlutterDevToolkit-$rid"; $version = [regex]::Match([IO.File]::ReadAllText("$PSScriptRoot/installer/setup.txt"), "(?m)^Version=([\d.]+)").Groups[1].Value
$programs = 'authgen', 'authserver', 'androidsdk', 'projectdoctor', 'apicontract', 'flutterenv', 'workspace'
$windowApps = [ordered]@{ AuthGeneratorApp = 'generator'; AuthServersApp = 'servers'; AndroidSdkApp = 'sdk'; ProjectDoctorApp = 'doctor'; WorkspaceApp = 'workspace' }
$work = Join-Path ([IO.Path]::GetTempPath()) ('fdp' + [Guid]::NewGuid().ToString('N').Substring(0, 6)); $folder = "$work/$name"
New-Item -ItemType Directory $folder, $Out -Force | Out-Null
$installer = "$((Resolve-Path $Out).Path)/FlutterDevToolkit-" + $(if ($windows) { 'Setup.exe' } elseif ($IsMacOS) { "macos-$($rid.Split('-')[1]).pkg" } else { "linux-$($rid.Split('-')[1]).deb" })

# Takes the files out of the installer, without installing them.
function Expand-Installer([string]$to) {
    if ($windows) { $p = Start-Process $installer -ArgumentList '/silent', '/filesonly', "/dir=`"$to`"" -PassThru -Wait; if ($p.ExitCode) { throw "The installer gave $($p.ExitCode)" } }
    elseif ($IsMacOS) { pkgutil --expand-full $installer "$work/pkg"; Copy-Item -Recurse "$work/pkg/Payload/Applications/Flutter Dev Toolkit.app/Contents/MacOS" $to }
    else { dpkg-deb -x $installer "$work/deb"; Copy-Item -Recurse "$work/deb/opt/flutter-dev-toolkit" $to }
}

function Test-Programs([string]$place) {
    $bad = 0
    # Without the .NET of this computer, and with separate settings.
    $env:DOTNET_ROOT = ''; $env:FDT_LANG = 'en'; foreach ($v in 'APPDATA', 'LOCALAPPDATA', 'XDG_CONFIG_HOME', 'XDG_DATA_HOME') { [Environment]::SetEnvironmentVariable($v, "$work/account") }
    New-Item -ItemType Directory "$work/account" | Out-Null
    $config = Get-Content "$PSScriptRoot/examples/project.json" -Raw -Encoding UTF8 | ConvertFrom-Json; $config.OutputDir = "$work/made"; New-Item -ItemType Directory "$work/made" | Out-Null
    [IO.File]::WriteAllText("$work/project.json", ($config | ConvertTo-Json -Depth 9))
    $ErrorActionPreference = 'Continue'
    foreach ($t in @(@('authgen', 0, 'preview', "$work/project.json"), @('authserver', 2), @('androidsdk', 0, 'help'), @('projectdoctor', 0, '--help'), @('apicontract', 0, 'help'), @('flutterenv', 0, 'help'), @('workspace', 0, 'help'))) {
        $o = @{ FilePath = "$place/$($t[0])$exe"; PassThru = $true; NoNewWindow = $true; RedirectStandardOutput = "$work/out.txt"; RedirectStandardError = "$work/err.txt" }
        if ($t.Count -gt 2) { $o.ArgumentList = @($t | Select-Object -Skip 2) }
        $p = Start-Process @o; [void]$p.Handle
        if (-not $p.WaitForExit(30000)) { $p.Kill(); $bad++; "FAIL  $($t[0]) does not end" } elseif ($p.ExitCode -ne $t[1]) { $bad++; "FAIL  $($t[0]), exit code $($p.ExitCode)" } else { "ok    $($t[0])" }
    }
    if ((Get-ChildItem "$work/made" -Recurse -File).Count -lt 30) { $bad++; 'FAIL  authgen wrote no project' }
    # A window that cannot start ends at once.
    $started = [ordered]@{}; foreach ($a in $windowApps.Keys) { $started[$a] = Start-Process "$place/$a$exe" -PassThru -RedirectStandardError "$work/$a.err"; [void]$started[$a].Handle }
    Start-Sleep 8
    foreach ($a in $started.Keys) {
        $p = $started[$a]; $p.Refresh()
        if ($p.HasExited) { $bad++; "FAIL  $a ended with exit code $($p.ExitCode)"; Get-Content "$work/$a.err" | Select-Object -First 5 } else { "ok    $a"; $p.Kill(); $p.WaitForExit() }
    }
    if ($bad) { throw "$bad failed" }
}

# The real installation, and that nothing is left of it afterwards.
function Test-Installation {
    $there = if ($windows) { "$env:LOCALAPPDATA\Programs\FlutterDevToolkit" } elseif ($IsMacOS) { '/Applications/Flutter Dev Toolkit.app/Contents/MacOS' } else { '/opt/flutter-dev-toolkit' }
    if (Test-Path $there) { throw "It is installed already: $there" }
    if ($windows) {
        # The two tools of version 1.0 and 1.1 are replaced.
        foreach ($o in "$PSScriptRoot\flutter_auth_gen\dist\FlutterAuthGen-Setup.exe", "$PSScriptRoot\android_sdk_manager\dist\AndroidSdkManager-Setup.exe") { Start-Process $o -ArgumentList '/silent' -Wait }
        $menu = [Environment]::GetFolderPath('Programs'); if (-not (Test-Path "$env:LOCALAPPDATA\Programs\FlutterAuthGen\FlutterAuthGen.exe")) { throw 'The old tool was not installed' }
        # A shortcut of an old copy whose program is gone.
        $old = "$menu\Android SDK Manager for Flutter"; New-Item -ItemType Directory $old | Out-Null; $shell = New-Object -ComObject WScript.Shell
        $link = $shell.CreateShortcut("$old\Android SDK Manager.lnk"); $link.TargetPath = "$env:LOCALAPPDATA\Programs\gone\AndroidSDKManager.exe"; $link.Save()
        foreach ($i in 1..2) { $p = Start-Process $installer -ArgumentList '/silent' -PassThru -Wait; if ($p.ExitCode) { throw "The installer gave $($p.ExitCode)" } }
        if (@('Flutter Dev Toolkit', 'Project Doctor', 'Auth Test Servers', 'Flutter Auth Generator', 'Flutter Environment Manager' | Where-Object { -not (Test-Path "$menu\$_.lnk") })) { throw 'A shortcut is missing' }
        if (Test-Path $old) { throw 'The dead shortcut of an old copy is still there' }
        if ((Test-Path "$env:LOCALAPPDATA\Programs\FlutterAuthGen\FlutterAuthGen.exe") -or (Test-Path "$menu\Android SDK Manager for Flutter.lnk")) { throw 'The old tools are still there' }
    } elseif ($IsMacOS) { sudo installer -pkg $installer -target / } else { sudo apt-get install -y $installer }
    if (-not $windows -and $LASTEXITCODE) { throw 'The installation failed' }; 'ok    installed'
    if (-not $windows) { flutter-workspace help | Out-Null; if ($LASTEXITCODE) { throw 'flutter-workspace does not start' }; 'ok    in the PATH' }
    Test-Programs $there
    if ($windows) { Start-Process "$there\uninstall.exe" -ArgumentList '/silent' -Wait; for ($n = 0; $n -lt 100 -and (Test-Path $there); $n++) { Start-Sleep -Milliseconds 100 }; if (Test-Path "$menu\Project Doctor.lnk") { throw 'A shortcut is left' } }
    elseif ($IsMacOS) { sudo rm -rf '/Applications/Flutter Dev Toolkit.app'; foreach ($p in 'authgen', 'authserver', 'androidsdk', 'projectdoctor', 'apicontract', 'flutterenv', 'flutter-workspace') { sudo rm "/usr/local/bin/$p" } } else { sudo apt-get remove -y flutter-dev-toolkit | Out-Null }
    if (Test-Path $there) { throw 'Files are left' }; 'ok    removed'
}

try {
    foreach ($p in $programs) { & $Dotnet publish "$PSScriptRoot/cli/$p/$p.csproj" -c Release -r $rid --self-contained -o $folder -v q; if ($LASTEXITCODE) { throw "$p was not built" } }
    foreach ($a in $windowApps.Keys) { & $Dotnet publish "$PSScriptRoot/ui/$($windowApps[$a])/$a.csproj" -c Release -r $rid --self-contained -o $folder -v q; if ($LASTEXITCODE) { throw "$a was not built" } }
    $missing = @($programs + @($windowApps.Keys) | Where-Object { -not (Get-ChildItem $folder -File | Where-Object Name -ceq "$_$exe") }); if ($missing) { throw "Not in the package, or replaced by a file of the same name: $missing" }
    Get-ChildItem $folder -Filter *.pdb | Remove-Item
    Copy-Item "$PSScriptRoot/LICENSE" $folder
    if (Test-Path $installer) { Remove-Item $installer }
    if ($windows) {
        . "$PSScriptRoot/shared/Build.ps1"
        Add-Type -AssemblyName System.IO.Compression.FileSystem; [IO.Compression.ZipFile]::CreateFromDirectory($folder, "$work/package.zip", 'Optimal', $false)
        Build-Setup $installer "$Shared/assets/workspace.ico" "$PSScriptRoot/installer/setup.txt" @() "$work/package.zip"
    } else { sh "$PSScriptRoot/installer/$(if ($IsMacOS) { 'macos' } else { 'linux' })/build.sh" $folder $installer $version; if ($LASTEXITCODE) { throw 'The installer was not made' } }
    "$installer   $([int]((Get-Item $installer).Length / 1MB)) MB"
    if ($Install) { Test-Installation }
    if ($Test) { Expand-Installer "$work/a new place"; Test-Programs "$work/a new place" }
} finally { Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue }
