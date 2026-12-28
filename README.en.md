<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/logo-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="assets/logo-light.svg">
  <img alt="StenBrowser v2.0.1" src="assets/logo-light.svg" width="560">
</picture>

<br>

**A lightweight portable Windows x64 browser built on Microsoft Edge WebView2 and .NET Framework 4.8**

*One standalone `StenBrowser.exe` — no zip archives, no installer, no ads, no admin rights required.*

<br>

[![Version](https://img.shields.io/badge/version-2.0.1-FFCF36?style=for-the-badge&labelColor=20201D)](https://stenanimation.ru/stenbrowser/StenBrowser.exe)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D4?style=for-the-badge&logo=windows&logoColor=white)](https://stenanimation.ru/stenbrowser/)
[![Engine](https://img.shields.io/badge/Engine-WebView2-00A4EF?style=for-the-badge)](https://developer.microsoft.com/en-us/microsoft-edge/webview2/)
[![Build](https://github.com/StenAnimation/stenbrowser-private/actions/workflows/build.yml/badge.svg?style=for-the-badge)](https://github.com/StenAnimation/stenbrowser-private/actions/workflows/build.yml)
[![Languages](https://img.shields.io/badge/UI-RU%20%7C%20EN%20%7C%20UK%20%7C%20KK%20%7C%20DE-4CAF50?style=for-the-badge)](#-features)

<br>

[**🇷🇺 Русский**](README.md) · [**🇬🇧 English**](README.en.md)

<br>

[⬇️ Download StenBrowser.exe](https://stenanimation.ru/stenbrowser/StenBrowser.exe) · [🌐 Website](https://stenanimation.ru/) · [🔒 Privacy Policy](rules.html) · [📄 Terms of Use](terms.html) · [💬 Support](https://t.me/stenbrowser_support_bot)

</div>

---

## Overview

**StenBrowser v2.0.1** is a complete ground-up rewrite moving from Electron to native **WPF (.NET Framework 4.8) + Microsoft Edge WebView2**. It ships as a single portable executable (`StenBrowser.exe`), starts fast, and stores all user data strictly locally in `%LOCALAPPDATA%\StenBrowser`.

### Why StenBrowser v2.0.1?

| Feature | v1 (Electron) | v2.0.1 (WebView2) |
| --- | --- | --- |
| Distribution | `setup.exe` installer (75.2 MB) | Single `StenBrowser.exe` — no zip, no setup |
| Engine | Bundled Chromium / Electron | System Microsoft Edge WebView2 |
| Search engines | Google only | Google, Yandex, DuckDuckGo, Bing, Brave + custom template |
| Appearance | Basic | System / Light / Dark themes, 7 accents, custom fonts & wallpaper |
| DevTools | Separate window | Real Edge DevTools docked in the side panel (`F12`) |
| Languages & translator | Russian only | 5 UI languages + built-in page translator (13 languages) |
| Plugins | None | AdBlock Lite, Dark Reader Lite, custom `.js`/`.css`, Chrome/Edge extensions |
| Updates | Manual | Automatic `version.txt` check & one-click in-place updater |

---

## ✨ Features

### 🌐 Search & Browsing
- **5 search engines + custom template**: Google, Yandex, DuckDuckGo, Bing, Brave, or any custom URL using `{q}`.
- **Live search suggestions**: online suggestions from your chosen search engine (debounced, strictly disabled in private tabs) alongside instant local matching across open tabs, bookmarks, shortcuts, and history.
- **Split view (`Ctrl+Shift+S`)**: view two tabs side by side with a draggable divider.
- **Smart favicons**: memory + disk-cached icons (`%LOCALAPPDATA%\StenBrowser\Favicons`) for tabs, the bookmarks bar, and custom start-page shortcuts (with graceful fallbacks and no external requests in private tabs).

### 🧩 Developer Tools & Extensions
- **Real Microsoft Edge DevTools docked (`F12` / `Ctrl+Shift+I`)**: full Chromium DevTools (Elements, Console, Sources, Network, Application) embedded directly inside the resizable right side panel via Win32 `SetParent` / `HwndHost` — keeps state across tab switches and includes a one-click detach button to pop it out into a standalone window.
- **Plugins & extensions (`Ctrl+Shift+E`)**: built-in *AdBlock Lite*, *Cookie Banner Hider*, *Dark Reader Lite*, *Focus Reader*, and *Anti-Copy*; load custom `.js` / `.css` files or unpacked Chrome / Edge extensions.
- **Built-in translator (`Ctrl+Shift+L`)**: in-place page translation preserving layout with instant revert to original (3-tier fallback: Google Translate `googleapis` → `clients5` → MyMemory), plus a dedicated text translation panel.

### 🗂️ Tabs, Local Files & Downloads
- **Polished tabs**: smooth open/close animations, drag-and-drop tabs between windows, tab pinning, audio indicator & mute toggle, reopen closed tabs (`Ctrl+Shift+T`), and drag links onto the strip to open them in a new tab.
- **Local files & "Open With → StenBrowser"**: open HTML, PDF, TXT, MD, JSON, XML, SVG, images, audio, and video via `Ctrl+O`, drag-and-drop, or command-line arguments from Windows Explorer.
- **Improved downloads (`Ctrl+J`)**: progress bar, speed, pause/resume/cancel, and download history (private tabs excluded) — without duplicate Edge popups.
- **Bookmarks & history**: bookmarks bar below the address bar, HTML import/export, up to 1,800 local history entries, and one-click clearing.

### 🎨 Customization, Languages & Auto-Update
- **Settings tab (`sten://settings`, `Ctrl+,`)**: System / Light / Dark themes, 7 accent colors, font and corner-radius customization, Valley / Honey / Graphite or custom wallpaper, clock, greeting, and up to 12 start-page shortcuts.
- **5 UI languages**: instant switching with no restart — Russian, English, Ukrainian, Kazakh, and German.
- **Performance & tab sleeping**: lazy session restore, automatic background tab sleeping, memory cleanup, and GPU acceleration toggle.
- **Auto-update**: on startup, StenBrowser checks `https://stenanimation.ru/stenbrowser/version.txt` and displays a sleek top banner whenever the remote version differs from the current build. Clicking **Update now** downloads the new `StenBrowser.exe` with a progress bar, validates the PE (`MZ`) header and size, replaces the running executable, and restarts automatically. Manual checking is also available in *About*.

### 🔒 Privacy & Security
- **Private tabs (`Ctrl+Shift+N`)**: isolated `IsInPrivateModeEnabled` WebView2 profile with dark chrome; excluded from history, download history, session restore, and undo-close; online search suggestions and external favicon requests are disabled.
- **Hardened WebView2 defaults**: `WebMessage` and `HostObjects` disabled, `javascript:` URLs blocked, and local files opened only through explicit user action.
- **Zero telemetry or cloud sync**: settings, bookmarks, plugins, and cached favicons stay solely in `%LOCALAPPDATA%\StenBrowser`.

---

## ⌨️ Keyboard Shortcuts

| Shortcut | Action |
| --- | --- |
| `Ctrl+T` / `Ctrl+W` | New tab / close tab |
| `Ctrl+Shift+T` | Reopen closed tab |
| `Ctrl+Shift+S` | Toggle split view (two sites side by side) |
| `Ctrl+Shift+N` | New private tab |
| `Ctrl+Shift+A` | Search open tabs |
| `F12` / `Ctrl+Shift+I` | Real DevTools (docked side panel) |
| `Ctrl+Shift+L` | Translate current page |
| `Ctrl+Shift+E` | Plugins & extensions |
| `Ctrl+O` | Open local file |
| `Ctrl+,` | Settings tab (`sten://settings`) |
| `Ctrl+L` / `Ctrl+K` | Focus address bar |
| `Ctrl+D` / `Ctrl+Shift+B` | Bookmark page / open bookmarks panel |
| `Ctrl+Shift+O` | Toggle bookmarks bar |
| `Ctrl+H` / `Ctrl+J` | History / downloads |
| `Ctrl+F` / `Ctrl+P` | Find in page / print |
| `F11` | Fullscreen mode |

---

## 💻 Requirements & Quick Start

- **OS**: Windows 10 / 11 (x64)
- **Runtime**: [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) and [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) (preinstalled on most Windows 10/11 systems)

1. Download [**StenBrowser.exe**](https://stenanimation.ru/stenbrowser/StenBrowser.exe).
2. Place it in any writable folder (required for one-click auto-updates).
3. Double-click to launch — no installation required.

---

## 🛠️ Building from Source

Building locally on Windows requires **.NET SDK 8+** and the **.NET Framework 4.8 Developer Pack**:

```powershell
# Install .NET Framework 4.8 Developer Pack (if not installed)
winget install -e --id Microsoft.DotNet.Framework.DeveloperPack_4 --version 4.8

# Standard build → build\StenBrowser.exe
powershell -NoProfile -ExecutionPolicy Bypass -File .\src\build.ps1

# QA test build → build\TestStenBrowser.exe
powershell -NoProfile -ExecutionPolicy Bypass -File .\src\build.ps1 -Test
```

`src/build.ps1` automatically downloads `Microsoft.Web.WebView2 1.0.4443.33` from NuGet, generates the multi-resolution `StenBrowser.ico` from `src/Mark.txt`, and compiles a **single standalone** `build\StenBrowser.exe` using Roslyn (`csc.dll`).

CI builds run automatically on GitHub Actions ([`.github/workflows/build.yml`](.github/workflows/build.yml)) on `windows-latest`, attaching `StenBrowser.exe` directly to GitHub Releases on `v*` tags.

---

## 📁 Repository Structure

```text
stenbrowser/
├── assets/
│   ├── logo-light.svg       # Light-mode logo
│   ├── logo-dark.svg        # Dark-mode logo
│   └── icon.svg             # App icon mark
├── src/
│   ├── App.cs               # Entry point, version, FaviconCache, 5-language Loc, URL helpers
│   ├── Design.cs            # Themes, accents, SVG icons, fonts, animations, Bitmap helpers
│   ├── Start.cs             # New tab page, clock, shortcuts with cached favicons
│   ├── Browser.cs           # Window, tabs, DevToolsHost (SetParent), downloads, auto-updater
│   ├── Library.cs           # Side panels, settings tab, plugins, translator, About
│   ├── Suggestions.cs       # Local and live online search suggestions
│   ├── IconMaker.cs         # Multi-size .ico icon generator
│   └── build.ps1            # Single-file StenBrowser.exe build script
├── test/
│   └── Tests.cs             # Built-in QA test suite (-Test flag)
├── .github/workflows/
│   └── build.yml            # Windows CI build for StenBrowser.exe
├── landing-page.html        # StenBrowser v2.0 landing page
├── rules.html               # Privacy Policy (RU)
├── terms.html               # Terms of Use (RU)
├── README.md                # Documentation (RU)
└── README.en.md             # Documentation (EN)
```

---

## 🔗 Links & Support

- **Official page**: [stenanimation.ru/stenbrowser](https://stenanimation.ru/stenbrowser/)
- **Direct download**: [StenBrowser.exe](https://stenanimation.ru/stenbrowser/StenBrowser.exe)
- **Legal**: [Privacy Policy](rules.html) · [Terms of Use](terms.html)
- **Telegram support**: [@stenbrowser_support_bot](https://t.me/stenbrowser_support_bot) (14:00–21:00)

<div align="center">
<sub>Made with 💛 by StenAnimation · <a href="README.md">Читать на русском</a></sub>
</div>
