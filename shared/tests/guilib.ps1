$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = New-Object Text.UTF8Encoding $false
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, WindowsBase
Add-Type -ReferencedAssemblies System.Drawing @'
using System; using System.Drawing; using System.Runtime.InteropServices;
public static class Shot {
  [StructLayout(LayoutKind.Sequential)] public struct R { public int L, T, Rr, B; }
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out R r);
  [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  public static void Take(IntPtr h, string file) { R r; GetWindowRect(h, out r); using (var b = new Bitmap(r.Rr - r.L, r.B - r.T)) { using (var g = Graphics.FromImage(b)) { var dc = g.GetHdc(); PrintWindow(h, dc, 2); g.ReleaseHdc(dc); } b.Save(file); } }
}
'@
[Shot]::SetProcessDPIAware() | Out-Null
$AE = [Windows.Automation.AutomationElement]; $Tree = [Windows.Automation.TreeScope]
function Start-App([string]$exe, [hashtable]$vars) {
  $i = New-Object Diagnostics.ProcessStartInfo $exe; $i.UseShellExecute = $false
  $i.EnvironmentVariables['FDT_LANG'] = 'ar'
  foreach ($k in $vars.Keys) { $i.EnvironmentVariables[$k] = $vars[$k] }
  $p = [Diagnostics.Process]::Start($i)
  for ($n = 0; $n -lt 80 -and $p.MainWindowHandle -eq [IntPtr]::Zero; $n++) { Start-Sleep -Milliseconds 100; $p.Refresh() }
  if ($p.MainWindowHandle -eq [IntPtr]::Zero) { throw 'no window' }
  $script:Win = $AE::FromHandle($p.MainWindowHandle); $p
}
function Find-Id([string]$id, $root = $Win, [int]$tries = 20) { for ($n = 0; $n -lt $tries; $n++) { $e = $root.FindFirst($Tree::Descendants, (New-Object Windows.Automation.PropertyCondition $AE::AutomationIdProperty, $id)); if ($e) { return $e }; Start-Sleep -Milliseconds 100 }; $null }
function Find-Name([string]$name, $root = $Win, [int]$tries = 20) { for ($n = 0; $n -lt $tries; $n++) { $e = $root.FindFirst($Tree::Descendants, (New-Object Windows.Automation.PropertyCondition $AE::NameProperty, $name)); if ($e) { return $e }; Start-Sleep -Milliseconds 100 }; $null }
function Invoke-El($e) { $e.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke() }
function Select-El($e) { $e.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select() }
function Switch-El($e) { $e.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle() }
function Set-Text($e, [string]$t) { $e.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue($t) }
function Get-Shot([string]$file, $w = $Win) { Start-Sleep -Milliseconds 350; [Shot]::Take([IntPtr]$w.Current.NativeWindowHandle, $file) }
$script:bad = 0
function Test-That([string]$name, $ok, $info = '') { if ($ok) { "ok    $name" } else { $script:bad++; "FAIL  $name  $info" } }
Add-Type -ReferencedAssemblies UIAutomationClient, UIAutomationTypes 'public static class Bg { public static void Go(System.Windows.Automation.InvokePattern p) { new System.Threading.Thread(delegate() { try { p.Invoke(); } catch (System.Exception) { } }) { IsBackground = true }.Start(); } }'
function Start-ThreadInvoke($e) { [Bg]::Go($e.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)) }
