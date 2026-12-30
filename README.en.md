<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/logo-dark-2.0.3.svg">
  <source media="(prefers-color-scheme: light)" srcset="assets/logo-light-2.0.3.svg">
  <img alt="StenBrowser v2.0.3" src="assets/logo-light-2.0.3.svg" width="560">
</picture>

<br>

**A lightweight portable browser for Windows x64 and Android featuring the bundled Onest font**

*One EXE for Windows and one APK for Android. Workspaces, tab folders and a separate Tor window.*

<br>

[![Version](https://img.shields.io/badge/version-2.0.3-FFCF36?style=for-the-badge&labelColor=20201D)](https://stenanimation.ru/stenbrowser/StenBrowser.exe)
[![Windows](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D4?style=for-the-badge&logo=windows&logoColor=white)](https://stenanimation.ru/stenbrowser/)
[![Android](https://img.shields.io/badge/Android-7.0%2B%20(API%2024%2B)-3DDC84?style=for-the-badge&logo=android&logoColor=white)](#-android-stenbrowserapk)
[![Engine](https://img.shields.io/badge/Engine-WebView2%20%2F%20WebView-00A4EF?style=for-the-badge)](https://developer.microsoft.com/en-us/microsoft-edge/webview2/)
[![Languages](https://img.shields.io/badge/UI-RU%20%7C%20EN%20%7C%20UK%20%7C%20KK%20%7C%20DE-4CAF50?style=for-the-badge)](#-features)

<br>

[**🇷🇺 Русский**](README.md) · [**🇬🇧 English**](README.en.md)

<br>

[⬇️ Download StenBrowser.exe](https://stenanimation.ru/stenbrowser/StenBrowser.exe) · [📱 Android APK](#-requirements--quick-start) · [🌐 Website](https://stenanimation.ru/) · [🔒 Privacy Policy](https://stenanimation.ru/stenbrowser/rules.html) · [📄 Terms of Use](https://stenanimation.ru/stenbrowser/terms.html) · [✉️ Support](mailto:stenbrowser@stenanimation.ru)

</div>

---

## Overview

**StenBrowser v2.0.3** is a complete ground-up browser across desktop and mobile:
- **Windows x64**: rewritten from Electron to native **WPF (.NET Framework 4.8) + Microsoft Edge WebView2**. Ships as a single portable executable (`StenBrowser.exe`), starts fast, and stores all user data strictly locally in `%LOCALAPPDATA%\StenBrowser`.
- **Android 7.0+ (API 24+)** uses the system WebView. Tor requires Android 10+ and a WebView that supports proxy overrides.

### New in 2.0.3

- **Tab management on Windows**
  - **The “Maybe close some?” banner** at 15+ open tabs (threshold adjustable 0–50): offers to prune duplicates, sleeping tabs and “not today” tabs, and shows the freed RAM.
  - **Folders**: tabs from one domain can be collected into a folder (from the banner or the tab context menu); the folder collapses its tabs off the strip, one click pulls them back; saved folders survive restarts; the browser learns your “domain → folder” rules.
  - **Spaces** (planet button on the right of the toolbar, `Ctrl+Space`): a separate window «Какое пространство выбрать?» — spaces are created on the fly (name, icon, color) and each gets its own tabs, folders, theme, wallpaper and search engine. No spaces by default; “Kids” is opt-in with a parental allow-list.
- **On both platforms**, open regular sites and .onion addresses in Tor tabs. Use Ctrl+Alt+T on Windows or the Android menu. Tabs share a session in the Tor window. Tor does not guarantee anonymity.
- **Android** adds workspaces, folders, split view, undo close and new wallpapers.
- **Windows** now uses the accent color for its window icon and restores sidebar colors, workspace shortcuts and folders correctly.

### What's New in v2.0.2

- **Bundled Onest brand font** (400 / 500 / 600 / 700, Latin + Cyrillic) shipped offline on both **Windows** (`src/fonts/`) and **Android** (`assets/fonts/`, native UI + start-page `@font-face`).
- **Android tab animations**: smooth fade + horizontal slide (`190 ms`) when switching tabs, animated chip appearance (`200 ms`) when creating tabs, and animated tab closing.
- **Android start-page wallpapers**: Valley (default), Yellow gradient (adaptive dark text/clock), Dark gradient, or custom gallery image, plus dim scrim levels (`0 / 20 / 34 / 50 / 65%`).
- **Android live search suggestions**: dropdown anchored above or below the address bar, instant local matching across open tabs, bookmarks, shortcuts, and history, plus debounced (`180 ms`) online autocomplete from the active search engine (toggleable in Settings).
- **Unified version `2.0.2`** across Windows and Android (`versionCode 206`).

### Why StenBrowser v2.0.2?

| Feature | v1 (Electron) | v2.0.2 (Windows + Android) |
| --- | --- | --- |
| Platforms | Windows only | **Windows 10/11 x64** & **Android 7.0+ (API 24+)** |
| Distribution | `setup.exe` installer (75.2 MB) | Single `StenBrowser.exe` & `StenBrowser.apk` |
| Engine | Bundled Chromium / Electron | System Edge WebView2 (PC) / Android WebView |
| Typography | System fonts | Bundled **Onest** brand font (offline) |
| Search engines | Google only | Google, Yandex, DuckDuckGo, Bing, Brave + custom template (PC) |
| Appearance | Basic | System / Light / Dark themes, 7 accents, custom wallpaper & dim level |
| DevTools | Separate window | Real Edge DevTools docked in side panel (`F12`, PC) & JS console (Android) |
| Languages & translator | Russian only | 5 UI languages + built-in page translator (13 languages) |
| Plugins | None | AdBlock Lite, Cookie Banner Hider, Dark Reader Lite, `.js`/`.css` & extensions (PC) |
| Updates | Manual | Automatic `version.txt` check & one-click in-place updater (PC) |

---

## ✨ Features

### 🌐 Search & Browsing
- **5 search engines + custom template**: Google, Yandex, DuckDuckGo, Bing, Brave (and custom URLs with `{q}` on PC).
- **Live search suggestions (PC & Android)**: online suggestions from your chosen search engine (debounced, strictly disabled in private tabs) alongside instant local matching across open tabs, bookmarks, shortcuts, and history.
- **Split view (`Ctrl+Shift+S`, PC)**: view two tabs side by side with a draggable divider.
- **Smart favicons (PC)**: memory + disk-cached icons (`%LOCALAPPDATA%\StenBrowser\Favicons`) for tabs, the bookmarks bar, and custom start-page shortcuts (with graceful fallbacks and no external requests in private tabs).

### 🧩 Developer Tools & Extensions (Windows)
- **Real Microsoft Edge DevTools docked (`F12` / `Ctrl+Shift+I`)**: full Chromium DevTools (Elements, Console, Sources, Network, Application) embedded directly inside the resizable right side panel via Win32 `SetParent` / `HwndHost` — keeps state across tab switches and includes a one-click detach button to pop it out into a standalone window.
- **Plugins & extensions (`Ctrl+Shift+E`)**: built-in *AdBlock Lite*, *Cookie Banner Hider*, *Dark Reader Lite*, *Focus Reader*, and *Anti-Copy*; load custom `.js` / `.css` files or unpacked Chrome / Edge extensions.
- **Built-in translator (`Ctrl+Shift+L`)**: in-place page translation preserving layout with instant revert to original (3-tier fallback: Google Translate `googleapis` → `clients5` → MyMemory), plus a dedicated text translation panel.

### 🗂️ Tabs, Local Files & Downloads
- **Polished tabs**: smooth open/switch/close animations, drag-and-drop tabs between windows (PC), tab pinning, audio indicator & mute toggle, reopen closed tabs (`Ctrl+Shift+T`), and drag links onto the strip to open them in a new tab.
- **Local files & "Open With → StenBrowser"**: open HTML, PDF, TXT, MD, JSON, XML, SVG, images, audio, and video via `Ctrl+O`, drag-and-drop, or command-line arguments from Windows Explorer.
- **Improved downloads (`Ctrl+J`)**: progress bar, speed, pause/resume/cancel, and download history (private tabs excluded) — without duplicate Edge popups.
- **Bookmarks & history**: bookmarks bar below the address bar, HTML import/export, up to 1,800 local history entries, and one-click clearing.

### 🎨 Customization, Languages & Auto-Update
- **Bundled Onest font**: static weights 400 / 500 / 600 / 700 with full Latin & Cyrillic coverage bundled directly inside both apps (zero external font requests). On PC they extract to `Runtime\fonts` with a `Segoe UI` fallback.
- **Settings tab (`sten://settings`, `Ctrl+,`)**: System / Light / Dark themes, 7 accent colors, font and corner-radius customization, Valley / Twilight / North / Honey / Graphite or custom wallpaper, clock, greeting, and up to 12 start-page shortcuts.
- **5 UI languages**: instant switching with no restart — Russian, English, Ukrainian, Kazakh, and German.
- **Performance & tab sleeping (PC)**: lazy session restore, automatic background tab sleeping, memory cleanup, and GPU acceleration toggle.
- **Auto-update (PC)**: on startup, StenBrowser checks `https://stenanimation.ru/stenbrowser/version.txt` and displays a sleek top banner whenever the remote version differs from the current build. Clicking **Update now** downloads the new `StenBrowser.exe` with a progress bar, validates the PE (`MZ`) header and size, replaces the running executable, and restarts automatically. Manual checking is also available in *About*.

### 🔒 Privacy & Security
- **Tor window on Windows** opens with `Ctrl+Alt+T`. StenBrowser.exe includes Tor and lyrebird. With an empty bridge list, the browser uses active obfs4 bridges from a local Tor Browser installation by default. You can disable this in Settings → Tor. Choose a separate wallpaper and search engine, and control automatic connection, JavaScript, pop-ups and downloads. Navigation starts only after connection. [Tor cannot guarantee anonymity](https://support.torproject.org/tor-browser/security/using-tb-safely/). StenBrowser lacks some of the protections of the official Tor Browser.
- **Private tabs (`Ctrl+Shift+N` on PC / menu on Android)**: isolated private browsing mode with dark chrome; excluded from history, download history, session restore, and undo-close; online search suggestions and external favicon requests are disabled.
- **Hardened WebView2 defaults (PC)**: `WebMessage` and `HostObjects` disabled, `javascript:` URLs blocked, and local files opened only through explicit user action.
- **Zero telemetry or cloud sync**: settings, bookmarks, plugins, and cached data stay solely on your device.

---

## 📱 Android (`StenBrowser.apk`)

The app uses Android System WebView, AndroidX WebKit, Tor Android and IPtProxy. Public obfs4 bridges come from [Orbot](https://github.com/guardianproject/orbot-android/blob/master/app/src/main/assets/builtin-bridges.json).

- **PC-parity UI**: top tab strip (`S` menu, tab chips with `×`, `+`), pill omnibox (optional bottom bar toggle in Settings), and desktop right toolbar icons on wide screens/tablets (`>= 680dp`).
- **Start page**: portrait-scaled **3×2** shortcut grid with vector brand icons, clock, wallpaper picker (**Valley**, **Yellow gradient** with adaptive dark text, **Dark gradient**, or **custom gallery image**), and adjustable dim scrim (`0 / 20 / 34 / 50 / 65%`).
- **Bundled Onest font**: shipped in `assets/fonts/` for both native UI widgets and the start page via `@font-face`.
- **Tab animations**: animated creation (`200 ms`), switching (`fade + slide`, `190 ms`), and closing.
- **Live search suggestions**: instant local matching (open tabs, bookmarks, shortcuts, non-private history) plus `180 ms` debounced online autocomplete from the selected search engine (toggleable in Settings).
- **Built-in tools**: 5 search engines, 5 UI languages, *AdBlock Lite*, *Cookie Banner Hider*, *Dark Reader Lite*, page translator (13 languages), private tabs, local file viewer, bookmarks, history, downloads, tab switcher, find in page, site info, JS console dialog, fullscreen mode, and session restore.

---

## ⌨️ Keyboard Shortcuts (Windows)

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

### Windows
- **OS**: Windows 10 / 11 (x64)
- **Runtime**: [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) and [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) (preinstalled on most Windows 10/11 systems)

1. Download [**StenBrowser.exe**](https://stenanimation.ru/stenbrowser/StenBrowser.exe).
2. Place it in any writable folder (required for one-click auto-updates).
3. Double-click to launch — no installation required.

### Android
- **OS**: Android 7.0 or newer (API 24+)
- **Runtime**: Android System WebView

1. Download StenBrowser.apk from [Releases](https://github.com/StenAnimation/StenBrowser/releases).
2. Allow installing apps from unknown sources if prompted, then install the APK.

---

## 🛠️ Building from Source

### Windows (`StenBrowser.exe`)

Requires **.NET SDK 8+** and the **.NET Framework 4.8 Developer Pack**:

```powershell
# Install .NET Framework 4.8 Developer Pack (if not installed)
winget install -e --id Microsoft.DotNet.Framework.DeveloperPack_4 --version 4.8

# Standard build → build\StenBrowser.exe
powershell -NoProfile -ExecutionPolicy Bypass -File .\src\build.ps1

# QA test build → build\TestStenBrowser.exe
powershell -NoProfile -ExecutionPolicy Bypass -File .\src\build.ps1 -Test
```

`src/build.ps1` automatically downloads `Microsoft.Web.WebView2 1.0.4443.33` from NuGet, embeds the `Onest` fonts, generates the multi-resolution `StenBrowser.ico` from `src/Mark.txt`, and compiles a **single standalone** `build\StenBrowser.exe` using Roslyn (`csc.dll`).

### Android (`StenBrowser.apk`)

Build with **JDK 25**, **Gradle 9.5.0** and **Android SDK Platform 37.2**. Set ANDROID_HOME to your SDK directory.

```bash
cd android
gradle --no-daemon assembleRelease
# Output APK: android/app/build/outputs/apk/release/app-release.apk
```

The local build uses the compat configuration with ~/.android/debug.keystore. Use your stable app signing key for publication.

---

## 📁 Repository Structure

```text
stenbrowser/
├── assets/
│   ├── logo-light.svg          # Light-mode logo
│   ├── logo-dark.svg           # Dark-mode logo
│   └── icon.svg                # App icon mark
├── src/
│   ├── fonts/                  # Bundled Onest font (Regular/Medium/SemiBold/Bold)
│   ├── App.cs                  # Entry point, version, FaviconCache, 5-language Loc, font extraction
│   ├── Design.cs               # Themes, accents, SVG icons, Onest loader, animations, Bitmap helpers
│   ├── Start.cs                # New tab page, clock, shortcuts with cached favicons
│   ├── HomeDesign.cs
│   ├── TorWindow.cs
│   ├── tor-runtime.zip
│   ├── WebView2Gate.cs
│   ├── Browser.cs              # Window, tabs, DevToolsHost (SetParent), downloads, auto-updater
│   ├── Library.cs              # Side panels, settings tab, plugins, translator, About
│   ├── Suggestions.cs          # Local and live online search suggestions
│   ├── IconMaker.cs            # Multi-size .ico icon generator
│   ├── valley.png              # Default Valley wallpaper
│   └── build.ps1               # Single-file StenBrowser.exe build script
├── android/
│   ├── build.gradle            # Root Gradle config
│   ├── settings.gradle
│   └── app/
│       ├── build.gradle        # minSdk 24, targetSdk 34, versionCode 207
│       └── src/main/
│           ├── AndroidManifest.xml
│           ├── assets/
│           │   ├── fonts/      # Bundled Onest font (Regular/Medium/SemiBold/Bold)
│           │   ├── bridges-obfs4.txt
│           │   └── valley.jpg  # Valley wallpaper for start page
│           ├── java/ru/stenanimation/stenbrowser/
│           │   ├── AppData.java      # Prefs, engines, Loc, suggestUrl(), AdBlock hosts
│           │   ├── UiKit.java        # Onest Typeface loaders, colors, dp/drawables
│           │   ├── StartPage.java    # Start page (3×2 grid, clock, wallpapers, @font-face Onest)
│           │   ├── TorActivity.java
│           │   └── MainActivity.java # Tabs, animations, live suggestions, wallpapers, settings
│           └── res/            # Adaptive & raster launcher icons (mdpi–xxxhdpi), styles, strings
├── test/
│   └── Tests.cs                # Built-in QA test suite (-Test flag)
├── .gitignore
├── README.md                   # Documentation (RU)
└── README.en.md                # Documentation (EN)
```

---

## 🔗 Links & Support

- **Official page**: [stenanimation.ru/stenbrowser](https://stenanimation.ru/stenbrowser/)
- **Direct download (Windows)**: [StenBrowser.exe](https://stenanimation.ru/stenbrowser/StenBrowser.exe)
- **Legal**: [Privacy Policy](https://stenanimation.ru/stenbrowser/rules.html) · [Terms of Use](https://stenanimation.ru/stenbrowser/terms.html)
- **Support email**: [stenbrowser@stenanimation.ru](mailto:stenbrowser@stenanimation.ru) (14:00–21:00)

<div align="center">
<sub>Made with 💛 by StenAnimation · <a href="README.md">Читать на русском</a></sub>
</div>
