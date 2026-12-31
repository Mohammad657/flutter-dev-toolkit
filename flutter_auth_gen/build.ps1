# Builds the tools and their installer with the C# compiler that is part of Windows.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\..\shared\Build.ps1"
$out = "$PSScriptRoot\dist"; $src = "$PSScriptRoot\src"; $t = "$PSScriptRoot\templates"
$templates = @{}
foreach ($f in Get-ChildItem $t -Recurse -File -Filter *.tmpl) { $templates[$f.FullName.Substring($t.Length + 1).Replace('\', '/')] = $f.FullName }
foreach ($f in Get-ChildItem "$PSScriptRoot\feature_templates" -File -Filter *.ftmpl) { $templates["feature/" + $f.Name] = $f.FullName }
$auth = "$Shared\assets\auth.ico"; $server = "$Shared\assets\server.ico"; $json = 'System.Web.Extensions.dll'
$servers = "$src\Engine.cs", "$src\StateStyle.cs", "$src\DartCode.cs", "$src\HttpServer.cs", "$src\AuthServer.cs", "$src\CustomApi.cs", "$src\ApiDocs.cs", "$src\Inspector.cs", "$src\Rules.cs", "$src\Scenario.cs", "$src\ServersFile.cs", "$src\Records.cs", "$src\OpenIdConnect.cs", "$src\Live.cs"
Invoke-Csc "$out\authgen.exe" @("$src\Engine.cs", "$src\StateStyle.cs", "$src\DartCode.cs", "$src\Features.cs", "$src\FeaturePlan.cs", "$src\FeaturePages.cs", "$src\Cli.cs") $templates @('/target:exe', "/win32icon:$auth", "/r:$json")
Build-Wpf "$out\FlutterAuthGen.exe" $auth @("$src\Engine.cs", "$src\StateStyle.cs", "$src\DartCode.cs", "$src\Features.cs", "$src\FeaturePlan.cs", "$src\FeaturePages.cs", "$src\FeatureGui.cs", "$src\Gui.cs") (@{ 'MainWindow.xaml' = "$src\MainWindow.xaml" } + $templates) @($json)
Invoke-Csc "$out\authserver.exe" ($servers + "$src\ServersCli.cs") @{} @('/target:exe', "/win32icon:$server", "/r:$json")
Build-Wpf "$out\AuthServers.exe" $server ($servers + "$src\ApisGui.cs", "$src\ServersGui.cs") @{ 'ServersWindow.xaml' = "$src\ServersWindow.xaml"; 'ServersDialog.xaml' = "$src\ServersDialog.xaml"; 'ApiDialog.xaml' = "$src\ApiDialog.xaml" } @($json)
if (Test-Path "$Shared\src\Setup.cs") {
    Build-Setup "$out\FlutterAuthGen-Setup.exe" $auth "$PSScriptRoot\setup.txt" ('FlutterAuthGen', 'authgen', 'AuthServers', 'authserver' | ForEach-Object { "$out\$_.exe" })
}
Get-ChildItem $out -Filter *.exe | Select-Object Name, Length
