<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/logo-dark-2.0.3.svg">
  <source media="(prefers-color-scheme: light)" srcset="assets/logo-light-2.0.3.svg">
  <img alt="StenBrowser v2.0.3" src="assets/logo-light-2.0.3.svg" width="560">
</picture>

<br>

**Лёгкий портативный браузер для Windows x64 и Android с фирменным шрифтом Onest**

*Один EXE для Windows и APK для Android. Пространства, папки вкладок и отдельное окно Tor.*

<br>

[![Version](https://img.shields.io/badge/version-2.0.3-FFCF36?style=for-the-badge&labelColor=20201D)](https://stenanimation.ru/stenbrowser/StenBrowser.exe)
[![Windows](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D4?style=for-the-badge&logo=windows&logoColor=white)](https://stenanimation.ru/stenbrowser/)
[![Android](https://img.shields.io/badge/Android-7.0%2B%20(API%2024%2B)-3DDC84?style=for-the-badge&logo=android&logoColor=white)](#-android-stenbrowserapk)
[![Engine](https://img.shields.io/badge/Engine-WebView2%20%2F%20WebView-00A4EF?style=for-the-badge)](https://developer.microsoft.com/en-us/microsoft-edge/webview2/)
[![Languages](https://img.shields.io/badge/UI-RU%20%7C%20EN%20%7C%20UK%20%7C%20KK%20%7C%20DE-4CAF50?style=for-the-badge)](#-возможности)

<br>

[**🇷🇺 Русский**](README.md) · [**🇬🇧 English**](README.en.md)

<br>

[⬇️ Скачать StenBrowser.exe](https://stenanimation.ru/stenbrowser/StenBrowser.exe) · [📱 Android APK](#-системные-требования-и-запуск) · [🌐 Сайт](https://stenanimation.ru/) · [🔒 Конфиденциальность](https://stenanimation.ru/stenbrowser/rules.html) · [📄 Соглашение](https://stenanimation.ru/stenbrowser/terms.html) · [✉️ Поддержка](mailto:stenbrowser@stenanimation.ru)

</div>

---

## О проекте

**StenBrowser v2.0.3** — полное переосмысление браузера StenBrowser:
- **Windows x64**: переход с тяжёлого Electron на нативный **WPF (.NET Framework 4.8) + Microsoft Edge WebView2**. Один исполняемый файл `StenBrowser.exe`, мгновенный запуск, все данные хранятся локально в `%LOCALAPPDATA%\StenBrowser`.
- **Android 7.0+ (API 24+)** использует системный WebView. Для Tor требуется Android 10+ и поддержка прокси в WebView.

### Что нового в 2.0.3

- **«Порядок» в Windows**
  - **Плашка «Может закроем?»** при ≥ 15 вкладках (порог настраивается 0–50): предлагает убрать дубликаты, спящие и «не сегодня», показывает выгоду в МБ.
  - **Папки**: вкладки одного домена собираются в папку (с плашки или из контекстного меню вкладки); папка сворачивает вкладки с полосы, обратно — по клику; сохраняется при выходе и возвращается из списка сохранённых папок; браузер запоминает правило «домен → папка».
  - **Пространства** (кнопка-планета справа в панели, `Ctrl+Space`): отдельное окно «Какое пространство выбрать?» — пространства создаются на ходу (имя, иконка, цвет), у каждого свои вкладки, папки, тема, обои и поисковик. По умолчанию пространств нет. «Дети» включается вручную: белый список сайтов + без рекламы.
- **На обеих платформах** доступны вкладки Tor для обычных сайтов и адресов .onion. Откройте окно через Ctrl+Alt+T на Windows или через меню на Android. Вкладки окна используют общий сеанс. Tor не гарантирует полной анонимности.
- **На Android** появились пространства, папки, две страницы рядом, возврат закрытой вкладки и новые обои.
- **На Windows** значок окна следует за акцентом. Исправлены цвета боковых панелей при запуске и сохранение ярлыков и папок в пространствах.

### Что нового в v2.0.2

- **Фирменный шрифт Onest** (400 / 500 / 600 / 700, кириллица + латиница) встроен офлайн в обе версии — **Windows** (`src/fonts/`) и **Android** (`assets/fonts/`, интерфейс + `@font-face` на стартовой странице).
- **Анимации вкладок на Android**: плавное переключение (`fade + slide`, 190 мс) и появление новых вкладок на полосе (200 мс), а также анимация закрытия.
- **Обои стартовой страницы на Android**: «Долина» (по умолчанию), жёлтый градиент (с адаптивным тёмным текстом и часами), тёмный градиент или своё фото из галереи, плюс настройка затемнения (`0 / 20 / 34 / 50 / 65%`).
- **Живые подсказки на Android**: выпадающая панель над или под адресной строкой (в зависимости от её положения), мгновенный локальный поиск по вкладкам, закладкам, ярлыкам и истории + онлайн-автодополнение от выбранного поисковика (debounce 180 мс, можно выключить в настройках).
- **Единая версия `2.0.2`** на ПК и Android (`versionCode 206`).

### Почему StenBrowser v2.0.2?

| Параметр | v1 (Electron) | v2.0.2 (Windows + Android) |
| --- | --- | --- |
| Платформы | Только Windows | **Windows 10/11 x64** и **Android 7.0+ (API 24+)** |
| Поставка и запуск | Установщик `setup.exe` (75,2 МБ) | Один `StenBrowser.exe` и `StenBrowser.apk` |
| Движок | Встроенный Chromium / Electron | Системный Edge WebView2 (ПК) / Android WebView |
| Шрифты | Системные | Встроенный фирменный шрифт **Onest** (офлайн) |
| Поисковики | Только Google | Google, Яндекс, DuckDuckGo, Bing, Brave + свой шаблон (ПК) |
| Темы и оформление | Базовые | Системная / Светлая / Тёмная, 7 акцентов, свои обои и затемнение |
| DevTools | Стандартное окно | Настоящий Edge DevTools в боковой панели (`F12`, ПК) и консоль JS (Android) |
| Языки и перевод | Только русский | 5 языков интерфейса + переводчик страниц (13 языков) |
| Плагины | Не было | AdBlock Lite, Cookie Banner Hider, Dark Reader Lite, `.js`/`.css` и расширения (ПК) |
| Обновления | Вручную | Автопроверка `version.txt` и обновление в один клик (ПК) |

---

## ✨ Возможности

### 🌐 Поиск и навигация
- **5 поисковых систем + свой шаблон**: Google, Яндекс, DuckDuckGo, Bing, Brave (и произвольный URL с `{q}` на ПК).
- **Живые подсказки (ПК и Android)**: онлайн-предложения от выбранного поисковика (с debounce, отключены в приватных вкладках) + мгновенный локальный поиск по открытым вкладкам, закладкам, ярлыкам и истории.
- **Два сайта рядом (`Ctrl+Shift+S`, ПК)**: split-режим с перетаскиваемым разделителем.
- **Умные иконки (favicon, ПК)**: кэширование в памяти и на диске (`%LOCALAPPDATA%\StenBrowser\Favicons`) для вкладок, панели закладок и пользовательских ярлыков на стартовой странице (без утечки в приватных вкладках).

### 🧩 Инструменты разработчика и расширения (Windows)
- **Настоящий Microsoft Edge DevTools сбоку (`F12` / `Ctrl+Shift+I`)**: полноценный Chromium DevTools (Elements, Console, Sources, Network, Application), встроенный в боковую панель окна через Win32 `SetParent` / `HwndHost` — с плавным изменением ширины разделителем, сохранением состояния между вкладками и кнопкой открепления в отдельное окно.
- **Плагины и расширения (`Ctrl+Shift+E`)**: встроенные *AdBlock Lite*, *Cookie Banner Hider*, *Dark Reader Lite*, *Focus Reader*, *Anti-Copy*; подключение своих `.js` / `.css` файлов и распакованных расширений Chrome / Edge.
- **Встроенный переводчик (`Ctrl+Shift+L`)**: перевод страниц прямо на месте с сохранением вёрстки и откатом к оригиналу (трёхступенчатый fallback: Google Translate `googleapis` → `clients5` → MyMemory), плюс отдельная панель перевода текста.

### 🗂️ Вкладки, файлы и загрузки
- **Живые вкладки**: плавные анимации открытия, переключения и закрытия, перетаскивание вкладок между окнами (ПК), закрепление, индикатор звука, возврат закрытых (`Ctrl+Shift+T`) и открытие перетаскиваемых ссылок в новой вкладке.
- **Локальные файлы и «Открыть с помощью → StenBrowser»**: поддержка HTML, PDF, TXT, MD, JSON, XML, SVG, изображений, аудио и видео через `Ctrl+O`, drag-and-drop или аргументы командной строки из Проводника.
- **Улучшенные загрузки (`Ctrl+J`)**: прогресс-бар, скорость, пауза/возобновление/отмена, история скачиваний (приватные вкладки в неё не пишутся) — без дублирующего всплывающего окна Edge.
- **Закладки и история**: панель закладок под адресной строкой, экспорт/импорт HTML, история до 1800 записей и очистка данных в один клик.

### 🎨 Оформление, локализация и оптимизация
- **Фирменный шрифт Onest**: статические начертания 400 / 500 / 600 / 700 с полной поддержкой кириллицы и латиницы встроены прямо в приложение (без обращения к внешним серверам). На ПК извлекаются в `Runtime\fonts` с fallback на `Segoe UI`.
- **Вкладка настроек (`sten://settings`, `Ctrl+,`)**: системная / светлая / тёмная темы, 7 цветовых акцентов, настройка шрифтов и скруглений, фоны «Долина», «Сумерки», «Север», «Мёд», «Графит» или собственное изображение, часы, приветствие и до 12 ярлыков на стартовой странице.
- **5 языков интерфейса**: моментальное переключение без перезапуска — Русский, English, Українська, Қазақша, Deutsch.
- **Оптимизация и сон вкладок (ПК)**: ленивое восстановление сессии, автоусыпление неактивных вкладок, очистка ОЗУ и управление аппаратным ускорением.
- **Автообновление (ПК)**: при запуске браузер сверяет текущую версию с `https://stenanimation.ru/stenbrowser/version.txt` и, если версия отличается, показывает сверху ненавязчивое уведомление с кнопкой **«Обновить сейчас»** (проверка целостности PE-заголовка, прогресс-бар, автоматическая замена и перезапуск). Также доступна ручная проверка в разделе «О браузере».

### 🔒 Приватность и безопасность
- **Окно Tor на Windows** открывается по `Ctrl+Alt+T`. Tor и lyrebird встроены в StenBrowser.exe. Если список мостов пуст, браузер по умолчанию использует активные мосты obfs4 из локальной установки Tor Browser. Это можно отключить в разделе «Настройки → Tor». Здесь же можно выбрать отдельные обои и поисковик, управлять автоподключением, JavaScript, всплывающими окнами и скачиванием файлов. Страницы открываются после подключения. [Tor не гарантирует анонимность](https://support.torproject.org/tor-browser/security/using-tb-safely/). У StenBrowser нет всех защит официального Tor Browser.
- **Приватные вкладки (`Ctrl+Shift+N` на ПК / через меню на Android)**: отдельный приватный режим, тёмная тема, без записи в историю, загрузки, сеанс и отмену закрытия; онлайн-подсказки и внешние запросы за favicon в них отключены.
- **Жёсткая изоляция WebView2 (ПК)**: отключены `WebMessage` и `HostObjects`, блокируется схема `javascript:`, локальные файлы открываются только по явному действию пользователя.
- **Без телеметрии и облаков**: все настройки, закладки, плагины и кэш хранятся исключительно локально на устройстве.

---

## 📱 Android (`StenBrowser.apk`)

Приложение использует Android System WebView, AndroidX WebKit, Tor Android и IPtProxy. Публичные мосты obfs4 взяты из [списка Orbot](https://github.com/guardianproject/orbot-android/blob/master/app/src/main/assets/builtin-bridges.json).

- **Интерфейс в стиле ПК-версии**: верхняя полоса вкладок (`S`-меню, вкладки с `×`, `+`), овальная адресная строка (можно перенести вниз в настройках), адаптивные правые кнопки на планшетах и широких экранах (`>= 680dp`).
- **Стартовая страница**: портретная сетка ярлыков **3×2** с векторными логотипами, часы, выбор обоев (**Долина**, **Жёлтый градиент** с тёмным текстом, **Тёмный градиент** или **своё изображение из галереи**), настройка затемнения (`0 / 20 / 34 / 50 / 65%`).
- **Фирменный шрифт Onest**: встроен в `assets/fonts/` и применяется как в нативных элементах интерфейса, так и внутри стартовой страницы через `@font-face`.
- **Плавные анимации вкладок**: анимация создания, переключения (`fade + slide`, 190 мс) и закрытия вкладок.
- **Живые подсказки**: мгновенный поиск по открытым вкладкам, закладкам, ярлыкам и истории + онлайн-подсказки от выбранного поисковика (debounce 180 мс, переключатель в настройках).
- **Встроенные инструменты**: 5 поисковиков, 5 языков интерфейса, *AdBlock Lite*, *Cookie Banner Hider*, *Dark Reader Lite*, переводчик страниц (13 языков), приватные вкладки, открытие локальных файлов, закладки, история, загрузки, менеджер вкладок, поиск на странице, информация о сайте, JS-консоль, полноэкранный режим и восстановление сессии.

---

## ⌨️ Горячие клавиши (Windows)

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

### Windows
- **ОС**: Windows 10 / 11 (x64)
- **Среда выполнения**: [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) и [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) (обычно уже установлены в Windows 10/11)

1. Скачайте [**StenBrowser.exe**](https://stenanimation.ru/stenbrowser/StenBrowser.exe).
2. Поместите файл в любую папку с правом записи (чтобы работало автообновление).
3. Запустите двойным кликом — установка не требуется.

### Android
- **ОС**: Android 7.0 или новее (API 24+)
- **Среда выполнения**: системный Android System WebView

1. Скачайте StenBrowser.apk из [релизов](https://github.com/StenAnimation/StenBrowser/releases).
2. Разрешите установку из неизвестных источников при первом запуске и установите APK.

---

## 🛠️ Сборка из исходников

### Windows (`StenBrowser.exe`)

Понадобятся **.NET SDK 8+** и **.NET Framework 4.8 Developer Pack**:

```powershell
# Установка пакета разработчика .NET Framework 4.8 (если ещё не установлен)
winget install -e --id Microsoft.DotNet.Framework.DeveloperPack_4 --version 4.8

# Обычная сборка → build\StenBrowser.exe
powershell -NoProfile -ExecutionPolicy Bypass -File .\src\build.ps1

# Тестовая сборка с QA-проверками → build\TestStenBrowser.exe
powershell -NoProfile -ExecutionPolicy Bypass -File .\src\build.ps1 -Test
```

Скрипт `src/build.ps1` автоматически скачивает `Microsoft.Web.WebView2 1.0.4443.33` из NuGet, встраивает шрифты `Onest`, генерирует многоразмерную иконку `StenBrowser.ico` из `src/Mark.txt` и собирает **один автономный файл** `build\StenBrowser.exe` компилятором Roslyn (`csc.dll`).

### Android (`StenBrowser.apk`)

Для сборки используются **JDK 25**, **Gradle 9.5.0** и **Android SDK Platform 37.2**. Укажите путь к SDK в переменной ANDROID_HOME.

```bash
cd android
gradle --no-daemon assembleRelease
# Готовый APK: android/app/build/outputs/apk/release/app-release.apk
```

Для локальной сборки конфигурация compat использует ~/.android/debug.keystore. Для публикации используйте постоянный ключ подписи приложения.

---

## 📁 Структура репозитория

```text
stenbrowser/
├── assets/
│   ├── logo-light.svg          # Логотип для светлой темы
│   ├── logo-dark.svg           # Логотип для тёмной темы
│   └── icon.svg                # Значок приложения
├── src/
│   ├── fonts/                  # Встроенный шрифт Onest (Regular/Medium/SemiBold/Bold)
│   ├── App.cs                  # Точка входа, версия, FaviconCache, локализация (5 языков), шрифты
│   ├── Design.cs               # Темы, акценты, SVG-иконки, шрифт Onest, анимации, Bitmap
│   ├── Start.cs                # Стартовая страница, часы, ярлыки с кэшированными favicon
│   ├── HomeDesign.cs
│   ├── TorWindow.cs
│   ├── tor-runtime.zip
│   ├── WebView2Gate.cs
│   ├── Browser.cs              # Окно, вкладки, DevToolsHost (SetParent), загрузчик, автообновление
│   ├── Library.cs              # Боковые панели, настройки, плагины, переводчик, «О браузере»
│   ├── Suggestions.cs          # Локальные и живые онлайн-подсказки
│   ├── IconMaker.cs            # Генератор многоразмерной иконки .ico
│   ├── valley.png              # Стандартный фон «Долина»
│   └── build.ps1               # Скрипт сборки в один файл StenBrowser.exe
├── android/
│   ├── build.gradle            # Конфигурация Gradle проекта
│   ├── settings.gradle
│   └── app/
│       ├── build.gradle        # minSdk 24, targetSdk 34, versionCode 207
│       └── src/main/
│           ├── AndroidManifest.xml
│           ├── assets/
│           │   ├── fonts/      # Встроенный шрифт Onest (Regular/Medium/SemiBold/Bold)
│           │   ├── bridges-obfs4.txt
│           │   └── valley.jpg  # Обои «Долина» для стартовой страницы
│           ├── java/ru/stenanimation/stenbrowser/
│           │   ├── AppData.java      # Настройки, поисковики, локализация, suggestUrl(), AdBlock
│           │   ├── UiKit.java        # Загрузка шрифта Onest, цвета, dp/drawables
│           │   ├── StartPage.java    # Стартовая страница (3×2, часы, обои, @font-face Onest)
│           │   ├── TorActivity.java
│           │   └── MainActivity.java # Вкладки, анимации, подсказки, обои, меню, настройки
│           └── res/            # Адаптивные и растровые иконки (mdpi–xxxhdpi), стили, строки
├── test/
│   └── Tests.cs                # Встроенный QA-набор (флаг -Test)
├── .gitignore
├── README.md                   # Документация (RU)
└── README.en.md                # Документация (EN)
```

---

## 🔗 Ссылки и поддержка

- **Официальная страница**: [stenanimation.ru/stenbrowser](https://stenanimation.ru/stenbrowser/)
- **Прямое скачивание (Windows)**: [StenBrowser.exe](https://stenanimation.ru/stenbrowser/StenBrowser.exe)
- **Документы**: [Политика конфиденциальности](https://stenanimation.ru/stenbrowser/rules.html) · [Пользовательское соглашение](https://stenanimation.ru/stenbrowser/terms.html)
- **Поддержка по почте**: [stenbrowser@stenanimation.ru](mailto:stenbrowser@stenanimation.ru) (14:00–21:00)

<div align="center">
<sub>Сделано с 💛 командой StenAnimation · <a href="README.en.md">Read in English</a></sub>
</div>
