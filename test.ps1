# Builds and runs the self-tests (synthetic data, no USB hardware or GUI needed).
# Run:  powershell -ExecutionPolicy Bypass -File .\test.ps1
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw   = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc  = Join-Path $fw 'csc.exe'
New-Item -ItemType Directory -Force (Join-Path $here 'bin') | Out-Null

$src = @('src\Native.cs', 'src\Usb.cs', 'src\Layout.cs', 'tests\SelfTest.cs') | ForEach-Object { Join-Path $here $_ }
& $csc -nologo -codepage:65001 -target:exe -platform:anycpu "-out:$here\bin\SelfTest.exe" `
    "-r:$fw\System.Web.Extensions.dll" '-r:System.Core.dll' @src
if ($LASTEXITCODE -ne 0) { throw "Test build failed" }
& "$here\bin\SelfTest.exe"
if ($LASTEXITCODE -ne 0) { throw "Tests failed" }
