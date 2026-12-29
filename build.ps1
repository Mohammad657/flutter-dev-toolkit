# Builds every tool and both installers. Needs only Windows: the C# compiler is part of .NET Framework.
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\android_sdk_manager\build.ps1"
& "$PSScriptRoot\flutter_auth_gen\build.ps1"
