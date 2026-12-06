# Builds bin\MoUsb-PortInfo.exe with the C# compiler that ships with Windows (.NET Framework 4.8.x).
# No SDK or download needed. Run:  powershell -ExecutionPolicy Bypass -File .\build.ps1
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw   = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf  = Join-Path $fw 'WPF'
$csc  = Join-Path $fw 'csc.exe'
if (-not (Test-Path $csc)) { throw ".NET Framework 4.x compiler not found at $csc" }
New-Item -ItemType Directory -Force (Join-Path $here 'bin') | Out-Null

# App icon: four coloured port squares, drawn with System.Drawing
$ico = Join-Path $here 'bin\app.ico'
if (-not (Test-Path $ico)) {
    Add-Type -AssemblyName System.Drawing
    $bmp = New-Object System.Drawing.Bitmap 32, 32
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)
    $cols = @('#8E9196', '#F2A23A', '#3D8FE6', '#1FA37A')
    for ($i = 0; $i -lt 4; $i++) {
        $b = New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml($cols[$i]))
        $x = 2 + ($i % 2) * 15; $y = 2 + [math]::Floor($i / 2) * 15
        $g.FillRectangle($b, $x, $y, 13, 13)
    }
    $g.Dispose()
    $fs = [System.IO.File]::Create($ico)
    [System.Drawing.Icon]::FromHandle($bmp.GetHicon()).Save($fs)
    $fs.Close()
}

$src = Get-ChildItem (Join-Path $here 'src') -Filter *.cs | ForEach-Object { $_.FullName }
$refs = @(
    "$wpf\PresentationFramework.dll", "$wpf\PresentationCore.dll", "$wpf\WindowsBase.dll",
    "$fw\System.Xaml.dll", "$fw\System.Web.Extensions.dll", 'System.Core.dll'
) | ForEach-Object { "-r:$_" }

& $csc -nologo -codepage:65001 -target:winexe -optimize+ -platform:anycpu "-out:$here\bin\MoUsb-PortInfo.exe" `
    "-win32manifest:$here\src\app.manifest" "-win32icon:$ico" @refs @src
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
Write-Host "Built $here\bin\MoUsb-PortInfo.exe"

