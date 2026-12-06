<#
  make-readme-assets.ps1 - writes the SVG assets used by README.md into docs\images\nav\.

  Usage (Windows PowerShell 5.1, no dependencies):
    powershell -ExecutionPolicy Bypass -File .\tools\make-readme-assets.ps1

  Every asset is written twice: X.svg (light) and X-dark.svg (dark); the README picks one
  with <picture> and prefers-color-scheme. Change the data tables below and re-run; the
  output is deterministic (UTF-8 without BOM, LF line ends, invariant number format).
  This file is ASCII only on purpose (PowerShell 5.1 reads BOM-less files as ANSI).
#>
$ErrorActionPreference = 'Stop'
$inv = [Globalization.CultureInfo]::InvariantCulture
$outDir = Join-Path $PSScriptRoot '..\docs\images\nav'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$outDir = (Resolve-Path $outDir).Path
$dot = [string][char]0x00B7   # middle dot used in labels

# ---------------------------------------------------------------- themes
$themes = @(
  @{ Suffix = '';      Card = '#f6f8fa'; Stroke = '#d1d9e0'; Title = '#1f2328'; Text = '#59636e'; Accent = '#1F6FC4'; Bar = '#1F6FC4'
     Warn = '#bf8700'; WarnMark = '#ffffff'
     BtnTop = '#2b7fd6'; BtnBottom = '#1a64b4'; BtnEdge = '#124a88'; BtnStroke = '#124a88'; BtnSub = '#e6f0fb' },
  @{ Suffix = '-dark'; Card = '#151b23'; Stroke = '#3d444d'; Title = '#f0f6fc'; Text = '#9198a1'; Accent = '#1F6FC4'; Bar = '#4C9AEB'
     Warn = '#d29922'; WarnMark = '#151b23'
     BtnTop = '#2b7fd6'; BtnBottom = '#1a64b4'; BtnEdge = '#0e3a6c'; BtnStroke = '#4C9AEB'; BtnSub = '#e6f0fb' }
)
# White icon on the accent circle: #4C9AEB would give only ~2.9:1 with white, so the circle
# stays #1F6FC4 (5.3:1) in both themes; the dark theme uses #4C9AEB only for the decorative bar.

$font = "-apple-system,BlinkMacSystemFont,'Segoe UI','Noto Sans',Helvetica,Arial,sans-serif"

# ---------------------------------------------------------------- data tables
# Navigation pills: Label is "<number> <dot> <text>"; the width is derived from the text.
$pills = @(
  @{ File = 'menu-readme-1'; Num = '1'; Text = 'Features' },
  @{ File = 'menu-readme-2'; Num = '2'; Text = 'Get started' },
  @{ File = 'menu-readme-3'; Num = '3'; Text = 'For developers' }
)

# Feature cards 280x132: Icon = key into $icons, two description lines.
$features = @(
  @{ File = 'feature-clusters'; Icon = 'clusters'; Title = 'Sockets where they are';
     L1 = 'Clusters match the real layout,'; L2 = 'like the 4 ports of a PCIe card' },
  @{ File = 'feature-speed'; Icon = 'speed'; Title = 'Speed now and maximum';
     L1 = 'Actual link speed next to what'; L2 = 'the socket can do (1.5M to 20G)' },
  @{ File = 'feature-com'; Icon = 'com'; Title = 'COM ports at a glance';
     L1 = 'Serial adapters show their'; L2 = 'COM number on the card' },
  @{ File = 'feature-hubs'; Icon = 'hubs'; Title = 'Hubs and USB 2 + 3 pairs';
     L1 = 'Hubs get their own cluster; both'; L2 = 'halves of a socket become one' },
  @{ File = 'feature-learn'; Icon = 'learn'; Title = 'Teach it your PC';
     L1 = 'Plug a device in and the socket'; L2 = 'lands in the slot you picked' },
  @{ File = 'feature-sizes'; Icon = 'sizes'; Title = 'Three sizes';
     L1 = 'Mini, strip or full cluster view;'; L2 = 'click to open, right-click to choose' },
  # The warning sign inside line 1 is drawn as a path (no font glyph). Parts are laid out with
  # fixed widths (textLength) so the triangle stays between them in any font.
  @{ File = 'feature-warning'; Icon = 'warning'; Title = 'Slow-cable warning';
     L1Parts = @(@{ T = 'A yellow'; W = 52 }, @{ Warn = $true; W = 21 }, @{ T = 'when cable, adapter'; W = 122 });
     L1 = 'A yellow warning sign when cable, adapter'; L2 = 'or hub holds a device back' },
  @{ File = 'feature-themes'; Icon = 'themes'; Title = 'Light and dark';
     L1 = 'Follows Windows and switches'; L2 = 'live, or pick one yourself' },
  @{ File = 'feature-startup'; Icon = 'startup'; Title = 'On top, autostart';
     L1 = 'Optional: stay above other'; L2 = 'windows and start with Windows' }
)

