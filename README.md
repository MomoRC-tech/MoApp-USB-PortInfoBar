<a id="top"></a>

<p align="center"><img src="docs/images/logo.svg" width="120" alt="MoUsb-PortInfo logo: a teal round badge with a white USB plug that looks like a friendly face and the text MomoRC"></p>

<h1 align="center">MoUsb-PortInfo</h1>

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/images/hero-dark.png">
    <img src="docs/images/hero-light.png" width="100%" alt="MoUsb-PortInfo in its three sizes: a mini bar with numbered coloured squares, a strip with the device names slanted under the squares, and the full cluster view with one card per USB socket showing speed now, maximum speed, a speed bar and the device name. Example data.">
  </picture>
</p>

A small Windows 11 widget that shows **which USB device sits in which socket, how fast it runs and how fast the socket could go**. The sockets are grouped like they sit on your PC, so you can find the right one by looking at the widget instead of trying plugs.

<p align="center">
  <a href="https://github.com/MomoRC-tech/MoApp-USB-PortInfoBar/releases/latest/download/MoUsb-PortInfo.exe"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/nav/download-exe-dark.svg"><img src="docs/images/nav/download-exe.svg" width="420" alt="Download MoUsb-PortInfo.exe. Windows 11, single file, no installer, no admin."></picture></a>
</p>
<p align="center"><sub>One file, about 230 KB. <a href="https://github.com/MomoRC-tech/MoApp-USB-PortInfoBar/releases/latest">All releases and notes</a> · <a href="#get-started">First start and SmartScreen</a></sub></p>

<a href="#features"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/nav/menu-readme-1-dark.svg"><img src="docs/images/nav/menu-readme-1.svg" alt="1 · Features" height="30"></picture></a> <a href="#get-started"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/nav/menu-readme-2-dark.svg"><img src="docs/images/nav/menu-readme-2.svg" alt="2 · Get started" height="30"></picture></a> <a href="#developers"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/nav/menu-readme-3-dark.svg"><img src="docs/images/nav/menu-readme-3.svg" alt="3 · For developers" height="30"></picture></a>

---

<a id="features"></a>

## 1. ✨ Features

<p align="center">
<a href="#get-started" title="Sockets are grouped in clusters that match where they really are, for example the 4 ports of a PCIe USB card as one box."><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/nav/feature-clusters-dark.svg"><img src="docs/images/nav/feature-clusters.svg" alt="Sockets where they are: Clusters match the real layout, like the 4 ports of a PCIe card" width="32%"></picture></a>
<a href="#get-started" title="The real link speed of each device next to the best the socket can do, from 1.5 Mbps to 20 Gbps, with a segment bar."><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/nav/feature-speed-dark.svg"><img src="docs/images/nav/feature-speed.svg" alt="Speed now and maximum: Actual link speed next to what the socket can do (1.5M to 20G)" width="32%"></picture></a>
<a href="#get-started" title="USB serial adapters show their COM number on the card and in the tooltip."><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/nav/feature-com-dark.svg"><img src="docs/images/nav/feature-com.svg" alt="COM ports at a glance: Serial adapters show their COM number on the card" width="32%"></picture></a>
</p>
<p align="center">
<a href="#get-started" title="Devices behind a hub get their own cluster 'on Port n'. The USB 2 and USB 3 halves of one connector are shown as one socket, even through the on-card hub of a VIA VL805."><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/nav/feature-hubs-dark.svg"><img src="docs/images/nav/feature-hubs.svg" alt="Hubs and USB 2 + 3 pairs: Hubs get their own cluster; both halves of a socket become one" width="32%"></picture></a>
<a href="#get-started" title="Click Learn port, pick a slot, then plug a device into the real socket. The app sees which socket changed and puts it in the slot."><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/nav/feature-learn-dark.svg"><img src="docs/images/nav/feature-learn.svg" alt="Teach it your PC: Plug a device in and the socket lands in the slot you picked" width="32%"></picture></a>
<a href="#sizes" title="Mini (squares only), strip (with device names) and the full cluster view. Switch with the buttons on the bar, click to step up, right-click to choose."><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/nav/feature-sizes-dark.svg"><img src="docs/images/nav/feature-sizes.svg" alt="Three sizes: Mini, strip or full cluster view; click to open, right-click to choose" width="32%"></picture></a>
</p>
<p align="center">
<a href="#get-started" title="A yellow border with a warning sign appears when both the device and the socket could go faster, so the cable, adapter or hub is probably the limit."><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/nav/feature-warning-dark.svg"><img src="docs/images/nav/feature-warning.svg" alt="Slow-cable warning: A yellow warning when cable, adapter or hub holds a device back" width="32%"></picture></a>
<a href="#get-started" title="Follows the Windows light or dark mode and switches live. You can also fix it to light or dark."><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/nav/feature-themes-dark.svg"><img src="docs/images/nav/feature-themes.svg" alt="Light and dark: Follows Windows and switches live, or pick one yourself" width="32%"></picture></a>
<a href="#get-started" title="Both are off by default and switched on in Settings (the gear button). Start with Windows needs no admin rights."><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/nav/feature-startup-dark.svg"><img src="docs/images/nav/feature-startup.svg" alt="On top, autostart: Optional: stay above other windows and start with Windows" width="32%"></picture></a>
</p>

