# ItzCyrus Macro — NEBULA Edition v1.1.0

Native Windows desktop application built with C# and WPF. No Python runtime and no console window.

## Features

- Animated galaxy / nebula background
- Macro Control, Settings, Crosshair Overlay, Optimizer, Activity Log and About pages (no Dashboard)
- Original BloodLine macro profile retained: right mouse release trigger, DELETE toggle, Q → E → Q → = and 30 ms key-down per key
- Transparent, always-on-top, mouse-click-through Crosshair overlay with several shapes, color presets/custom HEX, size, gap, thickness, opacity and X/Y offset
- Multi-monitor virtual desktop bounds for the crosshair overlay
- Live read-only CPU and physical memory monitor
- Shortcuts to official Windows Game Mode, Graphics, Power, Startup Apps and Storage settings
- Confirmed cleanup limited to the current user's TEMP folder; locked files and reparse points are skipped
- About section with Aparat and Rubika links

## Crosshair overlay notes

The overlay is a standard transparent topmost Windows window; it does not inject code into games, read game memory or bypass anti-cheat. Some games may not display third-party overlays in exclusive fullscreen, and some game rules prohibit them. Check the rules of the game being played.

## Optimizer notes

Optimizer tools are intentionally safe and reversible. They monitor system usage, open supported Windows settings pages, and offer user-confirmed cleanup of the current user's temporary directory. They do not disable Windows security, kill background processes, modify services or edit the registry. No universal FPS increase is guaranteed; results depend on the PC and game.

## Build standalone EXE

The project targets .NET 10 WPF for Windows x64. The published executable is self-contained and single-file.

### GitHub Actions

Each push to main/master or manual workflow dispatch runs **Build Windows EXE**. Open the Actions tab and download the latest successful `ItzCyrusMacro-Windows-x64` artifact. The EXE is inside the artifact.

### Local Windows build

Install the .NET 10 SDK and run:

```powershell
./Build-Windows.ps1
```

Output: `publish/ItzCyrusMacro.exe`

## Official channels

- Aparat: https://aparat.com/ItzCyrus
- Rubika: https://rubika.ir/ItzCyrus
