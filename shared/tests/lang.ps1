# Every Arabic text of the windows, messages and installers needs an English one in lang\en.txt. -List writes the missing texts.
param([switch]$List)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = New-Object Text.UTF8Encoding $false
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
$arabic = '[\u0600-\u06FF]'
$have = @{}; $key = $null; $bad = 0
function Get-Key([string]$s) { $s.Replace([string][char]0x200E, '').Replace([string][char]0x200F, '').Trim(' ', "`n").Replace("`n", '\n') }
foreach ($line in [IO.File]::ReadAllLines("$root\shared\lang\en.txt")) {
    if ($line.StartsWith('= ') -and $key) { if ($have.ContainsKey($key)) { $bad++; "FAIL  twice: $key" }; if ($line -match $arabic) { $bad++; "FAIL  Arabic in the English text: $line" }; $have[$key] = $false; $key = $null }
    elseif ($line -and $line[0] -ne '#') { if ($key) { $bad++; "FAIL  no English line after: $key" }; $key = $line }
}
$used = New-Object 'Collections.Generic.List[string]'
$files = Get-ChildItem "$root\shared\src", "$root\flutter_auth_gen\src", "$root\android_sdk_manager\src", "$root\core", "$root\core\doctor", "$root\core\contract", "$root\core\mock", "$root\core\environment", "$root\core\workspace", "$root\cli\workspace", "$root\ui\workspace", "$root\cli\flutterenv", "$root\cli\apicontract", "$root\cli\androidsdk", "$root\cli\projectdoctor", "$root\ui\common", "$root\ui\doctor", "$root\ui\servers", "$root\ui\generator", "$root\ui\sdk" -File
foreach ($f in $files | Where-Object Extension -eq '.cs') {
    $n = 0
    foreach ($line in [IO.File]::ReadAllLines($f.FullName)) {
        $n++
        if ($line -match '^\s*//' -or $line -notmatch $arabic) { continue }
        # Texts of the generated app have their own language option.
        if ($f.Name -in 'Engine.cs', 'Features.cs', 'FeaturePages.cs' -and $line -match '\bar \? "|language == "ar" \?|^\s*\{ "\w+", "[\u0600-\u06FF]|if \(f\.Confirm\)') { continue }
        foreach ($m in [regex]::Matches($line, '(Lang\.T\()?"((?:[^"\\]|\\.)*)"')) {
            if ($m.Groups[2].Value -notmatch $arabic) { continue }
            $s = [regex]::Unescape($m.Groups[2].Value)
            if (-not $m.Groups[1].Success) { $bad++; "FAIL  $($f.Name):$n is not inside Lang.T: $s" }
            $used.Add((Get-Key $s))
        }
    }
}
foreach ($f in $files | Where-Object Extension -eq '.xaml') {
    $text = [IO.File]::ReadAllText($f.FullName)
    foreach ($m in [regex]::Matches($text, '="([^"]*[\u0600-\u06FF][^"]*)"')) { $used.Add((Get-Key ([Net.WebUtility]::HtmlDecode($m.Groups[1].Value)))) }
    if ($text -match '>[^<"]*[\u0600-\u06FF][^<"]*<') { $bad++; "FAIL  $($f.Name) has text between tags. Use an attribute." }
}
# The windows for every system write {u:T 'text'}.
foreach ($f in $files | Where-Object Extension -eq '.axaml') {
    $text = [IO.File]::ReadAllText($f.FullName)
    foreach ($m in [regex]::Matches($text, "\{[uc]:T '([^']*)'\}")) { $used.Add((Get-Key ([Net.WebUtility]::HtmlDecode($m.Groups[1].Value)))) }
    if (($text -replace "\{[uc]:T '[^']*'\}", '') -match $arabic) { $bad++; "FAIL  $($f.Name) has Arabic text outside {u:T '...'}." }
}
foreach ($f in Get-ChildItem "$root\*\setup.txt") { foreach ($line in [IO.File]::ReadAllLines($f.FullName)) { if ($line -match $arabic) { $used.Add((Get-Key $line.Substring($line.IndexOf('=') + 1))) } } }
$missing = @($used | Select-Object -Unique | Where-Object { -not $have.ContainsKey($_) })
foreach ($k in $used) { if ($have.ContainsKey($k)) { $have[$k] = $true } }
if ($List) { $missing; exit 0 }
foreach ($k in $missing) { $bad++; "FAIL  no English text: $k" }
foreach ($k in $have.Keys) { if (-not $have[$k]) { $bad++; "FAIL  not used any more: $k" } }
"$($have.Count) texts, $bad failed"
exit $bad
