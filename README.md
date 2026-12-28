<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/logo-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="assets/logo-light.svg">
  <img alt="StenBrowser v2.0.1" src="assets/logo-light.svg" width="560">
</picture>

<br>

**Лёгкий портативный браузер для Windows x64 на базе Microsoft Edge WebView2 и .NET Framework 4.8**

*Один готовый файл `StenBrowser.exe` — без архивов, без установщика, без рекламы и прав администратора.*

<br>

[![Version](https://img.shields.io/badge/version-2.0.1-FFCF36?style=for-the-badge&labelColor=20201D)](https://stenanimation.ru/stenbrowser/StenBrowser.exe)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D4?style=for-the-badge&logo=windows&logoColor=white)](https://stenanimation.ru/stenbrowser/)
[![Engine](https://img.shields.io/badge/Engine-WebView2-00A4EF?style=for-the-badge)](https://developer.microsoft.com/en-us/microsoft-edge/webview2/)
[![Build](https://github.com/StenAnimation/stenbrowser-private/actions/workflows/build.yml/badge.svg?style=for-the-badge)](https://github.com/StenAnimation/stenbrowser-private/actions/workflows/build.yml)
[![Languages](https://img.shields.io/badge/UI-RU%20%7C%20EN%20%7C%20UK%20%7C%20KK%20%7C%20DE-4CAF50?style=for-the-badge)](#-возможности)

<br>

[**🇷🇺 Русский**](README.md) · [**🇬🇧 English**](README.en.md)

<br>

[⬇️ Скачать StenBrowser.exe](https://stenanimation.ru/stenbrowser/StenBrowser.exe) · [🌐 Сайт](https://stenanimation.ru/) · [🔒 Конфиденциальность](rules.html) · [📄 Соглашение](terms.html) · [✉️ Поддержка](mailto:stenbrowser@stenanimation.ru)

</div>

---

## О проекте

**StenBrowser v2.0.1** — полное переосмысление браузера StenBrowser: переход с тяжёлого Electron на нативный **WPF (.NET Framework 4.8) + Microsoft Edge WebView2**. Приложение распространяется в виде одного исполняемого файла `StenBrowser.exe`, мгновенно запускается и хранит все пользовательские данные локально в `%LOCALAPPDATA%\StenBrowser`.

### Почему StenBrowser v2.0.1?

| Параметр | v1 (Electron) | v2.0.1 (WebView2) |
| --- | --- | --- |
| Поставка и запуск | Установщик `setup.exe` (75,2 МБ) | Один файл `StenBrowser.exe` — без zip и установки |
| Движок | Встроенный Chromium / Electron | Системный Microsoft Edge WebView2 |
| Поисковики | Только Google | Google, Яндекс, DuckDuckGo, Bing, Brave + свой шаблон |
| Темы и оформление | Базовые | Системная / Светлая / Тёмная, 7 акцентов, шрифты, свои обои |
| DevTools | Стандартное окно | Настоящий Edge DevTools, встроенный в боковую панель (`F12`) |
| Языки и перевод | Только русский | 5 языков интерфейса + переводчик страниц (13 языков) |
| Плагины | Не было | AdBlock Lite, Dark Reader Lite, `.js`/`.css`, расширения Chrome/Edge |
| Обновления | Вручную | Автопроверка `version.txt` и обновление в один клик |

---

## ✨ Возможности

### 🌐 Поиск и навигация
- **5 поисковых систем + свой шаблон**: Google, Яндекс, DuckDuckGo, Bing, Brave или произвольный URL с `{q}`.
- **Живые подсказки**: онлайн-предложения от выбранного поисковика (с debounce, полностью отключены в приватных вкладках) + мгновенный локальный поиск по открытым вкладкам, закладкам, ярлыкам и истории.
- **Два сайта рядом (`Ctrl+Shift+S`)**: split-режим с перетаскиваемым разделителем.
- **Умные иконки (favicon)**: кэширование в памяти и на диске (`%LOCALAPPDATA%\StenBrowser\Favicons`) для вкладок, панели закладок и пользовательских ярлыков на стартовой странице (с безопасным fallback, без утечки в приватных вкладках).

### 🧩 Инструменты разработчика и расширения
- **Настоящий Microsoft Edge DevTools сбоку (`F12` / `Ctrl+Shift+I`)**: полноценный Chromium DevTools (Elements, Console, Sources, Network, Application), встроенный в боковую панель окна через Win32 `SetParent` / `HwndHost` — с плавным изменением ширины разделителем, сохранением состояния между вкладками и кнопкой открепления в отдельное окно.
- **Плагины и расширения (`Ctrl+Shift+E`)**: встроенные *AdBlock Lite*, *Cookie Banner Hider*, *Dark Reader Lite*, *Focus Reader*, *Anti-Copy*; подключение своих `.js` / `.css` файлов и распакованных расширений Chrome / Edge.
- **Встроенный переводчик (`Ctrl+Shift+L`)**: перевод страниц прямо на месте с сохранением вёрстки и откатом к оригиналу (трёхступенчатый fallback: Google Translate `googleapis` → `clients5` → MyMemory), плюс отдельная панель перевода текста.

### 🗂️ Вкладки, файлы и загрузки
- **Живые вкладки**: плавные анимации открытия и закрытия, перетаскивание вкладок между окнами, закрепление, индикатор звука, возврат закрытых (`Ctrl+Shift+T`) и открытие перетаскиваемых ссылок в новой вкладке.
- **Локальные файлы и «Открыть с помощью → StenBrowser»**: поддержка HTML, PDF, TXT, MD, JSON, XML, SVG, изображений, аудио и видео через `Ctrl+O`, drag-and-drop или аргументы командной строки из Проводника.
- **Улучшенные загрузки (`Ctrl+J`)**: прогресс-бар, скорость, пауза/возобновление/отмена, история скачиваний (приватные вкладки в неё не пишутся) — без дублирующего всплывающего окна Edge.
- **Закладки и история**: панель закладок под адресной строкой, экспорт/импорт HTML, история до 1800 записей и очистка данных в один клик.

### 🎨 Оформление, локализация и оптимизация
- **Вкладка настроек (`sten://settings`, `Ctrl+,`)**: системная / светлая / тёмная темы, 7 цветовых акцентов, настройка шрифтов и скруглений, фоны «Долина», «Мёд», «Графит» или собственное изображение, часы, приветствие и до 12 ярлыков на стартовой странице.
- **5 языков интерфейса**: моментальное переключение без перезапуска — Русский, English, Українська, Қазақша, Deutsch.
- **Оптимизация и сон вкладок**: ленивое восстановление сессии, автоусыпление неактивных вкладок, очистка ОЗУ и управление аппаратным ускорением.
- **Автообновление**: при запуске браузер сверяет текущую версию с `https://stenanimation.ru/stenbrowser/version.txt` и, если версия отличается, показывает сверху ненавязчивое уведомление с кнопкой **«Обновить сейчас»** (проверка целостности PE-заголовка, прогресс-бар, автоматическая замена и перезапуск). Также доступна ручная проверка в разделе «О браузере».

### 🔒 Приватность и безопасность
- **Приватные вкладки (`Ctrl+Shift+N`)**: отдельный профиль `IsInPrivateModeEnabled`, тёмная тема, без записи в историю, загрузки, сеанс и отмену закрытия; онлайн-подсказки и внешние запросы за favicon в них отключены.
- **Жёсткая изоляция WebView2**: отключены `WebMessage` и `HostObjects`, блокируется схема `javascript:`, локальные файлы открываются только по явному действию пользователя.
- **Без телеметрии и облаков**: профиль, настройки, закладки, плагины и кэш иконок хранятся исключительно в `%LOCALAPPDATA%\StenBrowser`.

---

## ⌨️ Горячие клавиши

| Сочетание | Действие |
| --- | --- |
| `Ctrl+T` / `Ctrl+W` | Новая вкладка / закрыть вкладку |
| `Ctrl+Shift+T` | Вернуть закрытую вкладку |
| `Ctrl+Shift+S` | Два сайта рядом (split-режим) / выйти |
| `Ctrl+Shift+N` | Новая приватная вкладка |
| `Ctrl+Shift+A` | Поиск по открытым вкладкам |
| `F12` / `Ctrl+Shift+I` | Настоящий DevTools (боковая панель) |
| `Ctrl+Shift+L` | Перевести страницу |
| `Ctrl+Shift+E` | Плагины и расширения |
| `Ctrl+O` | Открыть локальный файл |
| `Ctrl+,` | Вкладка настроек (`sten://settings`) |
| `Ctrl+L` / `Ctrl+K` | Перейти к адресной строке |
| `Ctrl+D` / `Ctrl+Shift+B` | Добавить закладку / открыть панель закладок |
| `Ctrl+Shift+O` | Показать / скрыть панель закладок |
| `Ctrl+H` / `Ctrl+J` | История / загрузки |
| `Ctrl+F` / `Ctrl+P` | Найти на странице / печать |
| `F11` | Полноэкранный режим |

---

## 💻 Системные требования и запуск

- **ОС**: Windows 10 / 11 (x64)
- **Среда выполнения**: [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) и [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) (обычно уже установлены в Windows 10/11)

1. Скачайте [**StenBrowser.exe**](https://stenanimation.ru/stenbrowser/StenBrowser.exe).
2. Поместите файл в любую папку с правом записи (чтобы работало автообновление).
3. Запустите двойным кликом — установка не требуется.

---

## 🛠️ Сборка из исходников

Для локальной сборки на Windows понадобятся **.NET SDK 8+** и **.NET Framework 4.8 Developer Pack**:

```powershell
# Установка пакета разработчика .NET Framework 4.8 (если ещё не установлен)
winget install -e --id Microsoft.DotNet.Framework.DeveloperPack_4 --version 4.8

# Обычная сборка → build\StenBrowser.exe
powershell -NoProfile -ExecutionPolicy Bypass -File .\src\build.ps1

# Тестовая сборка с QA-проверками → build\TestStenBrowser.exe
powershell -NoProfile -ExecutionPolicy Bypass -File .\src\build.ps1 -Test
```

Скрипт `src/build.ps1` автоматически скачивает `Microsoft.Web.WebView2 1.0.4443.33` из NuGet, генерирует многоразмерную иконку `StenBrowser.ico` из `src/Mark.txt` и собирает **один автономный файл** `build\StenBrowser.exe` компилятором Roslyn (`csc.dll`).

Сборка также выполняется автоматически в GitHub Actions ([`.github/workflows/build.yml`](.github/workflows/build.yml)) на раннере `windows-latest`, а при создании тега `v*` готовый `StenBrowser.exe` напрямую прикрепляется к GitHub Release.

---

## 📁 Структура репозитория

```text
stenbrowser/
├── assets/
│   ├── logo-light.svg       # Логотип для светлой темы
│   ├── logo-dark.svg        # Логотип для тёмной темы
│   └── icon.svg             # Значок приложения
├── src/
│   ├── App.cs               # Точка входа, версия, FaviconCache, локализация (5 языков), адреса
│   ├── Design.cs            # Темы, акценты, SVG-иконки, шрифты, анимации, декодирование Bitmap
│   ├── Start.cs             # Стартовая страница, часы, ярлыки с кэшированными favicon
│   ├── Browser.cs           # Окно, вкладки, DevToolsHost (SetParent), загрузчик, автообновление
│   ├── Library.cs           # Боковые панели, настройки, плагины, переводчик, «О браузере»
│   ├── Suggestions.cs       # Локальные и живые онлайн-подсказки
│   ├── IconMaker.cs         # Генератор многоразмерной иконки .ico
│   └── build.ps1            # Скрипт сборки в один файл StenBrowser.exe
├── test/
│   └── Tests.cs             # Встроенный QA-набор (флаг -Test)
├── .github/workflows/
│   └── build.yml            # CI-сборка Windows StenBrowser.exe
├── landing-page.html        # Промо-страница StenBrowser v2.0
├── rules.html               # Политика конфиденциальности
├── terms.html               # Пользовательское соглашение
├── README.md                # Документация (RU)
└── README.en.md             # Документация (EN)
```

---

## 🔗 Ссылки и поддержка

- **Официальная страница**: [stenanimation.ru/stenbrowser](https://stenanimation.ru/stenbrowser/)
- **Прямое скачивание**: [StenBrowser.exe](https://stenanimation.ru/stenbrowser/StenBrowser.exe)
- **Документы**: [Политика конфиденциальности](rules.html) · [Пользовательское соглашение](terms.html)
- **Поддержка по почте**: [stenbrowser@stenanimation.ru](mailto:stenbrowser@stenanimation.ru) (14:00–21:00)

<div align="center">
<sub>Сделано с 💛 командой StenAnimation · <a href="README.en.md">Read in English</a></sub>
</div>
