# Builds and tests the terminal programs on .NET 10, on Windows, Linux and macOS. Needs the .NET 10 SDK, and PowerShell 7 outside Windows.
# -Dotnet is the dotnet program when it is not in the PATH. On Windows, run build.ps1 first: the results are compared with those programs.
# -Repeat runs the server test several times, to find problems that only happen sometimes.
# -Only runs the groups whose name fits, such as "Generator|contract".
param([string]$Dotnet = 'dotnet', [int]$Repeat = 1, [string]$Only)
$ErrorActionPreference = 'Stop'
$windows = $env:OS -eq 'Windows_NT'
$root = $PSScriptRoot; $exe = if ($windows) { '.exe' } else { '' }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'; $env:DOTNET_NOLOGO = '1'
# The build tasks of Avalonia would send statistics.
$env:AVALONIA_TELEMETRY_OPTOUT = '1'
if ($Dotnet -ne 'dotnet') { $env:DOTNET_ROOT = Split-Path $Dotnet }
$env:FDT_LANG = 'ar'
[Console]::OutputEncoding = New-Object Text.UTF8Encoding $false
$work = Join-Path ([IO.Path]::GetTempPath()) ('fdn' + [Guid]::NewGuid().ToString('N').Substring(0, 6))
New-Item -ItemType Directory $work | Out-Null
$failed = @()
function Program([string]$name) { "$root/artifacts/bin/$name/release/$name$exe" }
function Step([string]$name, [scriptblock]$run) {
    if ($Only -and $name -ne 'Build' -and $name -notmatch $Only) { return }
    "`n== $name"; $global:LASTEXITCODE = 0
    # Each line is shown at once, so the log of a test that hangs tells where.
    $lines = New-Object 'Collections.Generic.List[string]'; & $run | ForEach-Object { $lines.Add("$_"); $_ }
    if ($LASTEXITCODE) {
        $script:failed += $name
        if ($env:GITHUB_ACTIONS) { $bad = @($lines | Where-Object { $_ -match '^FAIL|FAILED|xception' }); if (-not $bad) { $bad = $lines | Select-Object -Last 5 }; foreach ($l in $bad) { "::error title=$name::$l" } }
    }
}
# Every file of the folder with its checksum.
function Get-Sums([string]$dir) { $full = (Resolve-Path $dir).Path; Get-ChildItem $full -Recurse -File | ForEach-Object { $_.FullName.Substring($full.Length + 1).Replace('\', '/') + ' ' + (Get-FileHash $_.FullName).Hash } | Sort-Object }

function Test-Generator {
    $config = Get-Content "$root/examples/project.json" -Raw -Encoding UTF8 | ConvertFrom-Json
    $builds = @{ new = Program authgen }; if ($windows) { $builds.old = "$root/flutter_auth_gen/dist/authgen.exe" }
    $bad = 0
    foreach ($language in 'ar', 'en') {
        $env:FDT_LANG = $language; $sums = @{}
        foreach ($b in $builds.Keys) {
            $out = "$work/$b-$language"; New-Item -ItemType Directory $out | Out-Null
            $config.OutputDir = $out; [IO.File]::WriteAllText("$out.json", ($config | ConvertTo-Json -Depth 9))
            & $builds[$b] preview "$out.json" | Out-Null
            if ($LASTEXITCODE) { $bad++; "FAIL  $b preview, exit code $LASTEXITCODE" }
            $sums[$b] = @(Get-Sums $out)
        }
        $count = $sums.new.Count
        if ($count -lt 30) { $bad++; "FAIL  only $count files" } else { "ok    $count files ($language)" }
        if (Get-ChildItem "$work/new-$language" -Recurse -File | Where-Object { [IO.File]::ReadAllText($_.FullName) -match "`r|\{\{\w+\}\}|^//#" }) { $bad++; 'FAIL  unfinished text or a wrong line end' }
        if ($sums.old) { if (Compare-Object $sums.old $sums.new) { $bad++; 'FAIL  different from the Windows program' } else { 'ok    the same as the Windows program' } }
    }
    # The other kinds of sign-in
    foreach ($f in Get-ChildItem "$root/examples/sign-in" -Filter *.json) {
        $kind = Get-Content $f.FullName -Raw -Encoding UTF8 | ConvertFrom-Json; $sums = @{}
        foreach ($b in $builds.Keys) {
            $out = "$work/$b-kinds"; New-Item -ItemType Directory $out -Force | Out-Null; $kind.OutputDir = $out; [IO.File]::WriteAllText("$out.json", ($kind | ConvertTo-Json -Depth 9))
            & $builds[$b] preview "$out.json" | Out-Null; if ($LASTEXITCODE) { $bad++; "FAIL  $b $($f.BaseName), exit code $LASTEXITCODE" } else { $sums[$b] = @(Get-Sums "$out/$($kind.ProjectName)") }
        }
        if (Get-ChildItem "$work/new-kinds" -Recurse -File | Where-Object { [IO.File]::ReadAllText($_.FullName) -match "`r|\{\{\w+\}\}|^//#" }) { $bad++; "FAIL  unfinished text in $($f.BaseName)" }
        if ($sums.old -and (Compare-Object $sums.old $sums.new)) { $bad++; "FAIL  $($f.BaseName) is different from the Windows program" } else { "ok    $($f.BaseName)" }
    }
    # Several requests of a contract as one addition
    $app = "$work/new-en/$($config.ProjectName)"; [IO.File]::WriteAllText("$app/pubspec.yaml", "name: $($config.ProjectName)`ndependencies:`n  dio: ^5.0.0`n  get_it: ^9.0.0`n  go_router: ^18.0.0`n  flutter_bloc: ^9.0.0`n")
    & (Program apicontract) features "$root/examples/shop-api.yaml" --app $app --out "$work/features.json" | Out-Null
    $texts = @{}; foreach ($b in $builds.Keys) { $texts[$b] = (& $builds[$b] feature-diff "$work/features.json") -join "`n"; if ($LASTEXITCODE) { $bad++; "FAIL  $b feature-diff, exit code $LASTEXITCODE" } }
    if ([regex]::Matches($texts.new, '(?m)^\+\+\+ b/').Count -lt 40) { $bad++; 'FAIL  the features are missing' } else { 'ok    features from a contract' }
    if ($texts.old) { if ($texts.old -cne $texts.new) { $bad++; 'FAIL  features different from the Windows program' } else { 'ok    the same features as the Windows program' } }
    $env:FDT_LANG = 'ar'; $global:LASTEXITCODE = $bad
}

function Test-Json {
    $new = @(& (Program JsonCases)); "$($new.Count) lines"
    if (-not $windows) { $global:LASTEXITCODE = [int]($new.Count -lt 90); return }
    . "$root/shared/Build.ps1"
    Invoke-Csc "$work\JsonOld.exe" @("$root\shared\tests\JsonCases.cs") @{} @('/target:exe', '/r:System.Web.Extensions.dll')
    $different = @(Compare-Object @(& "$work\JsonOld.exe") $new -CaseSensitive); $different | ForEach-Object { "FAIL  $($_.SideIndicator) $($_.InputObject)" }
    $global:LASTEXITCODE = $different.Count
}

function Test-SdkProgram {
    $ErrorActionPreference = 'Continue' # Windows PowerShell stops at the error text of a program
    $p = Program androidsdk; $bad = 0; $sdk = "$work/an sdk"
    & $p help | Out-Null; if ($LASTEXITCODE -ne 0) { $bad++; 'FAIL  help' }
    & $p status --sdk $sdk; if ($LASTEXITCODE -ne 0) { $bad++; 'FAIL  status' }
    & $p status extra words 2>$null | Out-Null; if ($LASTEXITCODE -ne 2) { $bad++; 'FAIL  wrong usage must be 2' }
    if (Test-Path $sdk) { $bad++; 'FAIL  reading must not create the folder' }
    $global:LASTEXITCODE = $bad
}

function Test-EnvironmentProgram {
    $ErrorActionPreference = 'Continue'
    $p = Program flutterenv; $bad = 0; $file = "$work/environment.json"; $env:FVM_CACHE_PATH = "$work/no fvm"
    $cases = @(@(0, 'help'), @(2, 'nothing'), @(2, 'clean'), @(2, 'versions', '--wrong'), @(0, 'versions'), @(0, 'emulators'), @(1, 'remove', '3.1.0'), @(1, 'clean', 'not-there'), @(0, 'export', $file), @(1, 'export', $file), @(0, 'import', $file), @(1, 'import', "$work/none.json"))
    foreach ($c in $cases) { $said = (& $p @($c | Select-Object -Skip 1) 2>&1) -join "`n"; if ($LASTEXITCODE -ne $c[0]) { $bad++; "FAIL  $($c[1..9] -join ' ') gave $LASTEXITCODE, not $($c[0]): $said" } else { "ok    $($c[1..9] -join ' ')".Replace($work, '') } }
    & $p check | Out-Null; if ($LASTEXITCODE -notin 0, 3) { $bad++; 'FAIL  check' }
    # No phone: a message, and nothing in the output for a script. A pretend adb answers.
    $sdk = "$work/pretend sdk"; New-Item -ItemType Directory "$sdk/platform-tools" | Out-Null
    if ($windows) { [IO.File]::WriteAllText("$work/adb.cs", 'class P { static void Main(string[] a) { System.Console.WriteLine(a.Length > 0 && a[0] == "devices" ? "List of devices attached" : "List of discovered mdns services"); } }'); & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo "/out:$sdk\platform-tools\adb.exe" "$work\adb.cs" | Out-Null }
    else { [IO.File]::WriteAllText("$sdk/platform-tools/adb", "#!/bin/sh`necho List of devices attached`n"); chmod +x "$sdk/platform-tools/adb" }
    foreach ($c in 'devices', 'nearby') {
        $out = (& $p $c --sdk $sdk 2> "$work/said.txt") -join "`n"; $said = [IO.File]::ReadAllText("$work/said.txt")
        if ($LASTEXITCODE -or $out.Trim() -or $said.Trim().Length -lt 10) { $bad++; "FAIL  $c without a phone gave $LASTEXITCODE, out: $out, said: $said" } else { "ok    $c without a phone says so" }
    }
    Remove-Item Env:FVM_CACHE_PATH; $global:LASTEXITCODE = $bad
}

function Test-DoctorProgram {
    $ErrorActionPreference = 'Continue'
    $p = Program projectdoctor; $bad = 0; $project = "$work/an app"
    New-Item -ItemType Directory "$project/android/app" | Out-Null
    [IO.File]::WriteAllText("$project/pubspec.yaml", "name: demo`nenvironment:`n  sdk: ^99.0.0`nflutter:`n"); [IO.File]::WriteAllText("$project/android/app/build.gradle", "android {`n  compileSdk 36`n}`n")
    $before = Get-Sums $project
    $json = (& $p $project --json --offline) -join "`n" | ConvertFrom-Json; $code = $LASTEXITCODE
    if ($code -ne 3 -or $json.name -ne 'demo' -or @($json.items | Where-Object { $_.id -eq 'gradle' -and $_.status -eq 'Missing' }).Count -ne 1) { $bad++; "FAIL  JSON result, exit code $code" } else { 'ok    JSON result and exit code' }
    if (Compare-Object $before (Get-Sums $project)) { $bad++; 'FAIL  the project changed' } else { 'ok    the project is unchanged' }
    & $p "$work/nothing" 2>$null | Out-Null; if ($LASTEXITCODE -ne 1) { $bad++; 'FAIL  a wrong folder must be 1' }
    & $p a b 2>$null | Out-Null; if ($LASTEXITCODE -ne 2) { $bad++; 'FAIL  wrong usage must be 2' }
    $global:LASTEXITCODE = $bad
}

function Test-ContractProgram {
    $ErrorActionPreference = 'Continue'
    $p = Program apicontract; $bad = 0; $dir = "$work/contracts"; New-Item -ItemType Directory $dir | Out-Null; $shop = "$root/core/tests/contract/shop.yaml"
    function Expect([int]$code, [string[]]$arguments) { $script:said = (& $p $arguments 2>&1) -join "`n"; if ($LASTEXITCODE -ne $code) { "FAIL  $($arguments[0]) gave exit code $LASTEXITCODE, not ${code}: $script:said" } else { "ok    $($arguments -join ' ')".Replace($root, '').Replace($work, '') } }
    $lines = @(
        Expect 0 'show', $shop
        Expect 0 'convert', $shop, '--to', 'postman', '--out', "$dir/shop.json"
        Expect 1 'convert', $shop, '--to', 'postman', '--out', "$dir/shop.json"
        Expect 0 'mock', "$dir/shop.json", '--project', "$dir/servers.json", '--kind', 'jwt_refresh'
        Expect 0 'convert', "$dir/servers.json", '--to', 'swagger', '--out', "$dir/mock.json"
        Expect 0 'compare', $shop, $shop
        Expect 3 'compare', $shop, "$root/examples/servers-project.json"
        Expect 1 'check', $shop, '--url', 'http://127.0.0.1:9', '--token-env', 'NOT_THERE_AT_ALL'
        Expect 1 'check', $shop, '--url', 'http://127.0.0.1:9'
        Expect 2 'check', $shop
        Expect 1 'show', "$dir/nothing.yaml"
    )
    $lines; $global:LASTEXITCODE = @($lines | Where-Object { $_ -match '^FAIL' }).Count
}


try {
    Step 'Build' { & $Dotnet build "$root/FlutterDevToolkit.slnx" -c Release -v q }
    if ($failed) { throw 'The build failed.' }
    # The long tests run beside each other.
    $beside = [ordered]@{}
    foreach ($name in 'CoreTests', 'DoctorWindowTests', 'ServersWindowTests', 'GeneratorWindowTests', 'SdkWindowTests', 'WorkspaceWindowTests') {
        if ($Only -and $name -notmatch $Only) { continue }
        $beside[$name] = Start-Process (Program $name) -ArgumentList "`"$work/$name`"" -PassThru -NoNewWindow -RedirectStandardOutput "$work/$name.log" -RedirectStandardError "$work/$name.err"
        [void]$beside[$name].Handle # keeps the exit code
    }
    Step 'JSON' { Test-Json }
    Step 'Project Doctor' { & (Program DoctorTests) "$work/doctor" }
    Step 'Project Doctor program' { Test-DoctorProgram }
    Step 'API contracts' { & (Program ContractTests) "$work/contract" }
    Step 'PKCE and OpenID Connect' { & (Program OidcTests) }
    Step 'WebSocket and Server-Sent Events' { & (Program LiveTests) }
    Step 'Features from a contract' { & (Program FeatureTests) "$work/features" }
    Step 'Workspace' { & (Program WorkspaceTests) "$work/workspace" }
    Step 'Environment' { & (Program EnvironmentTests) "$work/environment" }
    Step 'Environment program' { Test-EnvironmentProgram }
    Step 'API contract program' { Test-ContractProgram }
    Step 'Generator' { Test-Generator }
    Step 'Android SDK program' { Test-SdkProgram }
    foreach ($i in 1..$Repeat) { Step 'Auth Test Servers: HTTP' { & "$root/flutter_auth_gen/tests/servers.ps1" -Exe (Program authserver) } }
    foreach ($name in $beside.Keys) { Step $name { $beside[$name].WaitForExit(); Get-Content "$work/$name.log", "$work/$name.err" -Encoding UTF8; $global:LASTEXITCODE = $beside[$name].ExitCode } }
} finally {
    if ($beside) { foreach ($p in $beside.Values) { if (-not $p.HasExited) { Stop-Process -Id $p.Id } } } Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue }
if ($failed) { "`nFAILED: $($failed -join ', ')"; exit 1 }
"`nAll test groups passed."; exit 0
