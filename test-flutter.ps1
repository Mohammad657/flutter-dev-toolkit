# Makes real apps with a real Flutter and uses them like a person, against the local test servers. Needs Flutter and the internet.
# Run test-net.ps1 first: it builds the programs. -Only runs some parts, such as shop,otp_bloc. -Keep leaves the apps in the folder -Work.
param([string]$Flutter, [string]$Dotnet = 'dotnet', [string]$Only, [string]$Work, [switch]$Keep, [switch]$Child)
$ErrorActionPreference = 'Stop'
$windows = $env:OS -eq 'Windows_NT'; $root = $PSScriptRoot; $exe = if ($windows) { '.exe' } else { '' }; $utf = New-Object Text.UTF8Encoding $false
[Console]::OutputEncoding = $utf; $env:FDT_LANG = 'en'; if ($Dotnet -ne 'dotnet') { $env:DOTNET_ROOT = Split-Path $Dotnet }
if (-not $Flutter) { $found = Get-Command flutter -ErrorAction SilentlyContinue; if (-not $found) { throw 'Flutter was not found. Give its path with -Flutter.' }; $Flutter = $found.Source }
if ($windows -and $Flutter -notmatch '\.bat$') { $Flutter += '.bat' }
function Program([string]$name) { "$root/artifacts/bin/$name/release/$name$exe" }
# The kind of sign-in, then the way the app keeps its state.
$parts = "shop", "shop_bloc", "shop_riverpod", "shop_freezed", "shop_json", "shop_riverpod_freezed", "shop_offline", "shop_bloc_json_offline", "otp", "otp_bloc", "otp_riverpod", "oauth2", "session", "api_key", "basic", "workspace", "feed", "feed_bloc_json", "feed_riverpod_freezed", "pkce"
if (-not $Work) { $Work = Join-Path ([IO.Path]::GetTempPath()) ('fdf' + [Guid]::NewGuid().ToString('N').Substring(0, 6)) }
New-Item -ItemType Directory $Work -Force | Out-Null

if (-not $Child) {
    $chosen = if ($Only) { @($Only.Split(",")) } else { $parts }; foreach ($c in $chosen) { if ($parts -notcontains $c) { throw "Unknown part: $c" } }
    # Three at a time. Each part has its own folder and port.
    $shell = (Get-Process -Id $PID).Path; $waiting = New-Object Collections.Queue (, @($chosen)); $running = @{}; $bad = @()
    try {
        while ($waiting.Count -or $running.Count) {
            while ($waiting.Count -and $running.Count -lt 3) {
                $name = $waiting.Dequeue()
                $p = Start-Process $shell -PassThru -NoNewWindow -RedirectStandardOutput "$Work/$name.log" -RedirectStandardError "$Work/$name.err" -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-Flutter', "`"$Flutter`"", '-Dotnet', "`"$Dotnet`"", '-Child', '-Only', $name, '-Work', "`"$Work`""
                [void]$p.Handle; $running[$name] = $p
            }
            Start-Sleep -Milliseconds 300
            foreach ($name in @($running.Keys)) {
                if (-not $running[$name].HasExited) { continue }
                $code = $running[$name].ExitCode; $running.Remove($name); "== $name"; Get-Content "$Work/$name.log", "$Work/$name.err" -Encoding UTF8 | Where-Object { $code -or $_ -match '^ok|^FAIL' }; if ($code) { $bad += $name }
            }
        }
    } finally { foreach ($p in $running.Values) { if (-not $p.HasExited) { Stop-Process -Id $p.Id } }; if (-not $Keep) { Remove-Item -Recurse -Force $Work -ErrorAction SilentlyContinue } }
    if ($bad) { "`nFAILED: $($bad -join ', ')"; exit 1 }
    "`nEvery app works."; exit 0
}

