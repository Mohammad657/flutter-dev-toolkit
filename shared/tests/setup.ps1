# Installs, updates and removes one installer in a work folder. /filesonly: no shortcuts and no registry entries.
param([string]$Exe, [string]$Main, [string]$Work)
. "$PSScriptRoot\guilib.ps1"
$Exe = (Resolve-Path $Exe).Path
if (Test-Path $Work) { Remove-Item -Recurse -Force $Work }
function Install { (Start-Process $Exe -ArgumentList '/silent', '/filesonly', "/dir=`"$Work`"" -PassThru -Wait).ExitCode }
Test-That 'silent install' ((Install) -eq 0 -and (Test-Path "$Work\$Main") -and (Test-Path "$Work\uninstall.exe"))
$lock = [IO.File]::Open("$Work\$Main", 'Open', 'Read', 'Read')
try { Test-That 'install over a file in use fails cleanly' ((Install) -eq 1) } finally { $lock.Close() }
Test-That 'install over an existing copy' ((Install) -eq 0)
[IO.File]::WriteAllText("$Work\mine.txt", 'x')
Start-Process "$Work\uninstall.exe" -ArgumentList '/silent' -Wait
for ($n = 0; $n -lt 60 -and (Test-Path "$Work\uninstall.exe"); $n++) { Start-Sleep -Milliseconds 100 }
Test-That 'uninstall removes the app and keeps other files' (-not (Test-Path "$Work\$Main") -and -not (Test-Path "$Work\uninstall.exe") -and (Test-Path "$Work\mine.txt"))
"$bad failed"
exit $bad
