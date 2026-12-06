# Renders the README screenshots into docs\images\ (synthetic example data, both themes).
# Run:  powershell -ExecutionPolicy Bypass -File .\tools\make-screenshots.ps1
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$fw   = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf  = Join-Path $fw 'WPF'
$out  = Join-Path $here 'docs\images'
New-Item -ItemType Directory -Force $out, (Join-Path $here 'bin') | Out-Null
$src = (Get-ChildItem (Join-Path $here 'src') -Filter *.cs | Where-Object Name -ne 'Program.cs' | ForEach-Object FullName) + (Join-Path $here 'tools\Screenshots.cs')
$refs = @("$wpf\PresentationFramework.dll", "$wpf\PresentationCore.dll", "$wpf\WindowsBase.dll", "$fw\System.Xaml.dll", "$fw\System.Web.Extensions.dll", 'System.Core.dll') | ForEach-Object { "-r:$_" }
& "$fw\csc.exe" -nologo -codepage:65001 -target:exe "-out:$here\bin\Screenshots.exe" "-resource:$here\assets\logo-256.png,logo.png" @refs @src
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
& "$here\bin\Screenshots.exe" $out
if ($LASTEXITCODE -ne 0) { throw "Rendering failed" }
Remove-Item (Join-Path $out 'layout.json') -ErrorAction SilentlyContinue