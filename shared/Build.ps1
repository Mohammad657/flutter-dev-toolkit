# Build functions that both projects use. Load this file with a dot.
$Shared = $PSScriptRoot
$Fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'

# csc.exe does not accept long paths, so it reads everything from a short temporary folder.
function Invoke-Csc([string]$Out, [string[]]$Sources, [hashtable]$Resources, [string[]]$Options) {
    $tmp = Join-Path ([IO.Path]::GetTempPath()) ('b' + [Guid]::NewGuid().ToString('N').Substring(0, 6))
    New-Item -ItemType Directory $tmp | Out-Null
    try {
        $a = @('/nologo', '/optimize+', '/codepage:65001', "/out:$tmp\out.exe") + $Options
        $i = 0
        # Every program knows both languages and the names and folders of the system.
        $Resources = $Resources + @{ 'en.txt' = "$Shared\lang\en.txt" }; $Sources = $Sources + "$Shared\src\Lang.cs" + "$Shared\src\Os.cs"
        foreach ($name in $Resources.Keys) { $i++; Copy-Item -LiteralPath $Resources[$name] "$tmp\r$i"; $a += "/resource:$tmp\r$i,$name" }
        foreach ($s in $Sources) { $i++; Copy-Item -LiteralPath $s "$tmp\$i-$([IO.Path]::GetFileName($s))"; $a += "$tmp\$i-$([IO.Path]::GetFileName($s))" }
        & "$Fw\csc.exe" $a | Out-Host
        if ($LASTEXITCODE) { throw "Compilation of $Out failed" }
        New-Item -ItemType Directory -Force (Split-Path $Out) | Out-Null
        Copy-Item -LiteralPath "$tmp\out.exe" $Out -Force
    } finally { Remove-Item -Recurse -Force $tmp }
}

# A window app with the shared theme. app.ico is the icon of the file and of the window.
function Build-Wpf([string]$Out, [string]$Icon, [string[]]$Sources, [hashtable]$Resources, [string[]]$References = @()) {
    $r = @{ 'Theme.xaml' = "$Shared\src\Theme.xaml"; 'Dialog.xaml' = "$Shared\src\Dialog.xaml"; 'app.ico' = $Icon } + $Resources
    $o = @('/target:winexe', "/win32icon:$Icon", "/r:$Fw\WPF\PresentationFramework.dll", "/r:$Fw\WPF\PresentationCore.dll", "/r:$Fw\WPF\WindowsBase.dll", '/r:System.Xaml.dll') + ($References | ForEach-Object { "/r:$_" })
    Invoke-Csc $Out ($Sources + "$Shared\src\Ui.cs") $r $o
}

# The installer. The description file names the app, its shortcuts and the folder.
# -Package: one archive with all files. Its uninstaller is then a small program of its own.
function Build-Setup([string]$Out, [string]$Icon, [string]$Description, [string[]]$Files, [string]$Package) {
    $r = @{ 'setup.txt' = $Description; 'SetupWindow.xaml' = "$Shared\src\SetupWindow.xaml" }
    foreach ($f in $Files) { $r["payload/$([IO.Path]::GetFileName($f))"] = $f }
    $references = 'Microsoft.CSharp.dll', 'System.Core.dll', 'System.IO.Compression.dll', 'System.IO.Compression.FileSystem.dll'
    if ($Package) {
        $small = Join-Path ([IO.Path]::GetTempPath()) ('u' + [Guid]::NewGuid().ToString('N').Substring(0, 6) + '.exe')
        try { Build-Wpf $small $Icon @("$Shared\src\Setup.cs") $r $references; Build-Wpf $Out $Icon @("$Shared\src\Setup.cs") ($r + @{ 'package.zip' = $Package; 'uninstall.exe' = $small }) $references } finally { Remove-Item $small -ErrorAction SilentlyContinue }
        return
    }
    Build-Wpf $Out $Icon @("$Shared\src\Setup.cs") $r $references
}
