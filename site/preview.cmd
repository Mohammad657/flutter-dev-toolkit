@echo off
rem Builds the website, shows it at http://localhost:8080 and opens the browser. Double-click it, and close the window to stop.
setlocal
cd /d "%~dp0.."
set "PERL=perl"
where perl >nul 2>nul || set "PERL=%ProgramFiles%\Git\usr\bin\perl.exe"
"%PERL%" site/build.pl || (pause & exit /b 1)
start "" http://localhost:8080/flutter-dev-toolkit/%1
"%PERL%" site/serve.pl 8080
pause
