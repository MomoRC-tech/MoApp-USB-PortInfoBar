# Regenerates the MoUsb-PortInfo logo and icon from one geometry definition:
#   assets\app.ico           multi-size Windows icon (16..256 px)
#   assets\logo-256.png      full logo (with "MomoRC"), transparent corners
#   docs\images\logo.svg     full logo as SVG (text converted to vector paths)
#   docs\images\logo-mark.svg  mark only (no text) as SVG
# Windows PowerShell 5.1, System.Drawing only. Run from anywhere:
#   powershell -ExecutionPolicy Bypass -File .\tools\make-logo.ps1
# Output is deterministic: re-running reproduces the committed files byte for byte
# (same machine / same Segoe UI Semibold font).
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot
$inv  = [System.Globalization.CultureInfo]::InvariantCulture

# ---------------------------------------------------------------- geometry
# Everything lives on a 120 x 120 grid; the badge is a circle r=60 around (60,60).
$teal = '#00897b'
$tealColor = [System.Drawing.ColorTranslator]::FromHtml($teal)

# A USB-A plug: outline rectangle (stroke centred on x,y,w,h), two square contacts
# inside it and a solid tail below it. All values in grid units.
function New-Plug($top, $w, $h, $rx, $stroke, $c, $gap, $tailW, $tailH, $contactBias) {
    $cx = 60.0
    $innerTop = $top + $stroke / 2
    $innerH   = $h - $stroke
    $cy = $innerTop + ($innerH - $c) * $contactBias
    return @{
        Outline = @{ X = $cx - $w / 2; Y = $top; W = $w; H = $h; Rx = $rx; Stroke = $stroke }
        Contacts = @(
            @{ X = $cx - $gap / 2 - $c; Y = $cy; S = $c },
            @{ X = $cx + $gap / 2;      Y = $cy; S = $c }
        )
        # tail starts inside the outline's bottom stroke band so it fuses with it
        Tail = @{ X = $cx - $tailW / 2; Y = $top + $h - $stroke / 2; W = $tailW; H = $tailH + $stroke / 2; Rx = $stroke / 2 }
    }
}
#                       top  w   h   rx  stroke c    gap tailW tailH bias
$plugFull = New-Plug    19   42  30  6   5.5    6.5  10  22    19    0.42
$plugMark = New-Plug    25   56  44  9   8.5    11   12  30    30    0.42

# Wordmark: target width and baseline (grid units), centred on x=60.
$textWidth    = 63.0
$textBaseline = 97.0

function Get-TextPath {
    $fam = $null
    foreach ($n in @('Segoe UI Semibold', 'Segoe UI')) {
        try { $fam = New-Object System.Drawing.FontFamily $n; break } catch { }
    }
    if (-not $fam) { throw 'Segoe UI (Semibold) is not installed' }
    $style = [System.Drawing.FontStyle]::Regular
    if ($fam.Name -eq 'Segoe UI') { $style = [System.Drawing.FontStyle]::Bold }
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $p.AddString('MomoRC', $fam, [int]$style, 100.0, (New-Object System.Drawing.PointF 0, 0),
                 [System.Drawing.StringFormat]::GenericTypographic)
    $b = $p.GetBounds()
    $k = $textWidth / $b.Width
    $m = New-Object System.Drawing.Drawing2D.Matrix
    $m.Translate(-($b.X + $b.Width / 2), -($b.Y + $b.Height))   # centre bottom of text at origin
    $m.Scale($k, $k, [System.Drawing.Drawing2D.MatrixOrder]::Append)
    $m.Translate(60.0, $textBaseline, [System.Drawing.Drawing2D.MatrixOrder]::Append)
    $p.Transform($m)
    return $p
}