<p align="center"><sub>Hover a card for details. The widget updates by itself when you plug or unplug something (F5 refreshes by hand).</sub></p>

<a id="sizes"></a>

### Three sizes

Use the three-button **view switch** on the bar (mini, strip, cluster view), click the widget to step up one size, or right-click and choose **Size**. The choice is saved.

<p align="center">
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/mini-dark.png"><img src="docs/images/mini-light.png" width="500" alt="Mini size: numbered coloured squares in small groups, one square per socket. Example data."></picture>
</p>
<p align="center"><sub><b>Mini</b>: squares only; hover a square for the device, speed and maximum.</sub></p>

<p align="center">
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/strip-dark.png"><img src="docs/images/strip-light.png" width="660" alt="Strip size: numbered coloured squares with the short device names slanted underneath. Example data."></picture>
</p>
<p align="center"><sub><b>Strip</b>: adds the short device name under each square (a COM number comes first for serial adapters).</sub></p>

<p align="center">
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/expanded-dark.png"><img src="docs/images/expanded-light.png" width="100%" alt="Cluster view: one card per socket with port name, connector type, speed now and maximum, a segment bar and the device name, grouped in clusters. Example data."></picture>
</p>
<p align="center"><sub><b>Cluster view</b>: one card per socket. The clusters wrap into rows, so the window stays compact on laptop screens too. All screenshots show example data, not a real PC.</sub></p>

<a id="blink"></a>

### Changes blink

When something is plugged in or pulled out, that socket **blinks for 5 seconds** in every size, so you can see which one it was. It also shows which socket a new hub or adapter went into. Switch it off with **Blink changed sockets** in Settings.

<p align="center">
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/blink-dark.png"><img src="docs/images/blink-light.png" width="100%" alt="Two sockets highlighted with a bright ring in the mini bar and in the cluster view, right after a device was plugged in. Example data."></picture>
</p>
<p align="center"><sub>One frame of the blink: Port 3 and the second VIA port are highlighted in the mini bar and in the cluster view.</sub></p>

<a id="settings"></a>

### Settings and About

The **gear button** on the bar opens a small settings window (also in the right-click menu). **General** has *Always on top*, *Start with Windows* and *Blink changed sockets*. **Appearance** has the theme and the size. **About** shows the version, who made it, the project page, where your settings file lives, and a **Copy info** button that puts the version and system details on the clipboard for a bug report.

<p align="center">
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/settings-general-dark.png"><img src="docs/images/settings-general-light.png" width="31%" alt="Settings, General tab: switches for Always on top, Start with Windows and Blink changed sockets."></picture>
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/settings-appearance-dark.png"><img src="docs/images/settings-appearance-light.png" width="31%" alt="Settings, Appearance tab: theme System, Dark or Light, and size Mini, Strip or Cluster view."></picture>
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/settings-about-dark.png"><img src="docs/images/settings-about-light.png" width="31%" alt="Settings, About tab: logo, name, version, creator, website, settings file and system information."></picture>
</p>
<p align="center"><sub>General, Appearance and About.</sub></p>

---

<a id="get-started"></a>

## 2. 🚀 Get started

<p align="center">
<a href="https://github.com/MomoRC-tech/MoApp-USB-PortInfoBar/releases/latest/download/MoUsb-PortInfo.exe"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/nav/card-step-download-dark.svg"><img src="docs/images/nav/card-step-download.svg" alt="1 · Download: Get MoUsb-PortInfo.exe from Releases" width="32%"></picture></a>
<a href="#first-start"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/nav/card-step-run-dark.svg"><img src="docs/images/nav/card-step-run.svg" alt="2 · Start it: Double-click; SmartScreen: Run anyway" width="32%"></picture></a>
<a href="#arrange"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/nav/card-step-arrange-dark.svg"><img src="docs/images/nav/card-step-arrange.svg" alt="3 · Arrange (optional): Teach it where your sockets are" width="32%"></picture></a>
</p>

<a id="first-start"></a>

> [!TIP]
> No installer and no admin rights are needed. Put `MoUsb-PortInfo.exe` anywhere you like and double-click it. It starts as a small bar; drag it where you want it. The three buttons switch the size and the gear opens **Settings** (always on top, start with Windows, blink, theme). Right-click gives the same options plus **Exit**.