# Step cards 300x72.
$steps = @(
  @{ File = 'card-step-download'; Icon = 'download'; Title = "1 $dot Download"; Desc = 'Get MoUsb-PortInfo.exe from Releases' },
  @{ File = 'card-step-run';      Icon = 'play';     Title = "2 $dot Start it"; Desc = 'Double-click; SmartScreen: Run anyway' },
  @{ File = 'card-step-arrange';  Icon = 'arrange';  Title = "3 $dot Arrange (optional)"; Desc = 'Teach it where your sockets are' }
)

# Download button 420x84 (no version number on purpose, so it never goes stale).
$download = @{ File = 'download-exe'; Title = 'Download MoUsb-PortInfo.exe'
               Sub = "Windows 11 $dot single file $dot no installer $dot no admin" }

# ---------------------------------------------------------------- icons
# Paths drawn around (0,0), roughly -10..10, white line style (stroke set by the wrapper).
# Items starting with 'F:' are filled shapes (dots), everything else is a stroked element.
$icons = @{
  clusters = @(
    '<rect x="-10" y="-8" width="8" height="6" rx="1.5"/>',
    '<rect x="2" y="-8" width="8" height="6" rx="1.5"/>',
    '<rect x="-10" y="2" width="8" height="6" rx="1.5"/>',
    '<rect x="2" y="2" width="8" height="6" rx="1.5"/>')
  speed = @(
    '<path d="M-10 6 A10 10 0 0 1 10 6"/>',
    '<path d="M0 6 L5.5 -2.5"/>',
    '<circle cx="0" cy="6" r="1.4" fill="#ffffff" stroke="none"/>')
  com = @(
    '<path d="M-10 -6 H10 L7.5 6 H-7.5 Z"/>',
    '<circle cx="-5" cy="-2" r="1" fill="#ffffff" stroke="none"/>',
    '<circle cx="0" cy="-2" r="1" fill="#ffffff" stroke="none"/>',
    '<circle cx="5" cy="-2" r="1" fill="#ffffff" stroke="none"/>',
    '<circle cx="-2.5" cy="2" r="1" fill="#ffffff" stroke="none"/>',
    '<circle cx="2.5" cy="2" r="1" fill="#ffffff" stroke="none"/>')
  hubs = @(
    '<rect x="-4.5" y="-10" width="9" height="5" rx="1.2"/>',
    '<path d="M0 -5 V0 M-7 5 V0 H7 V5 M0 0 V5"/>',
    '<rect x="-9.5" y="5" width="5" height="5" rx="1"/>',
    '<rect x="-2.5" y="5" width="5" height="5" rx="1"/>',
    '<rect x="4.5" y="5" width="5" height="5" rx="1"/>')
  learn = @(
    '<path d="M0 -8 L11 -3 L0 2 L-11 -3 Z"/>',
    '<path d="M-6 -0.2 V5 C-3.5 8 3.5 8 6 5 V-0.2"/>',
    '<path d="M11 -3 V4"/>')
  sizes = @(
    '<rect x="-10" y="-9" width="20" height="18" rx="2.5"/>',
    '<rect x="-6" y="-5" width="12" height="10" rx="1.5"/>',
    '<rect x="-2.2" y="-1.5" width="4.4" height="3" rx="0.8"/>')
  warning = @(
    '<path d="M0 -10 L10.5 8 H-10.5 Z"/>',
    '<path d="M0 -3.5 V2.5"/>',
    '<circle cx="0" cy="5.2" r="1.1" fill="#ffffff" stroke="none"/>')
  themes = @(
    '<circle cx="0" cy="0" r="9"/>',
    '<path d="M0 -9 A9 9 0 0 1 0 9 Z" fill="#ffffff"/>')
  startup = @(
    '<path d="M-5.7 -4.7 A8 8 0 1 0 5.7 -4.7"/>',
    '<path d="M0 -10 V-1"/>')
  download = @(
    '<path d="M0 -9 V3 M-5 -2 L0 3 L5 -2"/>',
    '<path d="M-9 3 V8 H9 V3"/>')
  play = @(
    '<path d="M-4.5 -8 L8 0 L-4.5 8 Z"/>')
  arrange = @(
    '<path d="M0 -9 V9 M-9 0 H9"/>',
    '<path d="M-3 -6 L0 -9 L3 -6 M-3 6 L0 9 L3 6 M-6 -3 L-9 0 L-6 3 M6 -3 L9 0 L6 3"/>')
}

