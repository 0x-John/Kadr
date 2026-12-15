# Kadr — Screenshot tool for Windows

Kadr is a free, open-source screenshot tool for Windows 10 and 11. Capture screen regions, annotate images, redact sensitive data and save screenshots locally.

[Windows installer](https://github.com/0x-John/Kadr/releases/download/v1.0.0/Kadr-Setup-1.0.0.exe) · [Portable ZIP](https://github.com/0x-John/Kadr/releases/download/v1.0.0/Kadr-1.0.0-portable.zip) · [Source code](https://github.com/0x-John/Kadr/archive/refs/tags/v1.0.0.zip) · [Русский](README.ru.md)

![Kadr screenshot editor with a selected region, arrow, highlight and text](docs/editor.png)

## Take your first screenshot

Press **PrintScreen** and drag to select a region. Use the toolbar to add arrows, shapes, text or highlights. Press **Ctrl+C** to copy or **Ctrl+S** to save as PNG, JPEG or BMP. You can also open an existing image, pin a screenshot above other windows or print it.

Press **X** to redact a region. Use **Cover** for sensitive text. Blur and pixelation can leave details recognizable. Kadr processes screenshots on your computer and has no upload feature.

## Installation

Kadr runs on Windows 10 version 1809 or later and Windows 11, x64, with .NET Framework 4.8.

- **Installer** — quit any running copy from the tray, then run the setup file. Launch at sign-in is optional.
- **Portable** — extract the ZIP and open `Kadr.exe`. Both versions store preferences in `%LOCALAPPDATA%\LocalShot\settings.json` for compatibility.
- **Language** — choose English or Русский under **Settings → Language** and click **Save**. If PrintScreen is taken, choose Ctrl+Shift+S or Ctrl+Alt+S in Settings.

![Kadr language, accent color, capture shortcut and screenshots folder](docs/settings.png)

## Build from source

On Windows with the .NET Framework 4.8 compiler, open PowerShell in the repository root and run

```powershell
.\build.ps1
```

The executable and configuration file are in `dist`. To build the installer, install Inno Setup 7.1 or later with Russian language support and run

```powershell
.\build-installer.ps1 -Iscc 'C:\Program Files (x86)\Inno Setup 7\ISCC.exe'
```

The installer is written to `dist-installer`. The [user guide](Kadr.txt) lists keyboard shortcuts and storage locations. The [test programs](tests) cover editing, menus, language switching, privacy tools and display scaling.

[MIT license](LICENSE.txt)