# ---------------------------------------------------------------- helpers (C#)
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
public static class LogoBox {
    // Integer, alpha-weighted box downsample: src is (size*f) square, result is size square.
    public static Bitmap Down(Bitmap src, int size) {
        int f = src.Width / size;
        Bitmap dst = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        BitmapData sd = src.LockBits(new Rectangle(0, 0, src.Width, src.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        BitmapData dd = dst.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        byte[] s = new byte[sd.Stride * src.Height];
        byte[] d = new byte[dd.Stride * size];
        System.Runtime.InteropServices.Marshal.Copy(sd.Scan0, s, 0, s.Length);
        long n = (long)f * f;
        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                long sa = 0, sr = 0, sg = 0, sb = 0;
                for (int j = 0; j < f; j++) {
                    int row = (y * f + j) * sd.Stride + x * f * 4;
                    for (int i = 0; i < f; i++) {
                        int o = row + i * 4;
                        long a = s[o + 3];
                        sb += s[o] * a; sg += s[o + 1] * a; sr += s[o + 2] * a; sa += a;
                    }
                }
                int q = y * dd.Stride + x * 4;
                if (sa > 0) {
                    d[q]     = (byte)((sb + sa / 2) / sa);
                    d[q + 1] = (byte)((sg + sa / 2) / sa);
                    d[q + 2] = (byte)((sr + sa / 2) / sa);
                    d[q + 3] = (byte)((sa + n / 2) / n);
                }
            }
        }
        System.Runtime.InteropServices.Marshal.Copy(d, 0, dd.Scan0, d.Length);
        src.UnlockBits(sd);
        dst.UnlockBits(dd);
        return dst;
    }
    // Bottom-up BGRA pixel rows (the XOR bitmap of an ICO DIB entry).
    public static byte[] BgraBottomUp(Bitmap bmp) {
        int w = bmp.Width, h = bmp.Height;
        BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] s = new byte[bd.Stride * h];
        System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, s, 0, s.Length);
        bmp.UnlockBits(bd);
        byte[] r = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
            Buffer.BlockCopy(s, (h - 1 - y) * bd.Stride, r, y * w * 4, w * 4);
        return r;
    }
}
'@

