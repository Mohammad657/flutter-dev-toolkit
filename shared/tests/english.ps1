# Opens every page of a window in English and looks for text that is still Arabic. Then changes the language with the button.
param([string]$Exe, [string]$Work, [string]$Shots)
. "$PSScriptRoot\guilib.ps1"
$Exe = (Resolve-Path $Exe).Path; $app = [IO.Path]::GetFileNameWithoutExtension($Exe)
if (Test-Path $Work) { Remove-Item -Recurse -Force $Work }
New-Item -ItemType Directory -Force "$Work\r\FlutterDevToolkit", "$Work\r\FlutterAuthGen", "$Work\l\FlutterSdkManager", "$Work\sdk" | Out-Null
$file = "$Work\r\FlutterDevToolkit\language.txt"; [IO.File]::WriteAllText($file, 'en')
[IO.File]::WriteAllText("$Work\l\FlutterSdkManager\settings.json", (@{ SdkPath = "$Work\sdk"; FlutterPath = ''; Theme = 'light' } | ConvertTo-Json -Compress))
# The choice comes from the file, as for a user. A closed port stands in for the repository, so nothing goes to the internet.
$vars = @{ FDT_LANG = ''; APPDATA = "$Work\r"; LOCALAPPDATA = "$Work\l"; FSM_TEST_REPOSITORY = 'http://127.0.0.1:9/' }
function Get-Arabic($root) {
    foreach ($e in $root.FindAll($Tree::Subtree, [Windows.Automation.Condition]::TrueCondition)) {
        $c = $e.Current; if ($c.AutomationId -eq 'LanguageButton') { continue }
        $texts = @($c.Name, $c.HelpText); $v = $null; if ($e.TryGetCurrentPattern([Windows.Automation.ValuePattern]::Pattern, [ref]$v)) { $texts += $v.Current.Value }
        # The button names the other language in that language.
        foreach ($t in $texts) { if ($t -match '[\u0600-\u06FF]' -and $t -ne "$([char]0x627)$([char]0x644)$([char]0x639)$([char]0x631)$([char]0x628)$([char]0x64A)$([char]0x629)") { "$($c.AutomationId): $t" } }
    }
}
function Test-Page([string]$name, $root = $Win) { Start-Sleep -Milliseconds 250; $a = @(Get-Arabic $root | Select-Object -Unique); Test-That "$app, ${name}: English only" ($a.Count -eq 0) ($a -join ' | '); Get-Shot "$Shots\en-$app-$($name -replace '\W', '').png" $root }
function Find-Dialog { for ($n = 0; $n -lt 30; $n++) { $d = $Win.FindFirst($Tree::Children, (New-Object Windows.Automation.PropertyCondition $AE::ControlTypeProperty, ([Windows.Automation.ControlType]::Window))); if ($d) { return $d }; Start-Sleep -Milliseconds 100 } }
$p = Start-App $Exe $vars; $next = $null
try {
    $pages = switch ($app) { 'FlutterAuthGen' { 'NavProject', 'NavSignIn', 'NavSignUp', 'NavToken', 'NavCreate', 'NavFeature' } 'AuthServers' { 'TabServers', 'TabApis' } default { 'NavHome', 'NavEssentials', 'NavPackages', 'NavJdk', 'NavLicenses', 'NavFlutter', 'NavDownloads' } }
    foreach ($page in $pages) {
        Select-El (Find-Id $page)
        if ($page -eq 'NavSignUp') { Switch-El (Find-Id 'SignUpEnabled') }
        if ($page -eq 'NavToken') { Switch-El (Find-Id 'FixPaths') }
        Test-Page $page
    }
    if ($app -eq 'AuthServers') {
        Start-ThreadInvoke (Find-Id 'AddApi'); $d = Find-Dialog; Invoke-El (Find-Id 'SaveApi' $d); Test-Page 'API window' $d; $d.GetCurrentPattern([Windows.Automation.WindowPattern]::Pattern).Close(); Start-Sleep -Milliseconds 300
        Select-El (Find-Id 'TabServers'); Start-ThreadInvoke (Find-Id 'start_jwt_refresh'); $d = Find-Dialog; Test-Page 'server window' $d
        Select-El (Find-Name 'Paths and settings' $d); Test-Page 'server paths' $d
        $port = Get-Random -Minimum 21000 -Maximum 29000; Set-Text (Find-Id 'Port' $d) "$port"; Invoke-El (Find-Id 'StartButton' $d); Start-Sleep -Milliseconds 500; Test-Page 'running server'
        $docs = (New-Object Net.WebClient).DownloadString("http://localhost:$port/openapi.json"); Test-That 'API description: English only' ($docs -notmatch '[\u0600-\u06FF]')
    }
    # Cancel changes nothing. Then the tool opens again in Arabic.
    Start-ThreadInvoke (Find-Id 'LanguageButton'); $d = Find-Dialog; Test-Page 'language window' $d; Invoke-El (Find-Id 'No' $d); Start-Sleep -Milliseconds 300
    Test-That 'cancel keeps the language' ((-not $p.HasExited) -and [IO.File]::ReadAllText($file) -eq 'en')
    Start-ThreadInvoke (Find-Id 'LanguageButton'); Invoke-El (Find-Id 'Yes' (Find-Dialog)); [void]$p.WaitForExit(5000)
    for ($n = 0; $n -lt 80 -and -not $next; $n++) { Start-Sleep -Milliseconds 100; $next = Get-Process $app -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $Exe -and $_.StartTime -gt $p.StartTime -and $_.MainWindowHandle -ne 0 } | Select-Object -First 1 }
    Test-That 'the tool opens again' $next
    if ($next) { $Win = $AE::FromHandle($next.MainWindowHandle); Test-That 'in Arabic' ([IO.File]::ReadAllText($file) -eq 'ar' -and @(Get-Arabic $Win).Count -gt 5 -and (Find-Id 'LanguageButton').Current.Name -eq 'English') }
} finally { foreach ($x in $p, $next) { if ($x -and -not $x.HasExited) { $x.CloseMainWindow() | Out-Null; if (-not $x.WaitForExit(3000)) { $x.Kill() } } } }
"$bad failed"; exit $bad
