# Clicks through the real window against a pretend repository. Settings, SDK and Flutter configuration are separate copies.
param([string]$Work, [string]$Tests, [string]$Lib = "$PSScriptRoot\..\..\shared\tests\guilib.ps1", [string]$Shots)
. $Lib
$exe = (Resolve-Path "$PSScriptRoot\..\dist\AndroidSdkManager.exe").Path
if (Test-Path $Work) { Remove-Item -Recurse -Force $Work }
New-Item -ItemType Directory -Force "$Work\l\FlutterSdkManager", "$Work\r", "$Work\sdk" | Out-Null
$sdk = "$Work\sdk"
[IO.File]::WriteAllText("$Work\l\FlutterSdkManager\settings.json", (@{ SdkPath = $sdk; FlutterPath = ''; Theme = 'light'; JdkRoot = ''; Previews = $false; UseGoogleTools = $false; ExtraJdks = @() } | ConvertTo-Json -Compress))
# An older version, to see the update.
New-Item -ItemType Directory -Force "$sdk\platform-tools" | Out-Null
[IO.File]::WriteAllText("$sdk\platform-tools\source.properties", "Pkg.Desc=Old tools`nPkg.Revision=30.0.1`n")
$server = Start-Process $Tests -ArgumentList 'serve', "`"$Work\port.txt`"" -WindowStyle Hidden -PassThru
for ($n = 0; $n -lt 50 -and -not (Test-Path "$Work\port.txt"); $n++) { Start-Sleep -Milliseconds 100 }
Start-Sleep -Milliseconds 100
$p = Start-App $exe @{ LOCALAPPDATA = "$Work\l"; APPDATA = "$Work\r"; FSM_TEST_REPOSITORY = [IO.File]::ReadAllText("$Work\port.txt") }
function Wait-For([scriptblock]$test, [int]$ms = 15000) { $s = [Diagnostics.Stopwatch]::StartNew(); while ($s.ElapsedMilliseconds -lt $ms) { if (& $test) { return $true }; Start-Sleep -Milliseconds 80 }; $false }
function Get-Name([string]$id) { $e = Find-Id $id $Win 3; if ($e) { $e.Current.Name } }
function Find-Dialog([int]$tries = 30) { for ($n = 0; $n -lt $tries; $n++) { $d = $Win.FindFirst($Tree::Children, (New-Object Windows.Automation.PropertyCondition $AE::ControlTypeProperty, ([Windows.Automation.ControlType]::Window))); if ($d) { return $d }; Start-Sleep -Milliseconds 100 } }
try {
  Select-El (Find-Id 'NavPackages')
  Test-That 'long list is loaded' (Wait-For { (Get-Name 'PackagesSummary') -match '300\d' }) (Get-Name 'PackagesSummary')
  $rows = (Find-Id 'Packages').FindAll($Tree::Children, [Windows.Automation.Condition]::TrueCondition).Count
  Test-That 'only visible rows exist in memory' ($rows -lt 60) $rows
  $s = [Diagnostics.Stopwatch]::StartNew(); Set-Text (Find-Id 'Search') 'tag2999 x86'
  Test-That 'search by several words' (Wait-For { (Get-Name 'PackagesSummary') -match ': 1 ' } 3000); "      $($s.ElapsedMilliseconds) ms"
  Set-Text (Find-Id 'Search') 'zzzz'; Test-That 'empty result is explained' (Wait-For { (Find-Id 'PackagesEmptyText' $Win 2) } 3000)
  Set-Text (Find-Id 'Search') 'platform-tools'
  Test-That 'update is shown' (Wait-For { $Win.FindFirst($Tree::Descendants, (New-Object Windows.Automation.PropertyCondition $AE::NameProperty, 'يتوفر تحديث')) } 3000)
  Get-Shot "$Shots\gui-update.png"

  Select-El (Find-Id 'NavEssentials')
  Test-That 'needed packages are selected' (Wait-For { (Find-Id 'InstallEssentials').Current.IsEnabled }); "      $(Get-Name 'EssentialsSummary')"
  Get-Shot "$Shots\gui-essentials.png"
  # Invoke waits until a dialog closes, so it runs on another thread.
  Start-ThreadInvoke (Find-Id 'InstallEssentials')
  $d = Find-Dialog
  Test-That 'license window opens' ($d -and (Find-Id 'Text' $d))
  Get-Shot "$Shots\gui-license.png" $d
  Invoke-El (Find-Id 'Reject' $d); Start-Sleep -Milliseconds 500
  Test-That 'reject installs nothing' (-not (Test-Path "$sdk\licenses") -and -not (Test-Path "$sdk\platforms") -and (Get-Name 'ToastText'))
  Start-ThreadInvoke (Find-Id 'InstallEssentials'); $d = Find-Dialog
  Invoke-El (Find-Id 'Accept' $d) # pretend terms of the pretend repository
  Test-That 'downloads page opens' (Wait-For { Find-Id 'CancelJobs' $Win 2 } 4000)
  Start-Sleep -Milliseconds 900; Get-Shot "$Shots\gui-progress.png"
  Test-That 'everything is installed' (Wait-For { (Test-Path "$sdk\ndk\28.2.13676358\package.xml") -and (Test-Path "$sdk\build-tools\37.0.0\package.xml") -and (Test-Path "$sdk\cmdline-tools\latest\package.xml") } 25000)
  Test-That 'update replaced the old version' ([IO.File]::ReadAllText("$sdk\platform-tools\package.xml") -match '<major>37')
  Start-Sleep -Milliseconds 600; Get-Shot "$Shots\gui-done.png"
  Select-El (Find-Id 'NavEssentials'); Start-Sleep -Milliseconds 300
  Test-That 'nothing is offered twice' (-not (Find-Id 'InstallEssentials').Current.IsEnabled) (Get-Name 'EssentialsSummary')

  Select-El (Find-Id 'NavPackages'); Set-Text (Find-Id 'Search') 'cmake'; Start-Sleep -Milliseconds 500
  Switch-El (Find-Name 'cmake;4.1.2'); Invoke-El (Find-Id 'InstallPackages')
  Test-That 'wrong checksum shows an error and a retry' (Wait-For { Find-Name 'إعادة المحاولة' $Win 1 } 8000)
  Test-That 'nothing broken was installed' (-not (Test-Path "$sdk\cmake"))
  Start-Sleep -Milliseconds 300; Get-Shot "$Shots\gui-error.png"

  Select-El (Find-Id 'NavPackages'); Set-Text (Find-Id 'Search') 'build-tools'; Start-Sleep -Milliseconds 500
  Switch-El (Find-Name 'build-tools;37.0.0'); Start-ThreadInvoke (Find-Id 'RemovePackages'); $d = Find-Dialog
  Test-That 'removal asks first' ($d -and (Test-Path "$sdk\build-tools")); Get-Shot "$Shots\gui-confirm.png" $d
  Invoke-El (Find-Id 'No' $d); Start-Sleep -Milliseconds 300
  Test-That 'cancel keeps the package' (Test-Path "$sdk\build-tools")
  Start-ThreadInvoke (Find-Id 'RemovePackages'); Invoke-El (Find-Id 'Yes' (Find-Dialog))
  Test-That 'package is removed' (Wait-For { -not (Test-Path "$sdk\build-tools") } 6000)
  Test-That 'the app is still responsive' $p.Responding
} finally {
  if (-not $p.HasExited) { $p.CloseMainWindow() | Out-Null; if (-not $p.WaitForExit(3000)) { $p.Kill() } }
  if (-not $server.HasExited) { $server.Kill() }
}
"$bad failed"
exit $bad
