# USB Port Bar

A small Windows 11 widget that shows every USB socket on the PC, grouped the way the sockets are
physically arranged. For each socket it shows what is plugged in, the speed it runs at now, the
socket's maximum speed and the COM port of serial adapters.

- **Strip (compact):** one coloured square per socket, with the short device name slanted underneath.
  Click it to open the full view, drag it to move, right-click for options.
- **Cluster view (expanded):** one card per socket with port name, COM port or connector type,
  speed now / port maximum, a segment bar (12 Mbps · 480 Mbps · 5 · 10 · 20 Gbps) and the device name.
  Hubs show up as dashed clusters "on Port n".

**Download:** get `UsbPortBar.exe` from the [latest release](https://github.com/MomoRC-tech/MoApp-USB-PortInfoBar/releases/latest)
and start it. You don't need to install anything or have admin rights. The exe is not code-signed, so Windows SmartScreen may
warn the first time: choose **More info → Run anyway**, or build it yourself (see below).

It updates by itself when devices are plugged in or removed (F5 refreshes by hand).

It is a normal window by default, so other windows can cover it. To keep it above other windows,
click **On top** in the cluster view header or right-click the strip and choose **Always on top**.
Click again to turn it off. The choice is saved.

To start the widget when you sign in to Windows, right-click the strip (or the header or an empty spot of the cluster view) and choose
**Start with Windows**. It adds `UsbPortBar` to your own Run list in the registry
(`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, no admin needed) with the path of the exe you started.
If you move the exe, the option shows as off: choose it again to update the path.

**Theme:** light or dark. By default it follows the Windows app mode (Settings → Personalization → Colors → Choose your mode) and
switches at once when Windows does. To fix it, right-click the strip, or the header or an empty spot of the cluster view, and choose
**Theme → System / Dark / Light**. The choice is saved. The speed colours keep their hue in both themes (a little darker
in the light theme so the text stays readable).

## Colours and marks

| Colour | Speed |
|---|---|
| grey | 1.5 / 12 Mbps (USB 1.x) |
| orange | 480 Mbps (USB 2.0) |
| blue | 5 Gbps (USB 3.2 Gen 1) |
| green | 10 Gbps (USB 3.2 Gen 2) |
| violet | 20 Gbps (USB 3.2 Gen 2x2) |

- Dashed box: empty socket.
- Yellow border with ⚠: the device and the socket could both go faster, so the cable, adapter or hub is
  probably the limit.
- `~` before the maximum: estimated (see below).
- Red: the port reports an error (not enough power, overcurrent, enumeration failed).

## Teaching it where the sockets are

Windows knows the controller and port number of each socket but not where it is on the case. On first
start the app makes one cluster per USB controller. A plug-in card like the VIA VL805 has its own
controller, so it gets its own cluster.

1. Open the full view and click **Learn port**, or right-click a card and choose **Teach this slot…**.
2. Click the slot: a card, a gap, or **+** at the end of a cluster.
3. Plug in or unplug any device at the real socket. The app sees which socket changed and puts it in
   that slot. Esc cancels.

Right-click a card to rename it, set its maximum speed, move it to another cluster, move it
left/right, insert a gap or hide it. Right-click a cluster title to rename it, set its number of
columns, move or delete it. **+ Cluster** adds a new one (for example "Front panel" or "Rear I/O").
On an automatic cluster (hub or "Unsorted"), right-click the title and choose **Keep as my cluster**
to keep it.

The layout is saved in `%APPDATA%\UsbPortBar\layout.json`. Delete that file to start over.

## Where the numbers come from

| Shown | Source |
|---|---|
| Speed now | USB hub driver (`IOCTL_USB_GET_NODE_CONNECTION_INFORMATION_EX` / `_EX_V2`; SuperSpeedPlus lane info for 10/20 Gbps) |
| USB 2 or USB 3 socket, USB-C, internal | Port connector properties (ACPI `_UPC`) and supported protocols |
| One socket = USB 2 + USB 3 port | Companion port data from Windows, including across an on-card hub (VIA VL805) |
| Max 5/10/20 Gbps on root sockets | Known controller chips (VIA VL805, Renesas, ASMedia, Fresco, TI: exact). Otherwise estimated from the controller name ("USB 3.10/3.20" → ~10 Gbps) |
| Max on hub sockets | The hub's own SuperSpeed(+) capability, capped by its uplink speed |
| Refined over time | The fastest speed ever seen on a socket is remembered. A value you set by right-click always wins |
| COM port | Serial port nodes (`(COMx)` in the device name) mapped to their USB device |

## Requirements (to run and to rebuild)

| Item | Version used |
|---|---|
| OS | Windows 11 Pro 10.0.26300 x64 (Windows 10 should work, not tested) |
| Runtime | .NET Framework 4.8.1 (release key 534296), part of Windows |
| Compiler | `csc.exe` 14.8.10001.0 from `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319` (C# 5), part of Windows |
| References | WPF (PresentationFramework, PresentationCore, WindowsBase, System.Xaml), System.Web.Extensions, System.Core |
| Rights | Normal user, no admin |
| Tested hardware | AMD chipset xHCI (1022:43EE), AMD CPU xHCI (1022:149C), VIA VL805 PCIe card (1106:3483) |

No SDK, NuGet package or download is needed.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

The result is `bin\UsbPortBar.exe` (about 80 KB, a single file). `build.ps1` also draws `bin\app.ico`.

Self-tests (synthetic data, no USB hardware or window needed). They cover 10/20 Gbps link decoding, speed classes,
the ⚠ rule, the "seen" and user maximums, how learn mode finds the changed socket, and the Theme setting of older layout files:

```powershell
powershell -ExecutionPolicy Bypass -File .\test.ps1
```

## Files

- `src\Native.cs`: Win32, SetupAPI and USB IOCTL calls
- `src\Usb.cs`: scans controllers, hubs and ports, merges USB 2/3 halves into sockets, works out the maximum speed
- `src\Layout.cs`: saved clusters, labels and overrides
- `src\Autostart.cs`: "Start with Windows" (per-user Run key)
- `src\MainWindow.cs`: strip and cluster views, learn mode, menus
- `src\Program.cs`, `src\app.manifest`: start-up, single instance, per-monitor DPI
- `tools\Dump.cs`: console dump of the USB tree, for debugging
- `tests\SelfTest.cs`, `test.ps1`: self-tests

## Known limits

- 10/20 Gbps detection and the "seen" refinement are covered by the self-tests with synthetic data, but not yet with a
  real 10/20 Gbps device (none was available).
- The exe is not code-signed (SmartScreen warning on first start).
- Sockets on an external hub are tied to where the hub is plugged in. Move the hub and they show up as new sockets.
- The maximum for mainboard USB 3 sockets is an estimate (`~`) until a fast device has been seen there or you set it.
- USB4/Thunderbolt tunnelled USB is shown as plain USB, with no USB4 link details.
