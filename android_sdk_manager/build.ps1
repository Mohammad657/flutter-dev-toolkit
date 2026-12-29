# Builds the app and its installer with the C# compiler that is part of Windows.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\..\shared\Build.ps1"
$out = "$PSScriptRoot\dist"
Build-Wpf "$out\AndroidSdkManager.exe" "$Shared\assets\sdk.ico" (Get-ChildItem "$PSScriptRoot\src\*.cs" | ForEach-Object FullName) `
    @{ 'MainWindow.xaml' = "$PSScriptRoot\src\MainWindow.xaml"; 'LicenseDialog.xaml' = "$PSScriptRoot\src\LicenseDialog.xaml" } `
    'System.Net.Http.dll', 'System.Xml.dll', 'System.Xml.Linq.dll', 'System.Web.Extensions.dll', 'System.IO.Compression.dll', 'System.IO.Compression.FileSystem.dll'
if (Test-Path "$Shared\src\Setup.cs") {
    Build-Setup "$out\AndroidSdkManager-Setup.exe" "$Shared\assets\sdk.ico" "$PSScriptRoot\setup.txt" @("$out\AndroidSdkManager.exe")
}
Get-ChildItem $out -Filter *.exe | Select-Object Name, Length
