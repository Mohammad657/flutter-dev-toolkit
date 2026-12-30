// Only for the search on macOS: starts a program and ends it, in one of several ways.
using System.Diagnostics;
var how = args[0]; var program = args[1];
for (var i = 1; i <= 8; i++)
{
    var p = Process.Start(new ProcessStartInfo(program, program == "ping" ? "-c 30 127.0.0.1" : "30") { RedirectStandardOutput = true, RedirectStandardInput = true, RedirectStandardError = true })!;
    Thread.Sleep(500); Console.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + " " + how + " " + program + " " + i + " pid " + p.Id);
    if (how == "tree") p.Kill(true); else p.Kill();
    p.WaitForExit(); Console.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + " ended " + p.ExitCode); Thread.Sleep(700);
}