function New-RoundRectPath($x, $y, $w, $h, $r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = [single](2 * $r)
    $p.AddArc([single]$x, [single]$y, $d, $d, 180, 90)
    $p.AddArc([single]($x + $w - $d), [single]$y, $d, $d, 270, 90)
    $p.AddArc([single]($x + $w - $d), [single]($y + $h - $d), $d, $d, 0, 90)
    $p.AddArc([single]$x, [single]($y + $h - $d), $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

# ---------------------------------------------------------------- rendering
# Draw the badge on a square canvas of $px pixels (grid scaled by $px/120).
function Draw-Badge($g, $px, $plug, $textPath) {
    $s = $px / 120.0
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.ScaleTransform([single]$s, [single]$s)
    $g.Clear([System.Drawing.Color]::Transparent)
    $teal = New-Object System.Drawing.SolidBrush $tealColor
    $white = [System.Drawing.Brushes]::White
    $g.FillEllipse($teal, 0.0, 0.0, 120.0, 120.0)
    $o = $plug.Outline
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), ([single]$o.Stroke)
    $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $rp = New-RoundRectPath $o.X $o.Y $o.W $o.H $o.Rx
    $g.DrawPath($pen, $rp)
    foreach ($c in $plug.Contacts) {
        $cp = New-RoundRectPath $c.X $c.Y $c.S $c.S ($c.S * 0.22)
        $g.FillPath($white, $cp)
    }
    $t = $plug.Tail
    $tp = New-RoundRectPath $t.X $t.Y $t.W $t.H $t.Rx
    $g.FillPath($white, $tp)
    if ($textPath) { $g.FillPath($white, $textPath) }
    $teal.Dispose(); $pen.Dispose()
}

function Render-Badge($size, $plug, $textPath) {
    $f = 8
    $big = New-Object System.Drawing.Bitmap ($size * $f), ($size * $f), ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($big)
    Draw-Badge $g ($size * $f) $plug $textPath
    $g.Dispose()
    $small = [LogoBox]::Down($big, $size)
    $big.Dispose()
    return $small
}

function Get-PngBytes($bmp) {
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    return ,$ms.ToArray()
}

# ---------------------------------------------------------------- SVG
function F($v) { return ([double]$v).ToString('0.##', $inv) }

function Get-SvgPathData($path) {
    $pts = $path.PathPoints; $types = $path.PathTypes
    $sb = New-Object System.Text.StringBuilder
    $i = 0
    while ($i -lt $pts.Length) {
        $t = $types[$i] -band 7
        if ($t -eq 0) {
            [void]$sb.Append('M' + (F $pts[$i].X) + ' ' + (F $pts[$i].Y)); $i++
        } elseif ($t -eq 1) {
            [void]$sb.Append('L' + (F $pts[$i].X) + ' ' + (F $pts[$i].Y))
            if ($types[$i] -band 0x80) { [void]$sb.Append('Z') }
            $i++
        } else {
            [void]$sb.Append('C' + (F $pts[$i].X) + ' ' + (F $pts[$i].Y) + ' ' + (F $pts[$i+1].X) + ' ' + (F $pts[$i+1].Y) + ' ' + (F $pts[$i+2].X) + ' ' + (F $pts[$i+2].Y))
            if ($types[$i+2] -band 0x80) { [void]$sb.Append('Z') }
            $i += 3
        }
    }
    return $sb.ToString()
}

function Get-Svg($plug, $textPath, $title) {
    $o = $plug.Outline; $t = $plug.Tail
    $L = New-Object System.Collections.Generic.List[string]
    $L.Add('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 120 120" width="120" height="120" role="img" aria-label="' + $title + '">')
    $L.Add('  <title>' + $title + '</title>')
    $L.Add('  <circle cx="60" cy="60" r="60" fill="' + $teal + '"/>')
    $L.Add('  <rect x="' + (F $o.X) + '" y="' + (F $o.Y) + '" width="' + (F $o.W) + '" height="' + (F $o.H) + '" rx="' + (F $o.Rx) + '" fill="none" stroke="#fff" stroke-width="' + (F $o.Stroke) + '"/>')
    foreach ($c in $plug.Contacts) {
        $L.Add('  <rect x="' + (F $c.X) + '" y="' + (F $c.Y) + '" width="' + (F $c.S) + '" height="' + (F $c.S) + '" rx="' + (F ($c.S * 0.22)) + '" fill="#fff"/>')
    }
    $L.Add('  <rect x="' + (F $t.X) + '" y="' + (F $t.Y) + '" width="' + (F $t.W) + '" height="' + (F $t.H) + '" rx="' + (F $t.Rx) + '" fill="#fff"/>')
    if ($textPath) {
        $L.Add('  <path fill="#fff" fill-rule="evenodd" d="' + (Get-SvgPathData $textPath) + '"/>')
    }
    $L.Add('</svg>')
    return (($L -join "`n") + "`n")
}

# ---------------------------------------------------------------- build everything
$textPath = Get-TextPath
$utf8 = New-Object System.Text.UTF8Encoding $false
foreach ($d in 'assets', 'docs\images') { New-Item -ItemType Directory -Force (Join-Path $root $d) | Out-Null }

# SVGs
[System.IO.File]::WriteAllText((Join-Path $root 'docs\images\logo.svg'),      (Get-Svg $plugFull $textPath 'MomoRC USB port badge'), $utf8)
[System.IO.File]::WriteAllText((Join-Path $root 'docs\images\logo-mark.svg'), (Get-Svg $plugMark $null     'MomoRC USB port badge, mark only'), $utf8)

# PNG
$full256 = Render-Badge 256 $plugFull $textPath
[System.IO.File]::WriteAllBytes((Join-Path $root 'assets\logo-256.png'), (Get-PngBytes $full256))

# ICO: <=48 px = mark only, classic 32-bit BMP/DIB entries; 64+ = full logo; BMP below 256, PNG at 256
$entries = @()
foreach ($size in 16, 20, 24, 32, 40, 48, 64, 128, 256) {
    if ($size -eq 256)    { $bmp = $full256 }
    elseif ($size -ge 64) { $bmp = Render-Badge $size $plugFull $textPath }
    else                  { $bmp = Render-Badge $size $plugMark $null }
    if ($size -eq 256) {
        $data = Get-PngBytes $bmp
    } else {
        $ms = New-Object System.IO.MemoryStream
        $bw = New-Object System.IO.BinaryWriter $ms
        $maskStride = [int]([math]::Ceiling($size / 32.0) * 4)
        $pix = [LogoBox]::BgraBottomUp($bmp)
        $bw.Write([uint32]40); $bw.Write([int32]$size); $bw.Write([int32]($size * 2))
        $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([uint32]0)
        $bw.Write([uint32]($pix.Length + $maskStride * $size))
        $bw.Write([int32]0); $bw.Write([int32]0); $bw.Write([uint32]0); $bw.Write([uint32]0)
        $bw.Write($pix)
        $bw.Write((New-Object byte[] ($maskStride * $size)))   # AND mask: all zero, alpha channel decides
        $bw.Flush()
        $data = $ms.ToArray()
    }
    $entries += ,@{ Size = $size; Data = $data }
}
$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter $ms
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$entries.Count)
$offset = 6 + 16 * $entries.Count
foreach ($e in $entries) {
    $dim = 0; if ($e.Size -lt 256) { $dim = $e.Size }
    $bw.Write([byte]$dim); $bw.Write([byte]$dim); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]$e.Data.Length); $bw.Write([uint32]$offset)
    $offset += $e.Data.Length
}
foreach ($e in $entries) { $bw.Write([byte[]]$e.Data) }
$bw.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $root 'assets\app.ico'), $ms.ToArray())

Write-Host ('Wrote assets\app.ico (' + (($entries | ForEach-Object { $_.Size }) -join ', ') + ' px), assets\logo-256.png, docs\images\logo.svg, docs\images\logo-mark.svg')