$port = 18031 + [array]::IndexOf($parts, $Only); $kind = $Only -replace "_(bloc|riverpod|freezed|json|offline).*$"; $state = if ($Only -match "bloc|riverpod") { $Matches[0] } else { "cubit" }; $models = if ($Only -match "freezed") { "freezed" } elseif ($Only -match "_json") { "json_serializable" } else { "plain" }; $dir = "$Work/$Only"; New-Item -ItemType Directory $dir | Out-Null
function Must([string]$what, [scriptblock]$run) { $lines = & $run 2>&1 | ForEach-Object { "$_" }; if ($LASTEXITCODE) { $lines; "FAIL  $Only $what, exit code $LASTEXITCODE"; exit 1 }; "ok    $Only $what" }
$ErrorActionPreference = 'Continue' # Windows PowerShell stops at the error text of a program
if ($kind -eq "workspace") {
    # The whole way with the terminal program, and a second test server as the real backend
    $w = Program workspace; $in = "--in", $dir; Must "a workspace" { & $w new $dir }; Must "the contract" { & $w contract "$root/examples/shop-api.yaml" @in }; Must "the test server" { & $w server --port $port @in }
    Must "the app" { & $w app my_shop --language en --flutter $Flutter @in }; Must "the tests, also against the test server" { & $w test --flutter $Flutter @in }
    $real = Get-Content "$dir/servers.json" -Raw -Encoding UTF8 | ConvertFrom-Json; $real.Servers[0].Port = $port + 100; [IO.File]::WriteAllText("$dir/real.json", ($real | ConvertTo-Json -Depth 20), $utf)
    $process = Start-Process (Program authserver) -ArgumentList "--project", "`"$dir/real.json`"" -PassThru -NoNewWindow -RedirectStandardOutput "$dir/real.log" -RedirectStandardError "$dir/real.err"
    try {
        for ($i = 0; $i -lt 50; $i++) { try { (New-Object Net.Sockets.TcpClient("127.0.0.1", $port + 100)).Close(); break } catch { Start-Sleep -Milliseconds 100 } }
        $url = "http://127.0.0.1:$($port + 100)"; & $w backend $url @in | Out-Null; if ($LASTEXITCODE -ne 3) { "FAIL  workspace: a backend that refuses gave $LASTEXITCODE"; exit 1 }; & $w switch --yes @in 2>&1 | Out-Null; if ($LASTEXITCODE -ne 1) { "FAIL  workspace: switched in spite of differences"; exit 1 }
        $env:SHOP_TOKEN = (Invoke-RestMethod "$url/auth/login" -Method Post -ContentType "application/json" -Body '{"email":"user@example.com","password":"secret123"}').access_token
        Must "the real backend fits" { & $w backend $url --token-env SHOP_TOKEN @in }; Must "the switch" { & $w switch --yes @in }; if (-not [IO.File]::ReadAllText("$dir/my_shop/lib/core/config/environment.dart").Contains("prod('$url")) { "FAIL  workspace: the address is not in the app"; exit 1 }
    } finally { if (-not $process.HasExited) { Stop-Process -Id $process.Id } }
    exit 0
}
$features = $kind -in 'shop', 'feed'
$source = if ($features) { "$root/examples/project.json" } else { "$root/examples/sign-in/$kind.json" }
$config = Get-Content $source -Raw -Encoding UTF8 | ConvertFrom-Json; $config.OutputDir = $dir; $config.Platforms = 'android'; $config | Add-Member FlutterPath $Flutter -Force; $config | Add-Member State $state -Force; $config | Add-Member Models $models -Force; $config | Add-Member Offline ($Only -match "offline") -Force
if ($state -ne "cubit" -and $kind -eq "shop") { foreach ($x in @{ SignUpEnabled = $true; SignUpPath = "auth/register"; SignUpRequest = '{"name":"Sara","email":"sara@example.com","password":"secret123"}'; SignUpResponse = $config.SignInResponse }.GetEnumerator()) { $config | Add-Member $x.Key $x.Value -Force } }
[IO.File]::WriteAllText("$dir/app.json", ($config | ConvertTo-Json -Depth 9), $utf); $app = "$dir/$($config.ProjectName)"
Must 'the app is made, and its own checks pass' { & (Program authgen) create "$dir/app.json" }
if ($features) {
    $contract = "$root/examples/$kind-api.yaml"
    Must 'the contract becomes features' { & (Program apicontract) features $contract --app $app --out "$dir/features.json" }
    Must 'the features are added, and their checks pass' { & (Program authgen) feature "$dir/features.json" }
    Must 'the contract becomes a server' { & (Program apicontract) mock $contract --project "$dir/server.json" --kind jwt_refresh --data }
    $server = Get-Content "$dir/server.json" -Raw -Encoding UTF8 | ConvertFrom-Json; $server.Servers[0] | Add-Member Port $port -Force; $arguments = '--project', "`"$dir/server.json`""
} else { $server = @{ Port = $port; TokenSeconds = 2 }; $arguments = $(if ($kind -eq "pkce") { "oauth2" } else { $kind }), "`"$dir/server.json`"" }
[IO.File]::WriteAllText("$dir/server.json", ($server | ConvertTo-Json -Depth 20), $utf)
$process = Start-Process (Program authserver) -ArgumentList $arguments -PassThru -NoNewWindow -RedirectStandardOutput "$dir/server.log" -RedirectStandardError "$dir/server.err"
try {
    for ($i = 0; $i -lt 50; $i++) { try { (New-Object Net.Sockets.TcpClient('127.0.0.1', $port)).Close(); break } catch { Start-Sleep -Milliseconds 100 } }
    $material = [regex]::Match([IO.File]::ReadAllText("$app/lib/main.dart"), "import '(package:(?:flutter/material|material_ui/material_ui)\.dart)'").Groups[1].Value
    New-Item -ItemType Directory "$app/test/journey" | Out-Null; Push-Location $app;
    foreach ($name in @($(if ($features) { $kind } elseif ($kind -eq 'pkce') { 'pkce' } else { 'sign_in' })) + @(if ($Only -match 'offline') { 'offline' })) {
        $test = [IO.File]::ReadAllText("$root/flutter_auth_gen/tests/flutter/${name}_test.dart.txt")
        [IO.File]::WriteAllText("$app/test/journey/${name}_test.dart", $test.Replace('{{pkg}}', $config.ProjectName).Replace('{{kind}}', $kind).Replace('{{material}}', $material), $utf)
        Must "a person uses the app ($name)" { & $Flutter test "test/journey/${name}_test.dart" "--dart-define=API_BASE_URL=http://127.0.0.1:$port/" }
    }
    if ($features) { Must 'the addition is undone' { & (Program authgen) feature-undo $app }; if ((Test-Path "$app/lib/features/products") -or (Test-Path "$app/lib/features/posts")) { 'FAIL  shop: files are left'; exit 1 } }
} finally { Pop-Location; if (-not $process.HasExited) { Stop-Process -Id $process.Id } }
exit 0
