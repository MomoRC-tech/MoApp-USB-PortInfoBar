# Builds bin\MoUsb-PortInfo.exe with the C# compiler that ships with Windows (.NET Framework 4.8.x).
# No SDK or download needed. Run:  powershell -ExecutionPolicy Bypass -File .\build.ps1
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw   = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf  = Join-Path $fw 'WPF'
$csc  = Join-Path $fw 'csc.exe'
if (-not (Test-Path $csc)) { throw ".NET Framework 4.x compiler not found at $csc" }
New-Item -ItemType Directory -Force (Join-Path $here 'bin') | Out-Null

# App icon and in-app logo: committed assets (regenerate with tools\make-logo.ps1)
$ico  = Join-Path $here 'assets\app.ico'
$logo = Join-Path $here 'assets\logo-256.png'
foreach ($a in @($ico, $logo)) { if (-not (Test-Path $a)) { throw "Missing asset $a - run tools\make-logo.ps1" } }

$src = Get-ChildItem (Join-Path $here 'src') -Filter *.cs | ForEach-Object { $_.FullName }
$refs = @(
    "$wpf\PresentationFramework.dll", "$wpf\PresentationCore.dll", "$wpf\WindowsBase.dll",
    "$fw\System.Xaml.dll", "$fw\System.Web.Extensions.dll", 'System.Core.dll'
) | ForEach-Object { "-r:$_" }

& $csc -nologo -codepage:65001 -target:winexe -optimize+ -platform:anycpu "-out:$here\bin\MoUsb-PortInfo.exe" `
    "-win32manifest:$here\src\app.manifest" "-win32icon:$ico" "-resource:$logo,logo.png" @refs @src
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
Write-Host "Built $here\bin\MoUsb-PortInfo.exe"

