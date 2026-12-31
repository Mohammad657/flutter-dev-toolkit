# Starts every auth server on a test port and checks it with real HTTP requests. -Exe tests another build of authserver.
# Runs in Windows PowerShell, and in PowerShell 7 on every system.
param([string]$Exe = "$(Split-Path $PSScriptRoot)/dist/authserver.exe")
$ErrorActionPreference = 'Stop'
$Exe = (Resolve-Path $Exe).Path
# The texts of the docs are checked in Arabic.
$env:FDT_LANG = 'ar'
$hide = @{}; if ($env:OS -eq 'Windows_NT') { $hide.WindowStyle = 'Hidden' }
Add-Type -AssemblyName System.Net.Http

$dir = Join-Path ([IO.Path]::GetTempPath()) ('as' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory $dir | Out-Null
$script:failed = 0
$script:secrets = New-Object 'Collections.Generic.HashSet[string]'
$procs = @()
$handler = New-Object Net.Http.HttpClientHandler; $handler.UseCookies = $false; $handler.AllowAutoRedirect = $false
$client = New-Object Net.Http.HttpClient($handler); $client.Timeout = [TimeSpan]::FromSeconds(20)
function Check($name, $ok) { if ($ok) { "ok    $name" } else { $script:failed++; "FAIL  $name   last: $($script:last.Status) $($script:last.Text)" } }
function Send($port, $method, $path, $body, $headers = @{}, $type = 'application/json') {
    $m = New-Object Net.Http.HttpRequestMessage((New-Object Net.Http.HttpMethod($method)), "http://127.0.0.1:$port/$path")
    if ($null -ne $body) { $m.Content = New-Object Net.Http.StringContent($body, [Text.Encoding]::UTF8, $type) }
    foreach ($k in $headers.Keys) { [void]$m.Headers.TryAddWithoutValidation($k, $headers[$k]) }
    $r = $client.SendAsync($m).Result
    $text = $r.Content.ReadAsStringAsync().Result
    $h = @{}; foreach ($x in $r.Headers) { $h[$x.Key] = $x.Value -join ',' }
    $script:last = [pscustomobject]@{ Status = [int]$r.StatusCode; Text = $text; Json = $(if ($text) { $text | ConvertFrom-Json }); Headers = $h }
    foreach ($m in [regex]::Matches("$text $($h['Set-Cookie'])", '"(?:token|\w+_token|api_key)":"([^"]{12,})"|session_id=([^;\s]{12,})')) { [void]$script:secrets.Add($m.Groups[1].Value + $m.Groups[2].Value) }
    $script:last
}
# Outside Windows, PowerShell itself would copy the output of every program into its file, and a program waits while nobody reads. The shell gives it the file.
[IO.File]::WriteAllText("$dir/run.sh", "exec `"`$1`" `"`$2`" `"`$3`" --requests `"`$6`" > `"`$4`" 2> `"`$5`"`n")
function Start-Server($kind, $config, $log, $err) {
    if ($hide.Count) { Start-Process $exe -ArgumentList $kind, "`"$config`"", "--requests", "`"$log.jsonl`"" -PassThru @hide -RedirectStandardOutput $log -RedirectStandardError $err }
    else { Start-Process sh -ArgumentList "`"$dir/run.sh`"", "`"$exe`"", $kind, "`"$config`"", "`"$log`"", "`"$err`"", "`"$log.jsonl`"" -PassThru }
}
function Bearer($t) { @{ Authorization = "Bearer $t" } }
function Start-Auth($kind, $port, $cfg = @{}) {
    $cfg.Port = $port
    $f = "$dir/$kind$port.json"; [IO.File]::WriteAllText($f, ($cfg | ConvertTo-Json -Depth 9))
    $script:procs += Start-Server $kind $f "$dir/$kind$port.log" "$dir/$kind$port.err"
}
try {
    Start-Auth jwt_refresh 18001 @{ TokenSeconds = 2 }
    Start-Auth jwt 18002; Start-Auth permanent 18003; Start-Auth oauth2 18004; Start-Auth otp 18005
    Start-Auth session 18006; Start-Auth api_key 18007; Start-Auth basic 18008
    # A custom shape: nested, wrapped, own names, numeric pin, refresh with the access token
    Start-Auth jwt_refresh 18009 @{ LoginPath = '/api/v1/signin/'; Request = '{"user":{"mobile":"0770"},"pin":1234,"device":"=mobile","fcm":null}'
        Response = '{"status":true,"data":{"tokens":{"access":{"token":"x"},"refresh":{"token":"y"}},"profile":{"id":"u1","mobile":"-"}}}'; RegisterResponse = '{"message":"created"}' }
    Start-Auth jwt_refresh 18010 @{ Response = '{"token":"","expires_in":1}' }
    Start-Auth jwt_refresh 18012 @{ Apis = @(
        @{ Method = 'GET'; Path = 'products'; Responses = @{ '200' = '{"data":[{"id":1,"price":10.0,"name":"قلم"}]}' } }
        @{ Method = 'GET'; Path = '/news/'; Protected = $false; Responses = @{ '200' = '[{"id":1}]' } }
        @{ Method = 'POST'; Path = 'products'; Status = 201; Request = @{ title = 'x'; price = 1.5 }; Responses = @{ '201' = @{ title = '{{title}}'; price = '{{price}}'; note = '{{title}} saved' } } }
        @{ Method = 'GET'; Path = 'products/:id?page=1'; Responses = @{ '200' = @{ id = '{{id}}'; page = '{{page}}' } } }
        @{ Method = 'GET'; Path = 'products/new'; Responses = @{ '200' = @{ fixed = $true } } }
        @{ Method = 'POST'; Path = 'broken'; Status = 503; Request = @{ a = 1 }; Responses = @{ '503' = @{ message = 'down' }; '200' = '{}' } }
        @{ Method = 'DELETE'; Path = 'products/{id}'; Status = 204 }
        @{ Method = 'PUT'; Path = 'me'; Responses = @{ '200' = @{ name = '{{name}}' } } }
        @{ Method = 'POST'; Path = 'upload'; Protected = $false; Request = @{ title = 'x'; file = 'x' }; Responses = @{ '200' = '{"title":"{{title}}","file":"{{file}}"}' } }
        @{ Method = 'GET'; Path = 'slow'; Protected = $false; DelaySeconds = 1; Responses = @{ '200' = '{}' } }) }
    # Answers that depend on the request, in a project file with two servers and a shared list of routes
    [IO.File]::WriteAllText("$dir/project.json", (@{ Version = 1
        Servers = @(@{ Kind = 'jwt_refresh'; Port = 18013 }, @{ Kind = 'basic'; Port = 18014 })
        Apis = @(@{ Method = 'GET'; Path = 'items/{id}'; Protected = $false; Responses = @{ '200' = @{ normal = $true }; '404' = @{ saved = 'answer' } }; Rules = @(
            @{ When = @('query.page = 2', 'header.X-Role = admin'); Status = 200; Response = @{ page = '{{page}}'; id = '{{id}}' } }
            @{ When = 'query.page > 9'; Status = 404 }
            @{ When = 'path.id = 13'; Status = 403 }
            @{ When = "header.X-Slow exists"; Status = 204; DelaySeconds = 0.6 }) }
          @{ Method = 'POST'; Path = 'items'; Protected = $false; Request = @{ title = 'x' }; Rules = @(
            @{ When = 'body.user.tags.1 contains VIP'; Status = 201; Response = @{ vip = '{{user.name}}' } }
            @{ When = "body.price != 5`nbody.price exists"; Status = 409; Response = '{"message":"price"}' }
            @{ When = 'body.title missing'; Status = 400 }) }) } | ConvertTo-Json -Depth 9))
    $procs += Start-Server '--project' "$dir/project.json" "$dir/p18013.log" "$dir/p18013.err"
    # Scenarios: three ready ones, and one with every kind of event
    Start-Auth jwt_refresh 18015 @{ Scenario = 'refresh_fails' }
    Start-Auth jwt_refresh 18016 @{ Scenario = 'parallel' }
    Start-Auth jwt_refresh 18017 @{ Scenario = 'refresh_offline' }
    Start-Auth jwt_refresh 18018 @{ Scenario = @(@{ On = 'login'; Do = 'answer'; Status = 500 }, @{ On = 'GET /a/{x}'; Do = 'answer'; Status = 418; Response = @{ tea = $true } }, @{ Do = 'delay'; Seconds = 0.8 }, @{ Do = 'timeout'; Seconds = 0.7 }, @{ Do = 'disconnect'; Times = 2 }) }
    # Data that requests change, with roles. The build for .NET 10 keeps it in a file.
    $sqlite = $null -ne (Get-Item "$(Split-Path $Exe)/FlutterDevToolkit.Core.dll" -ErrorAction SilentlyContinue)
    $shop = @{ Version = 1; Servers = @(@{ Kind = 'jwt_refresh'; Port = 18019 }); DefaultRoles = @('viewer'); Roles = @{ admin = @('*'); editor = @('products:*', 'notes:read'); viewer = @('products:read') }
        Users = @(@{ Login = 'admin@example.com'; Password = 'admin-pass'; Roles = @('admin'); Values = @{ name = 'Adam' } }, @{ Login = 'editor@example.com'; Password = 'editor-pass'; Roles = @('editor') })
        Collections = @(
            @{ Path = 'products'; Request = @{ title = 'x'; price = 1.5 }; Seed = @(@{ id = 1; title = 'Pen'; price = 2.5; tags = @('blue', 'small') }, @{ id = 2; title = 'Book'; price = 12; tags = @('paper') }, @{ id = 5; title = 'apple'; price = 1; tags = @() }) }
            @{ Path = 'products/groups'; Protected = $false; Wrap = ''; WrapItem = ''; IdField = 'key'; Seed = @([ordered]@{ key = 'a'; name = 'A' }) }
            @{ Path = 'logs'; Protected = $false; Cursor = 'after'; Next = 'meta.next'; Seed = @(1..5 | ForEach-Object { @{ id = $_; text = "Line $_" } }) }
            @{ Path = 'notes' })
        Live = @(@{ Path = 'events'; Changes = 'products'; Chat = $true; Messages = @(@{ Event = 'hello'; Data = @{ n = 1 } }) })
        Apis = @(@{ Method = 'GET'; Path = 'report'; Permission = 'reports:read'; Responses = @{ '200' = @{ ok = $true } } }, @{ Method = 'DELETE'; Path = 'products/5'; Status = 500; Responses = @{ '500' = @{ message = 'own route' } } }) }
    if ($sqlite) { $shop.DataFile = 'shop data/shop.db' }
    [IO.File]::WriteAllText("$dir/shop.json", ($shop | ConvertTo-Json -Depth 9))
    $shopServer = Start-Server '--project' "$dir/shop.json" "$dir/s18019.log" "$dir/s18019.err"; $procs += $shopServer
    foreach ($port in 18001..18010 + 18012..18019) {
        for ($i = 0; $i -lt 50; $i++) { try { (New-Object Net.Sockets.TcpClient('127.0.0.1', $port)).Close(); break } catch { Start-Sleep -Milliseconds 100 } }
    }
    $dead = @($procs | Where-Object HasExited)
    if ($dead) { "FAIL  $($dead.Count) servers did not start: " + (Get-Content "$dir/*.err" -TotalCount 3 | Select-Object -First 3); exit 1 }
    $login = '{"email":"user@example.com","password":"secret123"}'

    $a = (Send 18001 POST auth/login $login).Json; $t0 = Get-Date; $age = [Diagnostics.Stopwatch]::StartNew()
    Check 'jwt_refresh login keeps the shape' (($a.PSObject.Properties.Name -join ',') -eq 'access_token,refresh_token,expires_in,user' -and $a.expires_in -eq 2 -and $a.access_token.Split('.').Count -eq 3)
    Check 'profile' ((Send 18001 GET me $null (Bearer $a.access_token)).Json.email -eq 'user@example.com')
    Check 'any other path is protected' ((Send 18001 GET orders/5 $null (Bearer $a.access_token)).Status -eq 200 -and (Send 18001 GET orders/5).Status -eq 401)
    Check 'emulator host name' ((Send 18001 GET me $null ((Bearer $a.access_token) + @{ Host = '10.0.2.2:18001' })).Status -eq 200)
    Check 'wrong password' ((Send 18001 POST auth/login '{"email":"user@example.com","password":"no"}').Status -eq 401)
    $r = Send 18001 POST auth/login '{"email":5}'
    Check 'missing and wrong fields' ($r.Status -eq 422 -and $r.Json.errors.password -and $r.Json.errors.email)
    Check 'broken JSON' ((Send 18001 POST auth/login '{oops').Status -eq 400)
    Check 'GET on login' ((Send 18001 GET auth/login).Status -eq 405)
    $r = Send 18001 OPTIONS auth/login $null @{ Origin = 'http://localhost:5555'; 'Access-Control-Request-Headers' = 'content-type,authorization' }
    Check 'CORS preflight' ($r.Status -eq 204 -and $r.Headers['Access-Control-Allow-Origin'] -eq 'http://localhost:5555' -and $r.Headers['Access-Control-Allow-Headers'] -match 'authorization')
    $n = (Send 18001 POST auth/register '{"name":"Sara","email":"sara@example.com","password":"p1","password_confirmation":"p1"}')
    Check 'register signs in with own data' ($n.Status -eq 201 -and $n.Json.user.name -eq 'Sara' -and $n.Json.user.id -eq 1001 -and $n.Json.access_token -and $n.Text -notmatch '"p1"')
    Check 'register twice' ((Send 18001 POST auth/register '{"email":"SARA@example.com","password":"p1"}').Status -eq 422)
    Check 'register confirmation' ((Send 18001 POST auth/register '{"email":"b@b.c","password":"p1","password_confirmation":"p2"}').Status -eq 422)
    Check 'new account can sign in' ((Send 18001 POST auth/login '{"email":"sara@example.com","password":"p1"}').Status -eq 200)
    # Not from the clock: it can be set back while the test runs, and then the wait never ends.
    $wait = 2100 - $age.ElapsedMilliseconds; if ($wait -gt 0) { [Threading.Thread]::Sleep($wait) }
    $moved = ((Get-Date) - $t0).TotalMilliseconds - $age.ElapsedMilliseconds; if ([Math]::Abs($moved) -gt 200) { "      the clock of this computer moved by $([int]$moved) ms" }
    $r = Send 18001 GET me $null (Bearer $a.access_token)
    Check 'token expires' ($r.Status -eq 401 -and $r.Json.message -eq 'Token expired')
    $b = (Send 18001 POST auth/refresh "{`"refresh_token`":`"$($a.refresh_token)`"}").Json
    Check 'refresh rotates' ($b.access_token -ne $a.access_token -and $b.refresh_token -ne $a.refresh_token -and (Send 18001 GET me $null (Bearer $b.access_token)).Status -eq 200)
    Check 'refresh reuse ends the session' ((Send 18001 POST auth/refresh "{`"refresh_token`":`"$($a.refresh_token)`"}").Status -eq 401 -and (Send 18001 GET me $null (Bearer $b.access_token)).Status -eq 401)

    $a = (Send 18002 POST auth/login $login).Json
    Check 'jwt has no refresh route' ($a.token -and (Send 18002 POST auth/refresh '{}').Status -eq 401)
    $a = (Send 18003 POST auth/login $login).Json
    Check 'permanent works until sign-out' ((Send 18003 GET me $null (Bearer $a.token)).Status -eq 200 -and (Send 18003 POST auth/logout $null (Bearer $a.token)).Status -eq 200 -and (Send 18003 GET me $null (Bearer $a.token)).Status -eq 401)

    $form = 'application/x-www-form-urlencoded'
    $a = (Send 18004 POST oauth/token 'grant_type=password&username=user%40example.com&password=secret123' @{} $form).Json
    Check 'oauth2 form login' ($a.token_type -eq 'bearer' -and (Send 18004 GET me $null (Bearer $a.access_token)).Json.username -eq 'user@example.com')
    Check 'oauth2 refresh on the same path' ((Send 18004 POST oauth/token "grant_type=refresh_token&refresh_token=$($a.refresh_token)" @{} $form).Json.access_token)
    Check 'oauth2 checks grant_type' ((Send 18004 POST oauth/token 'grant_type=x&username=user%40example.com&password=secret123' @{} $form).Status -eq 422)

    $code = '{"phone":"+9647711111111","code":"123456"}'
    Check 'otp needs a code request' ((Send 18005 POST auth/verify-code $code).Status -eq 401)
    Check 'otp sends' ((Send 18005 POST auth/send-code '{"phone":"+9647711111111"}').Status -eq 200)
    Check 'otp wrong code' ((Send 18005 POST auth/verify-code $code.Replace('123456', '000000')).Status -eq 401)
    $a = (Send 18005 POST auth/verify-code $code).Json
    Check 'otp signs in' ($a.user.phone -eq '+9647711111111' -and (Send 18005 GET me $null (Bearer $a.access_token)).Status -eq 200)
    Check 'otp code works once' ((Send 18005 POST auth/verify-code $code).Status -eq 401)

    $r = Send 18006 POST auth/login $login; $cookie = @{ Cookie = 'a=b; ' + $r.Headers['Set-Cookie'].Split(';')[0] }
    Check 'session cookie' ($r.Headers['Set-Cookie'] -match 'HttpOnly' -and (Send 18006 GET me $null $cookie).Status -eq 200 -and (Send 18006 GET me).Status -eq 401)
    Check 'session sign-out' ((Send 18006 POST auth/logout $null $cookie).Status -eq 200 -and (Send 18006 GET me $null $cookie).Status -eq 401)
    $a = (Send 18007 POST auth/login $login).Json
    Check 'api key header' ((Send 18007 GET me $null @{ 'X-API-Key' = $a.api_key }).Status -eq 200 -and (Send 18007 GET me $null (Bearer $a.api_key)).Status -eq 401)
    $basic = @{ Authorization = 'Basic ' + [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes('user@example.com:secret123')) }
    Check 'basic' ((Send 18008 GET me $null $basic).Status -eq 200 -and (Send 18008 GET me $null @{ Authorization = 'Basic eDp5' }).Status -eq 401 -and (Send 18008 POST auth/login $login).Json.user.id -eq 1)

    $a = (Send 18009 POST api/v1/signin '{"user":{"mobile":"0770"},"pin":1234,"device":"mobile"}').Json
    Check 'custom shape' ($a.status -eq $true -and $a.data.tokens.access.token.Length -gt 20 -and $a.data.tokens.refresh.token.Length -gt 20 -and $a.data.profile.mobile -eq '0770')
    Check 'custom refresh' ((Send 18009 POST auth/refresh "{`"r`":`"$($a.data.tokens.refresh.token)`"}").Json.data.tokens.access.token)
    $r = Send 18009 POST auth/register '{"user":{"mobile":"0888"},"pin":9}'
    Check 'register without token' ($r.Status -eq 201 -and $r.Text -eq '{"message":"created"}')
    $a = (Send 18010 POST auth/login $login).Json; $b = (Send 18010 POST auth/refresh '{}' (Bearer $a.token)).Json
    Check 'refresh with the access token' ($b.token -and (Send 18010 GET me $null (Bearer $b.token)).Status -eq 200 -and (Send 18010 GET me $null (Bearer $a.token)).Status -eq 401)

    # Routes of the user
    $a = Bearer (Send 18012 POST auth/login $login).Json.access_token
    Check 'custom answer is sent unchanged' ((Send 18012 GET products $null $a).Text -eq '{"data":[{"id":1,"price":10.0,"name":"قلم"}]}')
    Check 'custom route is protected' ((Send 18012 GET products).Status -eq 401)
    Check 'custom route without sign-in' ((Send 18012 GET news).Status -eq 200 -and $last.Text.StartsWith('['))
    $r = Send 18012 POST products '{"title":"Pen","price":3}' $a
    Check 'custom status and inserted values' ($r.Status -eq 201 -and $r.Json.title -eq 'Pen' -and $r.Json.price -eq 3 -and $r.Json.note -eq 'Pen saved')
    $r = Send 18012 POST products '{"price":"x"}' $a
    Check 'custom request is checked' ($r.Status -eq 422 -and $r.Json.errors.title -and $r.Json.errors.price)
    $r = Send 18012 GET 'products/7?page=2' $null $a
    Check 'path and query values' ($r.Json.id -eq 7 -and ($r.Json.id -is [int] -or $r.Json.id -is [long]) -and $r.Json.page -eq 2)
    Check 'fixed path wins over a variable' ((Send 18012 GET products/new $null $a).Json.fixed)
    Check 'wrong method on a custom route' ((Send 18012 PUT products '{}' $a).Status -eq 405)
    Check 'chosen error is sent for every request' ((Send 18012 POST broken '' $a).Status -eq 503 -and $last.Json.message -eq 'down')
    Check 'no content' ((Send 18012 DELETE products/3 $null $a).Status -eq 204 -and $last.Text -eq '')
    Check 'auth route with another method' ((Send 18012 PUT me '{"name":"N"}' $a).Json.name -eq 'N' -and (Send 18012 GET me $null $a).Json.email)
    $form = New-Object Net.Http.MultipartFormDataContent; $form.Add((New-Object Net.Http.StringContent 'صورة'), '"title"'); $form.Add((New-Object Net.Http.ByteArrayContent (, [byte[]](0, 13, 10, 255))), '"file"', 'a.png')
    $r = $client.PostAsync('http://127.0.0.1:18012/upload', $form).Result.Content.ReadAsStringAsync().Result
    Check "multipart upload $r" ($r -eq '{"title":"صورة","file":"a.png"}')
    $clock = [Diagnostics.Stopwatch]::StartNew(); $slow = $client.GetAsync('http://127.0.0.1:18012/slow'); $ok = (Send 18012 GET news).Status -eq 200 -and $clock.ElapsedMilliseconds -lt 700
    Check 'delay holds only its own answer' ($ok -and [int]$slow.Result.StatusCode -eq 200 -and $clock.ElapsedMilliseconds -ge 950)
    $api = (Send 18012 GET openapi.json).Json
    Check 'custom routes in the docs' ($api.paths.'/products'.get -and $api.paths.'/products'.post.responses.'201' -and $api.paths.'/products'.post.requestBody -and $api.paths.'/products/{id}'.get.parameters.Count -eq 2 -and $api.paths.'/me'.get -and $api.paths.'/me'.put)

    # Answers that depend on the request
    Check 'no rule fits' ((Send 18013 GET 'items/7?page=2').Json.normal)
    $r = Send 18013 GET 'items/7?page=2' $null @{ 'X-Role' = 'admin' }
    Check 'all conditions of a rule' ($r.Status -eq 200 -and $r.Json.page -eq 2 -and $r.Json.id -eq 7)
    Check 'numbers are compared, and the saved answer is used' ((Send 18013 GET 'items/7?page=10').Status -eq 404 -and $last.Json.saved -eq 'answer')
    Check 'a value of the path' ((Send 18013 GET 'items/13').Status -eq 403 -and $last.Json.message)
    $clock = [Diagnostics.Stopwatch]::StartNew(); Check 'a rule with a delay' ((Send 18013 GET 'items/1' $null @{ 'X-Slow' = '1' }).Status -eq 204 -and $clock.ElapsedMilliseconds -ge 550)
    $r = Send 18013 POST items '{"user":{"name":"Sara","tags":["a","vip-1"]}}'
    Check 'nested values and lists' ($r.Status -eq 201 -and $r.Json.vip -eq 'Sara')
    Check 'not equal' ((Send 18013 POST items '{"title":"a","price":6}').Status -eq 409 -and (Send 18013 POST items '{"title":"a","price":5.0}').Status -eq 200)
    Check 'missing' ((Send 18013 POST items '{}').Status -eq 400)
    Check 'the routes of a project are on all its servers' ((Send 18014 GET items/13).Status -eq 403 -and (Send 18014 GET me $null $basic).Status -eq 200)

    # Scenarios
    # With a plain socket, because the client of .NET sends a request again by itself when the connection breaks.
    function Test-Dropped($port, $path, $token) {
        $s = New-Object Net.Sockets.TcpClient('127.0.0.1', $port); $s.ReceiveTimeout = 20000; $st = $s.GetStream(); $bytes = [Text.Encoding]::ASCII.GetBytes("GET /$path HTTP/1.1`r`nHost: x`r`nAuthorization: Bearer $token`r`n`r`n"); $st.Write($bytes, 0, $bytes.Length)
        try { $st.ReadByte() -eq -1 } catch { $true } finally { $s.Close() }
    }
    $a = (Send 18015 POST auth/login $login).Json
    Check 'scenario: the token ends' ((Send 18015 GET me $null (Bearer $a.access_token)).Status -eq 401)
    Check 'scenario: the refresh fails' ((Send 18015 POST auth/refresh "{`"refresh_token`":`"$($a.refresh_token)`"}").Status -eq 401)
    $a = (Send 18015 POST auth/login $login).Json; Check 'scenario: then everything works again' ((Send 18015 GET me $null (Bearer $a.access_token)).Status -eq 200)
    $a = (Send 18016 POST auth/login $login).Json
    $all = foreach ($i in 1..3) { $m = New-Object Net.Http.HttpRequestMessage([Net.Http.HttpMethod]::Get, "http://127.0.0.1:18016/orders/$i"); [void]$m.Headers.TryAddWithoutValidation('Authorization', "Bearer $($a.access_token)"); $client.SendAsync($m) }
    Check 'scenario: parallel requests get 401 together' (@($all | Where-Object { [int]$_.Result.StatusCode -eq 401 }).Count -eq 3)
    $b = (Send 18016 POST auth/refresh "{`"refresh_token`":`"$($a.refresh_token)`"}").Json; [void](Send 18016 POST auth/refresh "{`"refresh_token`":`"$($b.refresh_token)`"}")
    $s = New-Object IO.StreamReader((New-Object IO.FileStream("$dir/jwt_refresh18016.log", 'Open', 'Read', 'ReadWrite'))); $text = $s.ReadToEnd(); $s.Close()
    Check 'scenario: more than one refresh is reported' ($text -match 'وعددها 2')
    $a = (Send 18017 POST auth/login $login).Json; $first = (Send 18017 GET me $null (Bearer $a.access_token)).Status; $dropped = $false
    try { [void](Send 18017 POST auth/refresh "{`"refresh_token`":`"$($a.refresh_token)`"}") } catch { $dropped = $true }
    Check 'scenario: the connection breaks during the refresh, and the refresh token still works' ($first -eq 401 -and $dropped -and (Send 18017 POST auth/refresh "{`"refresh_token`":`"$($a.refresh_token)`"}").Status -eq 200)
    Check 'scenario: an answer for the sign-in only' ((Send 18018 GET other).Status -eq 401 -and (Send 18018 POST auth/login $login).Status -eq 500); $a = (Send 18018 POST auth/login $login).Json; $t = Bearer $a.access_token
    Check 'scenario: a step waits for its route' ((Send 18018 GET b $null $t).Status -eq 200 -and (Send 18018 GET a/1 $null $t).Status -eq 418 -and $last.Json.tea)
    $clock = [Diagnostics.Stopwatch]::StartNew(); Check 'scenario: delay' ((Send 18018 GET b $null $t).Status -eq 200 -and $clock.ElapsedMilliseconds -ge 750)
    $clock.Restart(); Check 'scenario: timeout without an answer' ((Test-Dropped 18018 b $a.access_token) -and $clock.ElapsedMilliseconds -ge 650)
    Check 'scenario: two broken connections, then normal' ((Test-Dropped 18018 b $a.access_token) -and (Test-Dropped 18018 b $a.access_token) -and (Send 18018 GET b $null $t).Status -eq 200)

    # Data that requests change
    $v = Bearer (Send 18019 POST auth/login $login).Json.access_token; $a = Bearer (Send 18019 POST auth/login '{"email":"admin@example.com","password":"admin-pass"}').Json.access_token; $e = Bearer (Send 18019 POST auth/login '{"email":"editor@example.com","password":"editor-pass"}').Json.access_token
    $r = (Send 18019 GET products $null $v).Json; Check 'data: the first items' ($r.total -eq 3 -and $r.data[0].title -eq 'Pen' -and $r.data[1].price -eq 12)
    $r = Send 18019 POST products '{"title":"Lamp","price":30.5,"color":"red"}' $e
    Check 'data: a new item gets the next id' ($r.Status -eq 201 -and $r.Json.data.id -eq 6 -and $r.Headers.Location -eq '/products/6' -and (Send 18019 GET products/6 $null $v).Json.data.color -eq 'red')
    Check 'data: required fields and types' ((Send 18019 POST products '{"title":"x"}' $e).Status -eq 422 -and $last.Json.errors.price -and (Send 18019 PATCH products/6 '{"price":"much"}' $e).Status -eq 422)
    Check 'data: PATCH keeps other fields' ((Send 18019 PATCH products/6 '{"price":31,"id":99}' $e).Json.data.price -eq 31 -and $last.Json.data.color -eq 'red' -and $last.Json.data.id -eq 6)
    Check 'data: PUT replaces the item' ((Send 18019 PUT products/6 '{"title":"Lamp 2","price":5}' $e).Status -eq 200 -and -not (Send 18019 GET products/6 $null $v).Json.data.color)
    Check 'data: an id twice, a wrong id and a wrong method' ((Send 18019 POST products '{"id":2,"title":"x","price":1.5}' $e).Status -eq 409 -and (Send 18019 GET products/77 $null $v).Status -eq 404 -and (Send 18019 DELETE products $null $a).Status -eq 405)
    function Titles($query) { @((Send 18019 GET "products?$query" $null $v).Json.data | ForEach-Object title) -join ',' }
    Check 'data: filter' ((Titles 'title=pen') -eq 'Pen' -and (Titles 'price_gte=5') -eq 'Book,Lamp 2' -and (Titles 'price_lt=2') -eq 'apple' -and (Titles 'tags=paper') -eq 'Book' -and (Titles 'id=1,5') -eq 'Pen,apple' -and (Titles 'title_like=PE') -eq 'Pen')
    Check 'data: search and sort' ((Titles 'q=blue') -eq 'Pen' -and (Titles 'sort=title') -eq 'apple,Book,Lamp 2,Pen' -and (Titles 'sort=-price') -eq 'Book,Lamp 2,Pen,apple' -and (Titles 'sort=price&order=desc') -eq 'Book,Lamp 2,Pen,apple')
    $r = (Send 18019 GET 'products?page=2&limit=3&sort=title' $null $v).Json; Check 'data: pages' ($r.data.Count -eq 1 -and $r.data[0].title -eq 'Pen' -and $r.total -eq 4 -and $r.pages -eq 2 -and (Send 18019 GET 'products?page=0' $null $v).Status -eq 422)
    $r = Send 18019 GET products/groups; Check 'data: a bare list, without sign-in, with text ids' ($r.Text -eq '[{"key":"a","name":"A"}]' -and $r.Headers['X-Total-Count'] -eq '1' -and (Send 18019 POST products/groups '{"name":"B"}').Json.key.Length -gt 30)
    $r = (Send 18019 GET 'logs?limit=2').Json; Check 'data: a cursor' ($r.data.Count -eq 2 -and $r.meta.next -eq '2' -and (Send 18019 GET 'logs?limit=2&after=2').Json.data[0].id -eq 3 -and $last.Json.meta.next -eq '4')
    $r = (Send 18019 GET 'logs?limit=2&after=4').Json; Check 'data: the last part and a wrong cursor' ($r.data.Count -eq 1 -and $null -eq $r.meta.next -and (Send 18019 GET 'logs?after=x').Status -eq 400)
    Check 'data: an own route wins' ((Send 18019 DELETE products/5 $null $a).Status -eq 500)
    Check 'data: DELETE' ((Send 18019 DELETE products/6 $null $e).Status -eq 204 -and (Send 18019 GET products/6 $null $v).Status -eq 404 -and (Send 18019 POST products '{"title":"New","price":1.5}' $e).Json.data.id -eq 7)

    # Roles
    Check 'roles: a viewer reads only' ((Send 18019 POST products '{"title":"x","price":1.5}' $v).Status -eq 403 -and $last.Json.message -match 'products:create' -and (Send 18019 DELETE products/1 $null $v).Status -eq 403)
    Check 'roles: another list and an own route' ((Send 18019 GET notes $null $e).Status -eq 200 -and (Send 18019 POST notes '{"t":1}' $e).Status -eq 403 -and (Send 18019 GET report $null $e).Status -eq 403 -and (Send 18019 GET report $null $a).Json.ok)
    $r = (Send 18019 GET me $null $e).Json; Check 'roles: in the profile and in the token' ($r.roles -contains 'editor' -and $r.permissions -contains 'products:*' -and (Send 18019 GET me $null $a).Json.name -eq 'Adam' -and [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($e.Authorization.Split('.')[1].Replace('-', '+').Replace('_', '/').PadRight([Math]::Ceiling($e.Authorization.Split('.')[1].Length / 4) * 4, '='))) -match '"roles":\["editor"\]')
    $r = Send 18019 POST auth/register '{"email":"new@example.com","password":"new-pass-1"}'; Check 'roles: a new account' ((Send 18019 GET me $null (Bearer $r.Json.access_token)).Json.roles -contains 'viewer' -and (Send 18019 GET products $null (Bearer $r.Json.access_token)).Status -eq 200)
    $r = (Send 18019 GET openapi.json).Json; Check 'data: in the docs' ($r.paths.'/products'.post.requestBody -and $r.paths.'/products/{id}'.patch -and $r.paths.'/products/{id}'.delete)
    if ($sqlite) {
        Stop-Process -Id $shopServer.Id; [void]$shopServer.WaitForExit(3000); $procs = @($procs | Where-Object { $_.Id -ne $shopServer.Id })
        $shopServer = Start-Server '--project' "$dir/shop.json" "$dir/t18019.log" "$dir/t18019.err"; $procs += $shopServer
        for ($i = 0; $i -lt 50; $i++) { try { (New-Object Net.Sockets.TcpClient('127.0.0.1', 18019)).Close(); break } catch { Start-Sleep -Milliseconds 100 } }
        $a = Bearer (Send 18019 POST auth/login '{"email":"admin@example.com","password":"admin-pass"}').Json.access_token; $v = $a
        Check 'data: still there after a restart' ((Titles 'sort=id') -eq 'Pen,Book,apple,New' -and (Test-Path "$dir/shop data/shop.db") -and (Send 18019 POST products '{"title":"y","price":1.5}' $a).Json.data.id -eq 8)
    }
    # Connections that stay open: a WebSocket, and Server-Sent Events read line by line
    function Hear($s) { $b = New-Object 'ArraySegment[byte]' -ArgumentList @(,(New-Object byte[] 4000)); $t = $s.ReceiveAsync($b, [Threading.CancellationToken]::None); if (-not $t.Wait(8000)) { return 'nothing' }; [Text.Encoding]::UTF8.GetString($b.Array, 0, $t.Result.Count) }
    $ws = New-Object Net.WebSockets.ClientWebSocket; $token = $a.Authorization.Substring(7); [void]$ws.ConnectAsync("ws://127.0.0.1:18019/events?access_token=$token", [Threading.CancellationToken]::None).Wait(8000)
    $m = New-Object Net.Http.HttpRequestMessage 'GET', 'http://127.0.0.1:18019/events'; [void]$m.Headers.TryAddWithoutValidation('Authorization', $a.Authorization)
    $sse = $client.SendAsync($m, [Net.Http.HttpCompletionOption]::ResponseHeadersRead).Result; $lines = New-Object IO.StreamReader($sse.Content.ReadAsStreamAsync().Result)
    Check 'live: the first message' ((Hear $ws) -eq '{"event":"hello","data":{"n":1}}' -and $sse.Content.Headers.ContentType.MediaType -eq 'text/event-stream' -and $lines.ReadLine() -eq 'event: hello' -and $lines.ReadLine() -eq 'data: {"n":1}' -and $lines.ReadLine() -eq '')
    [void](Send 18019 PATCH products/1 '{"title":"Pen 2"}' $a); Check 'live: a change of the data' ((Hear $ws) -match 'products.updated.*Pen 2' -and $lines.ReadLine() -match '^id: \d+$' -and $lines.ReadLine() -eq 'event: products.updated' -and $lines.ReadLine() -match '^data: .*Pen 2'); [void]$lines.ReadLine()
    Check 'live: a message from outside' ((Send 18019 POST _test/push '{"path":"events","event":"order","data":{"id":7}}').Json.clients -eq 2 -and (Hear $ws) -eq '{"event":"order","data":{"id":7}}')
    [void]$ws.SendAsync((New-Object 'ArraySegment[byte]' -ArgumentList @(,[Text.Encoding]::UTF8.GetBytes('hi all'))), 'Text', $true, [Threading.CancellationToken]::None).Wait(8000); Check 'live: chat' ((Hear $ws) -eq 'hi all')
    Check 'live: the token is needed' ((Send 18019 GET events).Status -eq 401 -and (Send 18019 POST events '{}' $a).Status -eq 405)
    [void]$ws.CloseAsync('NormalClosure', '', [Threading.CancellationToken]::None).Wait(8000); Check 'live: closing' ($ws.State -eq 'Closed'); $lines.Dispose()
    # Authorization Code with PKCE, as the browser and then the app would do it
    $verifier = 'a' * 43; $challenge = [Convert]::ToBase64String([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::ASCII.GetBytes($verifier))).TrimEnd('=').Replace('+', '-').Replace('/', '_')
    $go = "authorize?response_type=code&client_id=app&redirect_uri=com.example.app%3A%2Fcallback&scope=openid&state=s1&nonce=n1&code_challenge=$challenge&code_challenge_method=S256&prompt=none&login_hint=user%40example.com"
    function Get-Code { [regex]::Match((Send 18004 GET $go).Headers.Location, 'code=([^&]+)').Groups[1].Value }
    function Use-Code($code, $v) { Send 18004 POST oauth/token "grant_type=authorization_code&code=$code&redirect_uri=com.example.app%3A%2Fcallback&client_id=app&code_verifier=$v" @{} 'application/x-www-form-urlencoded' }
    $code = Get-Code; $r = Use-Code $code $verifier; Check 'PKCE: the code gives tokens' ($r.Status -eq 200 -and $r.Json.id_token.Split('.').Count -eq 3 -and (Send 18004 GET userinfo $null (Bearer $r.Json.access_token)).Json.email -eq 'user@example.com')
    Check 'PKCE: a code works once, and a wrong verifier never' ((Use-Code $code $verifier).Status -eq 400 -and (Use-Code (Get-Code) ('b' * 43)).Status -eq 400)
    Check 'data: reset' ((Send 18019 POST _test/reset).Status -eq 204 -and (Send 18019 GET products $null $a).Json.total -eq 3 -and (Send 18019 POST products '{"title":"z","price":1.5}' $a).Json.data.id -eq 6)

    # Docs pages: public, HTML, and an OpenAPI file whose sign-in example really works
    foreach ($port in 18001..18010) {
        $api = (Send $port GET openapi.json).Json; $good = $script:last.Status -eq 200 -and $api.openapi -eq '3.0.3' -and $api.servers[0].url -eq "http://127.0.0.1:$port"
        foreach ($page in 'swagger', 'scalar') {
            $r = $client.GetAsync("http://127.0.0.1:$port/$page").Result
            $good = $good -and [int]$r.StatusCode -eq 200 -and "$($r.Content.Headers.ContentType)" -match 'text/html' -and $r.Content.ReadAsStringAsync().Result -match 'integrity="sha384-'
        }
        foreach ($p in $api.paths.PSObject.Properties) {
            $op = $p.Value.post; if (-not $op -or -not $op.requestBody) { continue }
            $json = $op.requestBody.content.'application/json'
            if (-not $json) { continue }
            # The code must be asked for before the OTP sign-in, and its route comes first in the file.
            if ($op.summary -match 'تحديث') { continue }
            $good = $good -and (Send $port POST $p.Name.Trim('/') ($json.example | ConvertTo-Json -Depth 9)).Status -in 200, 201
        }
        Check "docs $port" $good
    }
    $api = (Send 18004 GET openapi.json).Json
    Check 'oauth2 docs' ($api.components.securitySchemes.oauth2.flows.password.tokenUrl -eq 'http://127.0.0.1:18004/oauth/token' -and $api.paths.'/oauth/token'.post.requestBody.content.'application/x-www-form-urlencoded')
    Check 'docs show the settings' ((Send 18007 GET openapi.json).Json.components.securitySchemes.apiKey.name -eq 'X-API-Key' -and (Send 18009 GET openapi.json).Json.paths.'/api/v1/signin'.post.requestBody.content.'application/json'.example.device -eq 'mobile')
    Check 'POST on a docs page is a normal route' ((Send 18001 POST swagger '{}').Status -eq 401)

    # Raw socket: chunked body, garbage, and many clients at once
    $s = New-Object Net.Sockets.TcpClient('127.0.0.1', 18003); $s.ReceiveTimeout = 20000; $st = $s.GetStream()
    $raw = "POST /auth/login HTTP/1.1`r`nHost: x`r`nContent-Type: application/json`r`nTransfer-Encoding: chunked`r`n`r`n" + ('{0:x}' -f 10) + "`r`n" + $login.Substring(0, 10) + "`r`n" + ('{0:x}' -f ($login.Length - 10)) + "`r`n" + $login.Substring(10) + "`r`n0`r`n`r`n"
    $bytes = [Text.Encoding]::ASCII.GetBytes($raw); $st.Write($bytes, 0, $bytes.Length)
    Check 'chunked body' ((New-Object IO.StreamReader($st)).ReadToEnd().StartsWith('HTTP/1.1 200')); $s.Close()
    $s = New-Object Net.Sockets.TcpClient('127.0.0.1', 18003); $s.ReceiveTimeout = 20000; $st = $s.GetStream(); $bytes = [Text.Encoding]::ASCII.GetBytes("garbage`r`n`r`n"); $st.Write($bytes, 0, $bytes.Length); $s.Close()
    $all = 1..100 | ForEach-Object { $client.PostAsync('http://127.0.0.1:18003/auth/login', (New-Object Net.Http.StringContent($login, [Text.Encoding]::UTF8, 'application/json'))) }
    Check '100 parallel sign-ins' (@($all | Where-Object { [int]$_.Result.StatusCode -eq 200 }).Count -eq 100)
    Check 'all servers still run' (@($procs | Where-Object { $_.HasExited }).Count -eq 0)

    # Every request of this whole test was saved. No token, password, code or cookie may be in the files.
    $saved = @{}; foreach ($f in Get-ChildItem $dir -Filter *.jsonl) {
        $s = New-Object IO.StreamReader((New-Object IO.FileStream($f.FullName, 'Open', 'Read', 'ReadWrite'))); $saved[($f.Name -replace '\D*(\d+)\.log\.jsonl$', '$1')] = $s.ReadToEnd(); $s.Close()
    }
    $everything = $saved.Values -join "`n"; foreach ($x in 'secret123', 'admin-pass', 'editor-pass', 'new-pass-1') { [void]$secrets.Add($x) }; [void]$secrets.Add('secret%31'); [void]$secrets.Add([Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes('user@example.com:secret123')))
    $leaks = @($secrets | Where-Object { $everything.Contains($_) })
    Check "no secret in the saved requests ($($secrets.Count) known ones)" ($secrets.Count -gt 40 -and -not $leaks -and -not $saved['18005'].Contains('"123456"') -and -not $saved['18009'].Contains('1234'))
    $rows = @($saved['18012'].Trim().Split("`n") | ForEach-Object { $_ | ConvertFrom-Json }); $pen = $rows | Where-Object { $_.method -eq 'POST' -and $_.path -eq '/products' -and $_.status -eq 201 }
    Check 'requests are saved with bodies, headers and time' ($pen.requestBody -match '"Pen"' -and $pen.responseBody -match 'Pen saved' -and $pen.requestHeaders.Authorization -match '^Bearer ' -and $pen.server -eq 'jwt_refresh')
    Check 'the time includes the delay' (($rows | Where-Object path -eq '/slow').milliseconds -ge 950)
    Check 'query values and uploads are saved' (($rows | Where-Object path -eq '/products/7').query -eq 'page=2' -and ($rows | Where-Object path -eq '/upload').requestBody -match 'a\.png')
    Check 'the docs pages are left out' (-not ($rows | Where-Object path -match 'swagger|openapi'))

    # Bad settings must stop with a message
    $bad = @{ 'an unknown role' = @{ Roles = @{ a = @('*') }; DefaultRoles = @('b') }; 'items that are no list' = @{ Collections = @(@{ Path = 'x'; Seed = @{ a = 1 } }) }; 'a collection on the sign-in' = @{ Collections = @(@{ Path = 'auth' }) }; 'a condition that nobody understands' = @{ Apis = @(@{ Path = 'x'; Rules = @(@{ When = 'page is 2' }) }) }; 'an unknown scenario' = @{ Scenario = 'nothing' }; 'a refresh scenario without a refresh' = @{ Scenario = 'refresh_fails' }; 'an unknown key in a route' = @{ Apis = @(@{ Path = 'x'; Stats = 200 }) }; 'busy port' = @{ Port = 18003 }; 'no password field' = @{ Request = '{"email":"a"}' }; 'no token in response' = @{ Response = '{"ok":true}' }; 'bad JSON' = @{ Request = '{' }; 'same path twice' = @{ ProfilePath = 'auth/login' }; "custom route on sign-in" = @{ Apis = @(@{ Method = "POST"; Path = "auth/login" }) }; "custom route twice" = @{ Apis = @(@{ Path = "a/{x}" }, @{ Path = "a/:y" }) }; "bad custom answer" = @{ Apis = @(@{ Path = "a"; Responses = @{ "200" = "{" } }) }; "zero token time" = @{ Kind = "jwt"; TokenSeconds = 0 } }
    foreach ($n in $bad.Keys) {
        $f = "$dir/bad.json"; $c = @{ Port = 18011 } + @{}; foreach ($k in $bad[$n].Keys) { $c[$k] = $bad[$n][$k] }
        [IO.File]::WriteAllText($f, ($c | ConvertTo-Json -Depth 9))
        $p = Start-Server $(if ($c.Kind) { $c.Kind } else { "permanent" }) $f "$dir/bad.log" "$dir/bad.err"
        $done = $p.WaitForExit(5000); if (-not $done) { Stop-Process -Id $p.Id; [void]$p.WaitForExit(2000) }
        $e = [IO.File]::ReadAllText("$dir/bad.err")
        Check "rejects $n" ($done -and $e.Length -gt 0 -and $e -notmatch '   at ')
    }
} finally {
    foreach ($p in $procs) { if (-not $p.HasExited) { Stop-Process -Id $p.Id; [void]$p.WaitForExit(2000) } }
    Remove-Item -Recurse -Force $dir
}
if ($script:failed) { "$script:failed FAILED"; exit 1 } else { 'ALL PASSED' }
