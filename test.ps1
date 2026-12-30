# Runs the tests on the files of build.ps1. -Gui also clicks through the real windows, so leave the mouse alone.
param([switch]$Gui)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\shared\Build.ps1"
$work = Join-Path ([IO.Path]::GetTempPath()) ('fdt' + [Guid]::NewGuid().ToString('N').Substring(0, 6))
New-Item -ItemType Directory $work, "$work\shots" | Out-Null
$sdk = "$PSScriptRoot\android_sdk_manager"; $auth = "$PSScriptRoot\flutter_auth_gen"
$failed = @()
function Step([string]$name, [scriptblock]$run) { "`n== $name"; $lines = @(& $run); $lines; if ($LASTEXITCODE) {
        $script:failed += $name
        # On GitHub the reason is shown on the page of the run.
        if ($env:GITHUB_ACTIONS) { $bad = @($lines | Where-Object { $_ -match "^FAIL|FAILED|xception" }); if (-not $bad) { $bad = $lines | Select-Object -Last 5 }; foreach ($l in $bad) { "::error title=$name::$l" } }
    } }
# The tests read the Arabic texts. The English ones have their own test.
$env:FDT_LANG = 'ar'
$ps = 'powershell.exe', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File'
try {
    $refs = "/r:$Fw\WPF\PresentationFramework.dll", "/r:$Fw\WPF\PresentationCore.dll", "/r:$Fw\WPF\WindowsBase.dll", '/r:System.Xaml.dll', '/r:System.Net.Http.dll', '/r:System.Xml.dll', '/r:System.Xml.Linq.dll', '/r:System.Web.Extensions.dll', '/r:System.IO.Compression.dll', '/r:System.IO.Compression.FileSystem.dll'
    $sources = @(Get-ChildItem "$sdk\src\*.cs" | ForEach-Object FullName) + "$Shared\src\Ui.cs", "$sdk\tests\CoreTests.cs"
    Invoke-Csc "$work\CoreTests.exe" $sources @{} (@('/target:exe', '/main:CoreTests') + $refs)
    Step 'Texts: every one in both languages' { & $ps[0] $ps[1..4] "$Shared\tests\lang.ps1" }
    Step 'Android SDK Manager: logic' { & "$work\CoreTests.exe" "$work\core" }
    Step 'Auth Test Servers: HTTP' { & $ps[0] $ps[1..4] "$auth\tests\servers.ps1" }
    Step 'Installer: Android SDK Manager' { & $ps[0] $ps[1..4] "$Shared\tests\setup.ps1" "$sdk\dist\AndroidSdkManager-Setup.exe" AndroidSdkManager.exe "$work\i1" }
    Step 'Installer: Flutter Auth Generator' { & $ps[0] $ps[1..4] "$Shared\tests\setup.ps1" "$auth\dist\FlutterAuthGen-Setup.exe" FlutterAuthGen.exe "$work\i2" }
    if ($Gui) {
        Step 'Window: Android SDK Manager' { & $ps[0] $ps[1..4] "$sdk\tests\gui.ps1" -Work "$work\g1" -Tests "$work\CoreTests.exe" -Shots "$work\shots" }
        Step 'Window: Auth Generator' { & $ps[0] $ps[1..4] "$auth\tests\gui.ps1" -Part gen -Work "$work\g2" -Shots "$work\shots" }
        Step 'Window: Auth Test Servers' { & $ps[0] $ps[1..4] "$auth\tests\gui.ps1" -Part servers -Work "$work\g3" -Shots "$work\shots" }
        foreach ($exe in "$sdk\dist\AndroidSdkManager.exe", "$auth\dist\FlutterAuthGen.exe", "$auth\dist\AuthServers.exe") { Step "English window: $([IO.Path]::GetFileNameWithoutExtension($exe))" { & $ps[0] $ps[1..4] "$Shared\tests\english.ps1" -Exe $exe -Work "$work\e" -Shots "$work\shots" } }
    }
} finally { Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue }
if ($failed) { "`nFAILED: $($failed -join ', ')"; exit 1 }
"`nAll test groups passed."; exit 0
