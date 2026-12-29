# Clicks through both windows with separate settings. -Part gen, feature or servers.
param([string]$Part, [string]$Work, [string]$Lib = "$PSScriptRoot\..\..\shared\tests\guilib.ps1", [string]$Shots, [string]$Project, [string]$Theme = 'light')
. $Lib
$dist = (Resolve-Path "$PSScriptRoot\..\dist").Path
if (Test-Path $Work) { Remove-Item -Recurse -Force $Work }
New-Item -ItemType Directory -Force "$Work\r\FlutterAuthGen", "$Work\out" | Out-Null
[IO.File]::WriteAllText("$Work\r\FlutterAuthGen\theme.txt", $Theme)
function Find-Dialog([int]$tries = 30) { for ($n = 0; $n -lt $tries; $n++) { $d = $Win.FindFirst($Tree::Children, (New-Object Windows.Automation.PropertyCondition $AE::ControlTypeProperty, ([Windows.Automation.ControlType]::Window))); if ($d) { return $d }; Start-Sleep -Milliseconds 100 } }
function Get-Status([string]$url, $body, $headers = @{}) {
  $q = [Net.WebRequest]::Create($url); $q.Timeout = 4000; foreach ($k in $headers.Keys) { $q.Headers[$k] = $headers[$k] }
  if ($body) { $q.Method = 'POST'; $q.ContentType = 'application/json'; $b = [Text.Encoding]::UTF8.GetBytes($body); $q.ContentLength = $b.Length; $s = $q.GetRequestStream(); $s.Write($b, 0, $b.Length); $s.Close() }
  try { $r = $q.GetResponse() } catch [Net.WebException] { $r = $_.Exception.Response; if (-not $r) { return @{ code = 0 } } }
  $t = (New-Object IO.StreamReader $r.GetResponseStream()).ReadToEnd(); $c = [int]$r.StatusCode; $r.Close(); @{ code = $c; text = $t }
}
$p = Start-App "$dist\$(if ($Part -ne "servers") { "FlutterAuthGen" } else { 'AuthServers' }).exe" @{ APPDATA = "$Work\r" }
try {
  if ($Part -eq 'gen') {
    Set-Text (Find-Id 'ProjectName') 'gui_demo'; Set-Text (Find-Id 'BaseUrl') 'https://api.example.com/'; Set-Text (Find-Id 'OutputDir') "$Work\out"
    Get-Shot "$Shots\gen-$Theme-1.png"
    Invoke-El (Find-Id 'NextButton')
    Set-Text (Find-Id 'SignInResponse') '{"data": {'; Start-Sleep -Milliseconds 150
    Test-That 'broken JSON is noticed' ((Find-Id 'SignInResponseCheck').Current.Name -match 'غير')
    Select-El (Find-Id 'NavCreate'); Start-Sleep -Milliseconds 200
    Test-That 'review explains what is wrong' ((Find-Id 'Status').Current.Name.Length -gt 5) ; "      $((Find-Id 'Status').Current.Name)"
    Select-El (Find-Id 'NavSignIn')
    Set-Text (Find-Id 'SignInResponse') "{`n  `"data`": {`n    `"access_token`": `"eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.abc`",`n    `"refresh_token`": `"r1`",`n    `"user`": { `"id`": 1, `"name`": `"Test`" }`n  }`n}"
    Start-Sleep -Milliseconds 150; Test-That 'valid JSON is noticed' ((Find-Id 'SignInResponseCheck').Current.Name -match 'صالح')
    Get-Shot "$Shots\gen-$Theme-2.png"
    Select-El (Find-Id 'NavSignUp'); Switch-El (Find-Id 'SignUpEnabled'); Start-Sleep -Milliseconds 200
    Set-Text (Find-Id 'SignUpRequest') '{"name": "Test", "email": "a@b.co", "password": "secret"}'; Set-Text (Find-Id 'SignUpResponse') '{"message": "ok"}'
    Get-Shot "$Shots\gen-$Theme-3.png"
    Select-El (Find-Id 'NavToken'); Set-Text (Find-Id 'RefreshPath') 'auth/refresh'; Switch-El (Find-Id 'FixPaths'); Start-Sleep -Milliseconds 200; Switch-El (Find-Id 'FixPaths'); Get-Shot "$Shots\gen-$Theme-4.png"
    Select-El (Find-Id 'NavCreate'); Start-Sleep -Milliseconds 200
    Test-That 'review shows the found token' ((Find-Id 'Summary').Current.Name -match 'data\.access_token') (Find-Id 'Summary').Current.Name
    Invoke-El (Find-Id 'PreviewButton')
    for ($n = 0; $n -lt 50 -and -not (Find-Id 'OpenButton' $Win 1); $n++) { Start-Sleep -Milliseconds 100 }
    $files = @(Get-ChildItem "$Work\out\gui_demo" -Recurse -Filter *.dart)
    Test-That 'preview writes the project code' ($files.Count -gt 20) $files.Count
    Test-That 'sign up and refresh are in the code' (($files.Name -match 'sign_up').Count -gt 0 -and ($files | Select-String 'auth/refresh' -List).Count -gt 0)
    Get-Shot "$Shots\gen-$Theme-5.png"
  } elseif ($Part -eq 'feature') {
    # -Project: a project of this tool. It is changed, so give a copy.
    function Get-Tree { (Get-ChildItem "$Project\lib", "$Project\test" -Recurse -File | Sort-Object FullName | ForEach-Object { $_.FullName + (Get-FileHash $_.FullName).Hash }) -join "`n" }
    function Wait-Done { for ($n = 0; $n -lt 600 -and (Find-Id 'Status').Current.Name -notmatch '^أُضيف|خطأ'; $n++) { Start-Sleep -Milliseconds 100 }; (Find-Id 'Status').Current.Name }
    $start = Get-Tree
    Select-El (Find-Id 'NavFeature'); Set-Text (Find-Id 'FProject') "$Work"; Start-Sleep -Milliseconds 300
    Test-That 'a folder that is no project is explained' ((Find-Id 'FProjectHint').Current.Name -match 'pubspec')
    Set-Text (Find-Id 'FProject') $Project; Start-Sleep -Milliseconds 300
    Test-That 'features are listed' ((Find-Id 'FProjectHint').Current.Name -match 'auth, home')
    Set-Text (Find-Id 'FName') 'products'; Set-Text (Find-Id 'FPath') 'products?page=1'; Set-Text (Find-Id 'FResponse') '{"data": ['
    Invoke-El (Find-Id 'FAdd'); Start-Sleep -Milliseconds 300
    Test-That 'broken JSON changes nothing' ((Get-Tree) -eq $start -and (Find-Id 'Status').Current.Name -match 'JSON')
    Set-Text (Find-Id 'FResponse') "{`n  `"data`": [`n    { `"id`": 1, `"title`": `"Phone`", `"price`": 10.5 }`n  ]`n}"; Start-Sleep -Milliseconds 700
    Test-That 'summary shows the model' ((Find-Id 'FSummary').Current.Name -match 'List<Product>') (Find-Id 'FSummary').Current.Name
    Get-Shot "$Shots\feat-$Theme-1.png"
    Invoke-El (Find-Id 'FAdd'); $m = Wait-Done
    Test-That 'new feature passes flutter analyze and its test' ($m -match 'ناجح') $m
    $first = Get-Tree
    Test-That 'the feature is chosen for the next request' ((Find-Id 'FTargetOld').GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected -and (Find-Id 'FSummary').Current.Name -notmatch 'اختر الميزة')
    Select-El (Find-Id 'FPost'); Set-Text (Find-Id 'FPath') 'products'; Set-Text (Find-Id 'FRequest') '{"title": "Phone", "price": 10.5}'; Start-Sleep -Milliseconds 700
    Test-That 'summary shows the inputs' ((Find-Id 'FSummary').Current.Name -match 'price: double') (Find-Id 'FSummary').Current.Name
    Get-Shot "$Shots\feat-$Theme-2.png"
    Invoke-El (Find-Id 'FAdd'); Start-Sleep -Milliseconds 500; $m = Wait-Done
    Test-That 'request in the feature passes the checks' ($m -match 'ناجح') $m
    (Find-Id 'PageFeature').GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern).SetScrollPercent(-1, 100); Get-Shot "$Shots\feat-$Theme-3.png"
    Invoke-El (Find-Id 'FUndo'); Start-Sleep -Milliseconds 400
    Test-That 'undo gives back every file' ((Get-Tree) -eq $first) (Find-Id 'Status').Current.Name
  } else {
    Get-Shot "$Shots\srv-$Theme-1.png"
    Start-ThreadInvoke (Find-Id 'start_jwt_refresh'); $d = Find-Dialog; Test-That 'setup window opens' $d
    Get-Shot "$Shots\srv-$Theme-2.png" $d
    Set-Text (Find-Id 'Request' $d) '{ broken'; Invoke-El (Find-Id 'StartButton' $d); Start-Sleep -Milliseconds 200
    Test-That 'bad JSON is explained and nothing starts' ((Find-Id 'Error' $d).Current.Name.Length -gt 5)
    Invoke-El (Find-Id 'ResetButton' $d)
    Select-El (Find-Name 'المسارات والإعدادات' $d); Start-Sleep -Milliseconds 200; Get-Shot "$Shots\srv-$Theme-3.png" $d
    $port = Get-Random -Minimum 21000 -Maximum 29000; Set-Text (Find-Id 'Port' $d) "$port"; Invoke-El (Find-Id 'StartButton' $d); Start-Sleep -Milliseconds 500
    $u = "http://localhost:$port"
    $r = Get-Status "$u/auth/login" '{"email":"user@example.com","password":"secret123"}'
    Test-That 'login works' ($r.code -eq 200) $r.code
    $h = @{ Authorization = 'Bearer ' + [regex]::Match($r.text, '"access_token"\s*:\s*"([^"]+)').Groups[1].Value }
    $path = [regex]::Match((Find-Id 'Log').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value, 'GET\s+/?(\S+)').Groups[1].Value
    Test-That 'protected page works' ((Get-Status "$u/$path" $null $h).code -eq 200) $path
    Test-That 'docs buttons and links are shown' ((Find-Id 'swagger_jwt_refresh') -and (Find-Id 'scalar_jwt_refresh') -and (Find-Id 'Log').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value -match "$port/swagger[\s\S]*$port/scalar")
    Invoke-El (Find-Id 'expire_jwt_refresh'); Start-Sleep -Milliseconds 300; Test-That 'expired token gives 401' ((Get-Status "$u/$path" $null $h).code -eq 401)
    Start-Sleep -Milliseconds 200; Get-Shot "$Shots\srv-$Theme-4.png"
    Invoke-El (Find-Id 'start_jwt_refresh'); Start-Sleep -Milliseconds 300
    Test-That 'stop closes the port' ((Get-Status "$u/$path" $null $h).code -eq 0)
    Start-ThreadInvoke (Find-Id 'start_jwt_refresh'); $d = Find-Dialog; Select-El (Find-Name 'المسارات والإعدادات' $d)
    Test-That 'the last settings are remembered' ((Find-Id 'Port' $d).GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value -eq "$port")
    Invoke-El (Find-Id 'CancelButton' $d)
    Start-Sleep -Milliseconds 300
    # Own routes and the life of the token, while a server runs
    Start-ThreadInvoke (Find-Id 'start_jwt_refresh'); $d = Find-Dialog
    Set-Text (Find-Id 'time_dialog' $d) '90'; Get-Shot "$Shots\srv-$Theme-5.png" $d; Invoke-El (Find-Id 'StartButton' $d); Start-Sleep -Milliseconds 500
    $r = Get-Status "$u/auth/login" '{"email":"user@example.com","password":"secret123"}'; $life = [regex]::Match($r.text, '"expires_in"\s*:\s*(\d+)').Groups[1].Value
    Test-That 'token time of the dialog' ($life -in '90', '5400') $life
    Start-Sleep -Milliseconds 700; Test-That 'countdown is shown' ((Find-Id 'left_jwt_refresh').Current.Name -match 'بعد') (Find-Id 'left_jwt_refresh').Current.Name
    (Find-Id 'unit_jwt_refresh').GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern).Expand(); Start-Sleep -Milliseconds 200; Select-El (Find-Name 'ثانية' (Find-Id 'unit_jwt_refresh'))
    (Find-Id 'unit_jwt_refresh').GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern).Collapse()
    Set-Text (Find-Id 'time_jwt_refresh') '2'; Invoke-El (Find-Id 'apply_jwt_refresh'); Start-Sleep -Milliseconds 200
    $r = Get-Status "$u/auth/login" '{"email":"user@example.com","password":"secret123"}'
    $h = @{ Authorization = 'Bearer ' + [regex]::Match($r.text, '"access_token"\s*:\s*"([^"]+)').Groups[1].Value }; $re = [regex]::Match($r.text, '"refresh_token"\s*:\s*"([^"]+)').Groups[1].Value
    $before = (Get-Status "$u/$path" $null $h).code; Start-Sleep -Milliseconds 2600
    Test-That 'new time works on the running server' ($before -eq 200 -and (Get-Status "$u/$path" $null $h).code -eq 401) $before
    Test-That 'end of the token is shown' ((Find-Id 'left_jwt_refresh').Current.Name -match 'التجديد')
    Test-That 'refresh gives a new token' ((Get-Status "$u/auth/refresh" "{`"refresh_token`":`"$re`"}").code -eq 200)
    Get-Shot "$Shots\srv-$Theme-6.png"
    Select-El (Find-Id 'TabApis'); Start-ThreadInvoke (Find-Id 'AddApi'); $d = Find-Dialog
    Invoke-El (Find-Id 'SaveApi' $d); for ($n = 0; $n -lt 50 -and -not (Find-Id 'ApiError' $d).Current.Name; $n++) { Start-Sleep -Milliseconds 100 }; Test-That 'missing path is explained' ((Find-Id 'ApiError' $d).Current.Name.Length -gt 5)
    Select-El (Find-Id 'ApiPost' $d); Set-Text (Find-Id 'ApiPath' $d) 'orders'; Switch-El (Find-Id 'ApiProtected' $d); Set-Text (Find-Id 'ApiRequest' $d) "{`n  `"title`": `"x`"`n}"; Set-Text (Find-Id 'ApiResponse' $d) "{`n  `"title`": `"{{title}}`"`n}"
    Get-Shot "$Shots\srv-$Theme-7.png" $d; Invoke-El (Find-Id 'SaveApi' $d); Start-Sleep -Milliseconds 500
    $r = Get-Status "$u/orders" '{"title":"Pen"}'; Test-That 'own API answers at once' ($r.code -eq 200 -and $r.text -match 'Pen') "$($r.code) $($r.text)"
    $s = Find-Id 'status_api_0'; $s.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern).Expand(); Start-Sleep -Milliseconds 200; Select-El (Find-Name '500 Internal Server Error' $s); Start-Sleep -Milliseconds 300
    Test-That 'status changes from the list' ((Get-Status "$u/orders" '{"title":"Pen"}').code -eq 500)
    Get-Shot "$Shots\srv-$Theme-8.png"
    $saved = [IO.File]::ReadAllText("$Work\r\FlutterAuthGen\apis.json"); Test-That 'own APIs are saved with both answers' ($saved -match '"200"' -and $saved -match '"500"')
  }
} finally { if (-not $p.HasExited) { $p.CloseMainWindow() | Out-Null; if (-not $p.WaitForExit(3000)) { $p.Kill() } } }
"$bad failed"; exit $bad