> [!NOTE]
> **Windows may say "Windows protected your PC" the first time.** That is SmartScreen's standard message for any small, new program that has no paid code-signing certificate and has not been downloaded by many people yet. It does not mean a virus was found. Choose **More info → Run anyway**. Below you can see what the app does and check it yourself.

<a id="safe"></a>

<details>
<summary><b>🛡️ Is it safe? What this app does, and how to check</b></summary>

<br>

**What it does**

- Reads USB information from Windows (which devices sit on which ports, link speeds, COM numbers), the same data Device Manager shows. It never writes to a USB device.
- Saves your layout in `%APPDATA%\MoUsb-PortInfo\layout.json`. Nothing else is written to disk.
- Writes to the registry **only** if you switch on *Start with Windows*: one value in your own `HKCU\...\Run` key, removed again when you switch it off.
- Needs **no admin rights**, installs nothing and adds no service or driver.

**What it does not do**

- No network access: the program contains no networking code, collects no data and sends nothing anywhere. The links in *About* open in your normal browser.
- No updater, no telemetry, no ads.

**How to check it yourself**

- **Read the source.** It is plain C# in `src\`, nine small files. The `Native.cs` file holds all Windows calls.
- **Build it yourself.** `build.ps1` compiles it with the compiler that ships with Windows, with no downloads. See [For developers](#developers).
- **Compare the checksum.** Releases from v0.3.0 on list the SHA-256 of the exe. In PowerShell: `Get-FileHash .\MoUsb-PortInfo.exe`. The result must match the one on the release page.
- **Scan it.** Upload the exe to [virustotal.com](https://www.virustotal.com). Tiny unsigned programs sometimes get one or two false alarms from lesser-known scanners; check what the major ones say.
- **Watch it.** Task Manager → Details shows it using almost no CPU, and Resource Monitor → Network shows no connections.

**Why not just sign it?** A code-signing certificate costs money every year and does not remove the first-weeks warning by itself. The exe is therefore not signed; see [Known limits](#limits).

</details>
<a id="arrange"></a>

### Arrange the sockets (optional)

On first start the widget makes one cluster per USB controller. Windows knows each socket's controller and port number, but not where it sits on the case. To match your PC:

1. Open the cluster view and click **Learn port**, or right-click a card and choose **Teach this slot…**.
2. Click the slot you want to fill: a card, a gap, or **+** at the end of a cluster.
3. Plug a device in (or pull one out) at the real socket. The widget sees which socket changed and puts it in that slot. Esc cancels.

Add your own groups with **+ Cluster**, for example "Front panel" or "Rear I/O".

<details>
<summary><b>🎨 What do the colours and marks mean?</b></summary>

<br>

The colour of a square, a speed text or a bar is the speed the device runs at **now**:

| Colour | Speed | USB generation |
|---|---|---|
| grey | 1.5 / 12 Mbps | USB 1.x |
| orange | 480 Mbps | USB 2.0 |
| blue | 5 Gbps | USB 3.2 Gen 1 |
| green | 10 Gbps | USB 3.2 Gen 2 |
| violet | 20 Gbps | USB 3.2 Gen 2x2 |

- **Dashed box:** empty socket.
- **Yellow border with ⚠:** the device and the socket could both go faster, so the cable, adapter or hub is probably the limit.
- **Red:** the port reports an error (not enough power, overcurrent, enumeration failed).
- **`~` before a maximum:** estimated, see below.
- **Segment bar on a card:** five segments (12 Mbps · 480 Mbps · 5 · 10 · 20 Gbps). Filled segments are the speed now; outlined ones show how far the socket could go.

</details>

<details>
<summary><b>🖱️ Right-click options</b></summary>

<br>

- **Widget (any size):** Settings, Size, Always on top, Start with Windows, Blink changed sockets, Theme, Refresh, Exit. In the cluster view, right-click the header or an empty spot.
- **A card:** rename it, set its maximum speed, move it to another cluster, move it left or right, insert a gap, hide it, teach this slot, copy the details.
- **A cluster title:** rename it, set the number of columns, move or delete it. On an automatic cluster (a hub or "Unsorted"), choose **Keep as my cluster** to keep it.
- **Always on top** is off by default. **Start with Windows** adds `MoUsb-PortInfo` to your own Run list (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`); if you move the exe, the option shows as off and choosing it again updates the path.
- **Theme** follows the Windows app mode by default (Settings → Personalization → Colors → Choose your mode).
- Your layout is saved in `%APPDATA%\MoUsb-PortInfo\layout.json` (copied once from the old `UsbPortBar` folder if you used version 0.2). Delete that file to start over.

</details>

<details>
<summary><b>🔎 Where do the numbers come from?</b></summary>

<br>

| Shown | Source |
|---|---|
| Speed now | USB hub driver (`IOCTL_USB_GET_NODE_CONNECTION_INFORMATION_EX` / `_EX_V2`; SuperSpeedPlus lane info for 10/20 Gbps) |
| USB 2 or USB 3 socket, USB-C, internal | Port connector properties (ACPI `_UPC`) and supported protocols |
| One socket = USB 2 + USB 3 port | Companion port data from Windows, including across an on-card hub (VIA VL805) |
| Max 5/10/20 Gbps on root sockets | Known controller chips (VIA VL805, Renesas, ASMedia, Fresco, TI: exact). Otherwise estimated from the controller name ("USB 3.10/3.20" → ~10 Gbps) |
| Max on hub sockets | The hub's own SuperSpeed(+) capability, capped by its uplink speed |
| Refined over time | The fastest speed ever seen on a socket is remembered. A value you set by right-click always wins |
| COM port | Serial port nodes (`(COMx)` in the device name) mapped to their USB device |

</details>

<a id="limits"></a>

<details>
<summary><b>⚠️ Known limits</b></summary>

<br>

- 10/20 Gbps detection and the "seen" refinement are covered by the self-tests with synthetic data, but not yet with a real 10/20 Gbps device (none was available).
- The exe is not code-signed (SmartScreen warning on first start).
- Sockets on an external hub are tied to where the hub is plugged in. Move the hub and they show up as new sockets.
- The maximum for mainboard USB 3 sockets is an estimate (`~`) until a fast device has been seen there or you set it.
- USB4/Thunderbolt tunnelled USB is shown as plain USB, with no USB4 link details.

</details>

---

<a id="developers"></a>

## 3. 🧭 For developers

> [!NOTE]
> Plain C# (WPF, built in code, no XAML) compiled with the compiler that ships with Windows. No SDK, NuGet package or download is needed.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1    # builds bin\MoUsb-PortInfo.exe (about 230 KB)
powershell -ExecutionPolicy Bypass -File .\test.ps1     # self-tests, no USB hardware or window needed
```

<details>
<summary><b>📋 Requirements (to run and to rebuild)</b></summary>

<br>

| Item | Version used |
|---|---|
| OS | Windows 11 Pro 10.0.26300 x64 (Windows 10 should work, not tested) |
| Runtime | .NET Framework 4.8.1 (release key 534296), part of Windows |
| Compiler | `csc.exe` 14.8.10001.0 from `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319` (C# 5), part of Windows |
| References | WPF (PresentationFramework, PresentationCore, WindowsBase, System.Xaml), System.Web.Extensions, System.Core |
| Rights | Normal user, no admin |
| Tested hardware | AMD chipset xHCI (1022:43EE), AMD CPU xHCI (1022:149C), VIA VL805 PCIe card (1106:3483) |

The icon and logo are ready-made in `assets\` (`tools\make-logo.ps1` redraws them) and are built into the exe.

</details>

<details>
<summary><b>🧪 Self-tests</b></summary>

<br>

`test.ps1` runs checks with synthetic data. They cover 10/20 Gbps link decoding, speed classes, the ⚠ rule, the "seen" and user maximums, how learn mode finds the changed socket, which sockets blink after a plug or unplug, how the clusters wrap into rows, and the Theme, size and blink settings of older layout files.

</details>

<details>
<summary><b>🗂️ Files</b></summary>

<br>

- `src\Native.cs`: Win32, SetupAPI and USB IOCTL calls
- `src\Usb.cs`: scans controllers, hubs and ports, merges USB 2/3 halves into sockets, works out the maximum speed
- `src\Layout.cs`: saved clusters, labels and overrides
- `src\Autostart.cs`: "Start with Windows" (per-user Run key)
- `src\MainWindow.cs`: mini, strip and cluster views, view switch, gear button, learn mode, menus, themes
- `src\SettingsWindow.cs`: Settings window with General, Appearance and About
- `src\Logo.cs`: loads the logo built into the exe
- `src\Program.cs`, `src\AssemblyInfo.cs`, `src\app.manifest`: start-up, single instance, version, per-monitor DPI
- `tests\SelfTest.cs`, `test.ps1`: self-tests
- `tools\Dump.cs`: console dump of the USB tree, for debugging
- `tools\make-screenshots.ps1`, `tools\Screenshots.cs`: render the README screenshots from synthetic data into `docs\images\`
- `assets\`, `tools\make-logo.ps1`: app icon and logo (SVG sources in `docs\images\`)
- `tools\make-readme-assets.ps1`: generates the SVG cards and buttons in `docs\images\nav\`

</details>

---

<p align="center"><sub>MIT License, © 2026 MomoRC. See <a href="LICENSE">LICENSE</a>.</sub></p>

<kbd>[⬆️ Back to top](#top)</kbd>