# ---------------------------------------------------------------- helpers
function N([double]$v) { [Math]::Round($v, 2).ToString('0.##', $inv) }
function Esc([string]$s) { [Security.SecurityElement]::Escape($s) }
function Text($x, $y, $size, $fill, $weight, $s, $extra, $anchor = 'start') {
  $w = ''; if ($weight) { $w = " font-weight=`"$weight`"" }
  "<text x=`"$(N $x)`" y=`"$(N $y)`" font-size=`"$(N $size)`" fill=`"$fill`" text-anchor=`"$anchor`"$w$extra>$(Esc $s)</text>"
}
function Icon($key, $cx, $cy, $scale) {
  $tf = "translate($(N $cx) $(N $cy))"
  if ($scale -ne 1) { $tf += " scale($(N $scale))" }
  $body = ($icons[$key] | ForEach-Object { $_ }) -join "`n"
  "<g transform=`"$tf`" fill=`"none`" stroke=`"#ffffff`" stroke-width=`"1.8`" stroke-linecap=`"round`" stroke-linejoin=`"round`">`n$body`n</g>"
}
function Svg($w, $h, $label, $inner) {
  $l = Esc $label
  "<svg xmlns=`"http://www.w3.org/2000/svg`" width=`"$w`" height=`"$h`" viewBox=`"0 0 $w $h`" role=`"img`" aria-label=`"$l`">`n<title>$l</title>`n<g font-family=`"$(Esc $font)`">`n$inner`n</g>`n</svg>`n"
}
$utf8 = New-Object Text.UTF8Encoding $false
function Save($name, $text) { [IO.File]::WriteAllText((Join-Path $outDir $name), $text, $utf8) }
$count = 0

# ---------------------------------------------------------------- generate
foreach ($t in $themes) {
  # --- pills
  foreach ($p in $pills) {
    $textW = $p.Text.Length * 7.0                      # generous estimate for 13px semibold (Segoe/Arial/Noto)
    $rectW = [Math]::Ceiling(30 + $textW + 12)
    $inner = @(
      "<rect x=`"0.75`" y=`"0.75`" width=`"$(N $rectW)`" height=`"28.5`" rx=`"14.25`" fill=`"$($t.Card)`" stroke=`"$($t.Stroke)`" stroke-width=`"1.5`"/>"
      "<circle cx=`"15`" cy=`"15`" r=`"10`" fill=`"$($t.Accent)`"/>"
      (Text 15 19.3 12 '#ffffff' '600' $p.Num '' 'middle')
      (Text 30 19.6 13 $t.Title '600' $p.Text '')
    ) -join "`n"
    Save "$($p.File)$($t.Suffix).svg" (Svg ([int]($rectW + 2)) 30 "$($p.Num) $dot $($p.Text)" $inner); $count++
  }

  # --- feature cards
  foreach ($f in $features) {
    $parts = @(
      "<rect x=`"0.75`" y=`"0.75`" width=`"278.5`" height=`"130.5`" rx=`"14`" fill=`"$($t.Card)`" stroke=`"$($t.Stroke)`" stroke-width=`"1.5`"/>"
      "<rect x=`"20`" y=`"0.75`" width=`"40`" height=`"3.5`" rx=`"1.75`" fill=`"$($t.Bar)`"/>"
      "<circle cx=`"40`" cy=`"38`" r=`"18`" fill=`"$($t.Accent)`"/>"
      (Icon $f.Icon 40 38 1)
      (Text 22 84 17 $t.Title '600' $f.Title '')
    )
    if ($f.L1Parts) {
      $x = 22
      foreach ($seg in $f.L1Parts) {
        if ($seg.Warn) {
          # small warning triangle (path) with exclamation mark, same height as the text line
          $tx = $x + 4; $ty = 105
          $parts += "<path d=`"M$(N ($tx + 6.5)) $(N ($ty - 11)) L$(N ($tx + 12.5)) $(N ($ty + 0.5)) H$(N ($tx + 0.5)) Z`" fill=`"$($t.Warn)`" stroke=`"$($t.Warn)`" stroke-width=`"1.4`" stroke-linejoin=`"round`"/>"
          $parts += "<path d=`"M$(N ($tx + 6.5)) $(N ($ty - 7)) V$(N ($ty - 3.6))`" fill=`"none`" stroke=`"$($t.WarnMark)`" stroke-width=`"1.5`" stroke-linecap=`"round`"/>"
          $parts += "<circle cx=`"$(N ($tx + 6.5))`" cy=`"$(N ($ty - 1.2))`" r=`"0.9`" fill=`"$($t.WarnMark)`"/>"
        } else {
          $parts += (Text $x 105 13.5 $t.Text $null $seg.T " textLength=`"$($seg.W)`" lengthAdjust=`"spacing`"")
        }
        $x += $seg.W
      }
    } else {
      $parts += (Text 22 105 13.5 $t.Text $null $f.L1 '')
    }
    $parts += (Text 22 123 13.5 $t.Text $null $f.L2 '')
    $label = "$($f.Title): $($f.L1) $($f.L2)"
    Save "$($f.File)$($t.Suffix).svg" (Svg 280 132 $label ($parts -join "`n")); $count++
  }

  # --- step cards
  foreach ($s in $steps) {
    $inner = @(
      "<rect x=`"0.75`" y=`"0.75`" width=`"298.5`" height=`"70.5`" rx=`"12`" fill=`"$($t.Card)`" stroke=`"$($t.Stroke)`" stroke-width=`"1.5`"/>"
      "<rect x=`"0.75`" y=`"20`" width=`"3.5`" height=`"32`" rx=`"1.75`" fill=`"$($t.Bar)`"/>"
      "<circle cx=`"31`" cy=`"36`" r=`"16`" fill=`"$($t.Accent)`"/>"
      (Icon $s.Icon 31 36 0.9)
      (Text 56 33 17 $t.Title '600' $s.Title '')
      (Text 56 53 12 $t.Text $null $s.Desc '')
    ) -join "`n"
    Save "$($s.File)$($t.Suffix).svg" (Svg 300 72 "$($s.Title): $($s.Desc)" $inner); $count++
  }

  # --- download button
  $d = $download
  $gid = 'btn'
  $inner = @(
    "<defs><linearGradient id=`"$gid`" x1=`"0`" y1=`"0`" x2=`"0`" y2=`"1`"><stop offset=`"0`" stop-color=`"$($t.BtnTop)`"/><stop offset=`"1`" stop-color=`"$($t.BtnBottom)`"/></linearGradient></defs>"
    "<rect x=`"0.75`" y=`"6.75`" width=`"418.5`" height=`"76.5`" rx=`"17`" fill=`"$($t.BtnEdge)`"/>"
    "<rect x=`"0.75`" y=`"0.75`" width=`"418.5`" height=`"76.5`" rx=`"17`" fill=`"url(#$gid)`" stroke=`"$($t.BtnStroke)`" stroke-width=`"1.5`"/>"
    "<rect x=`"14`" y=`"2.25`" width=`"392`" height=`"1.5`" rx=`"0.75`" fill=`"#ffffff`" fill-opacity=`"0.35`"/>"
    "<circle cx=`"46`" cy=`"39`" r=`"24`" fill=`"#ffffff`" fill-opacity=`"0.2`"/>"
    (Icon 'download' 46 39 1.25)
    (Text 84 36 19.5 '#ffffff' '700' $d.Title '')
    (Text 84 58 12.5 $t.BtnSub $null $d.Sub '')
  ) -join "`n"
  Save "$($d.File)$($t.Suffix).svg" (Svg 420 84 "$($d.Title) - $($d.Sub)" $inner); $count++
}

Write-Host "Wrote $count SVG files to $outDir"
