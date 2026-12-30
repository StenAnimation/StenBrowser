using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.Core;

[assembly:AssemblyTitle("StenBrowser")]
[assembly:AssemblyProduct("StenBrowser")]
[assembly:AssemblyDescription("Браузер StenBrowser")]
[assembly:AssemblyVersion("2.0.3.0")]
[assembly:AssemblyFileVersion("2.0.3.0")]

namespace StenBrowser {
 static class Boot {
    public const string CurrentVersion = "2.0.3";
    public static string FontsDir { get; private set; } = "";
    public const string UpdateVersionUrl = "https://stenanimation.ru/stenbrowser/version.txt";
    public const string UpdateExeUrl = "https://stenanimation.ru/stenbrowser/StenBrowser.exe";
    public static string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StenBrowser");
    public static string[] StartupArgs = new string[0];
    public static byte[] Bytes(string id) {
        using (var s=typeof(Boot).Assembly.GetManifestResourceStream(id))
        using (var b=new MemoryStream()) { s.CopyTo(b); return b.ToArray(); }
    }
    public static string Text(string id) {return Encoding.UTF8.GetString(Bytes(id)).TrimStart('\uFEFF');}
    [STAThread] public static void Main(string[] args) {
        StartupArgs=args??new string[0];
        try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch {}
        AppDomain.CurrentDomain.AssemblyResolve += (sender,e) => {
            var name=new AssemblyName(e.Name).Name;
            if (name=="Microsoft.Web.WebView2.Core" || name=="Microsoft.Web.WebView2.Wpf") return Assembly.Load(Bytes(name+".dll"));
            return null;
        };
        try {
#if QA
            Root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Profiles",Guid.NewGuid().ToString("N"));
#endif
            Directory.CreateDirectory(Root);
            var loader=Path.Combine(Root,"Runtime","1.0.4443.33");
            Directory.CreateDirectory(loader);
            var file=Path.Combine(loader,"WebView2Loader.dll");
            var bytes=Bytes("loader");
            if (!File.Exists(file) || !File.ReadAllBytes(file).SequenceEqual(bytes)) {
                string temp=file+"."+Guid.NewGuid().ToString("N");
                File.WriteAllBytes(temp,bytes);
                if(File.Exists(file)) File.Replace(temp,file,null); else File.Move(temp,file);
            }
            // Extract bundled Onest logo font files for WPF FontFamily
            try {
                var fdir=Path.Combine(Root,"Runtime","fonts");
                Directory.CreateDirectory(fdir);
                var fmap=new[]{("font_onest_400","Onest-Regular.ttf"),("font_onest_500","Onest-Medium.ttf"),("font_onest_600","Onest-SemiBold.ttf"),("font_onest_700","Onest-Bold.ttf")};
                foreach(var fm in fmap) {
                    var fb=Bytes(fm.Item1);
                    if(fb!=null && fb.Length>0) {
                        var fp=Path.Combine(fdir,fm.Item2);
                        if(!File.Exists(fp) || !File.ReadAllBytes(fp).SequenceEqual(fb)) File.WriteAllBytes(fp,fb);
                    }
                }
                FontsDir=fdir;
            } catch {}
            Run(loader);
        } catch(Exception ex) {
#if QA
            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"failure.txt"),ex.ToString());
#else
            MessageBox.Show("Не удалось запустить StenBrowser.\n\n"+ex.GetBaseException().Message,"StenBrowser",MessageBoxButton.OK,MessageBoxImage.Error);
#endif
        }
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Run(string loader) {
        CoreWebView2Environment.SetLoaderDllFolderPath(loader);
        CultureInfo.CurrentUICulture=CultureInfo.GetCultureInfo("ru-RU");
        var app=new Application();
        app.ShutdownMode=ShutdownMode.OnExplicitShutdown;
        ToolTipService.ShowDurationProperty.OverrideMetadata(typeof(FrameworkElement),new FrameworkPropertyMetadata(8000));
        if(!WebView2Gate.IsInstalled(out _, out bool wvBroken)) {
            if(!WebView2Gate.ShowSetupDialog(wvBroken)) {
                app.Shutdown();
                return;
            }
        }
        app.ShutdownMode=ShutdownMode.OnLastWindowClose;
#if QA
        if(StartupArgs.Contains("--dark-start"))new Preferences{AppTheme=1,AccentIndex=3}.Save();
#endif
        var first=new Browser(null,StartupArgs);
        app.Run(first);
    }
 }

 public sealed class Link {
    public string Name {get;set;}
    public string Url {get;set;}
    public string Kind {get;set;}
    public long When {get;set;}
    public Link() {}
    public Link(string name,string url,string kind="") { Name=name;Url=url;Kind=kind;When=DateTime.Now.Ticks; }
 }

 public sealed class DownloadRecord {
    public string Name {get;set;}
    public string Path {get;set;}
    public string Url {get;set;}
    public long Size {get;set;}
    public long When {get;set;}
    public bool Completed {get;set;}
    public DownloadRecord() {}
 }

 public sealed class PluginItem {
    public string Id {get;set;}
    public string Name {get;set;}
    public string FilePath {get;set;}
    public bool IsCss {get;set;}
    public bool Enabled {get;set;}=true;
    public PluginItem() {}
 }

 static class Loc {
    public static readonly (string Code,string Name,string Culture)[] Languages = {
        ("ru","Русский","ru-RU"),
        ("en","English","en-US"),
        ("uk","Українська","uk-UA"),
        ("kk","Қазақша","kk-KZ"),
        ("de","Deutsch","de-DE"),
    };
    public static readonly (string Code,string Name)[] TranslateLanguages = {
        ("ru","Русский"),
        ("en","English"),
        ("uk","Українська"),
        ("kk","Қазақша"),
        ("de","Deutsch"),
        ("es","Español"),
        ("fr","Français"),
        ("it","Italiano"),
        ("pl","Polski"),
        ("tr","Türkçe"),
        ("zh-CN","中文"),
        ("ja","日本語"),
        ("ko","한국어"),
    };
    public static string Current="ru";
    static readonly Dictionary<string,Dictionary<string,string>> Dict=new Dictionary<string,Dictionary<string,string>> {
        ["en"]=new Dictionary<string,string> {
            ["new_tab"]="New tab",["private_tab"]="Private tab",["settings"]="Settings",
            ["bookmarks"]="Bookmarks",["history"]="History",["downloads"]="Downloads",
            ["tabs"]="Tabs",["plugins"]="Plugins",["translator"]="Translator",["devtools"]="DevTools",["about"]="About",
            ["search_placeholder"]="Search, web address or file path",
            ["home_search_placeholder"]="Enter search query, URL or file path",
            ["open_file"]="Open file",["customize"]="Customize",
            ["back"]="Back",["forward"]="Forward",["reload"]="Reload",["stop"]="Stop loading",["home"]="Home",
            ["split"]="Split view",["menu"]="StenBrowser Menu",
            ["new_window"]="New window",["reopen_tab"]="Reopen closed tab",["all_tabs"]="All tabs",
            ["show_bookmarks_bar"]="Show bookmarks bar",["hide_bookmarks_bar"]="Hide bookmarks bar",
            ["dark_theme"]="Dark theme",["light_theme"]="Light theme",["system_theme"]="System",
            ["fullscreen"]="Full screen",["print"]="Print",["translate_page"]="Translate page",
            ["show_original"]="Show original",["translating"]="Translating…",
            ["close"]="Close",["search"]="Search",["clear_history"]="Clear history",["clear_done"]="Clear completed",
            ["open_computer_file"]="Open file from computer…",["cancel"]="Cancel",["pause"]="Pause",["resume"]="Resume",
            ["open"]="Open",["show_folder"]="Show in folder",["open_in_tab"]="Open in tab",
            ["completed"]="Completed",["interrupted"]="Interrupted",["downloading"]="Downloading…",["paused"]="Paused",
            ["add"]="Add",["pin_tab"]="Pin tab",["unpin_tab"]="Unpin tab",["duplicate"]="Duplicate",
            ["move"]="Move",["copy_url"]="Copy URL",["close_right"]="Close tabs to the right",["close_others"]="Close other tabs",
            ["close_tab"]="Close tab",["general"]="General",["appearance"]="Appearance",["customization"]="Customization",
            ["optimization"]="Optimization",["privacy"]="Privacy",["files"]="Downloads & Files",
            ["search_settings"]="Search all settings…",["language"]="Interface language",
            ["greeting_morning"]="Good morning",["greeting_day"]="Good afternoon",["greeting_evening"]="Good evening",["greeting_night"]="Good night",
            ["private_hint"]="StenBrowser does not save browsing history from this tab.",
            ["find_btn"]="Search",["pick_engine"]="Choose search engine",
            ["translate_to"]="Translate to",["translate_now"]="Translate",["quick_translate"]="Quick text translator",
            ["enter_text"]="Enter text to translate…",
            ["bookmark_tip"]="Add bookmark",["bookmark_rm_tip"]="Remove bookmark",
            ["plugins_hint"]="Built-in plugins, custom JS/CSS scripts and Chrome/Edge extensions.",
            ["tab_sleeping"]="Sleeping · saving RAM",["tab_deferred"]="Deferred · click to launch",
            ["recently_closed"]="Recently closed",
            ["copy"]="Copy",["remove"]="Remove",["save_file"]="Save file",["ui_language"]="Interface language",
            ["text_translator"]="Quick text translator",["nothing_to_translate"]="Nothing to translate",
            ["translated_ok"]="Translated",["translate_failed"]="Translation failed",
            ["plugins_builtin"]="Built-in plugins",["plugins_custom"]="Custom JS / CSS plugins",
            ["dl_cancel_confirm"]="Cancel download?",["dl_done"]="Completed",["dl_file"]="File",
            ["dl_folder"]="Show in folder",["dl_hint"]="Click a file to open or reveal it in Explorer.",
            ["dl_history"]="Download history",["dl_interrupted"]="Interrupted",["dl_open_tab"]="Open in tab",
            ["dl_pause"]="Pause",["dl_paused"]="Paused",["dl_resume"]="Resume",
            ["restore_win"]="Restore",
            ["maximize_win"]="Maximize",
            ["minimize_win"]="Minimize",
            ["close_app"]="Close StenBrowser",
            ["tabs_list"]="Tabs list",
            ["zoom_label"]="Zoom",
            ["zoom_in"]="Zoom in",
            ["zoom_out"]="Zoom out",
            ["zoom_reset"]="Reset",
            ["exit_split"]="Exit split view",
            ["sound"]="Sound",
            ["mute"]="Mute",
            ["unmute"]="Unmute",
            ["launch_tab"]="Launch tab",
            ["move_left"]="Left",
            ["move_right"]="Right",
            ["move_start"]="To start",
            ["move_end"]="To end",
            ["to_new_window"]="To new window",
            ["to_window"]="To window",
            ["move_up"]="Move up",
            ["move_down"]="Move down",
            ["detach_window"]="Move to new window",
            ["open_in_new_tab"]="Open in new tab",
            ["edit"]="Edit",
            ["delete_bookmark"]="Delete bookmark",
            ["bookmarks_bar_empty"]="Drag a link here or click ☆ in the address bar",
            ["add_shortcut"]="Add shortcut",
            ["to_tab"]="Switch to tab",
            ["bookmark"]="Bookmark",
            ["shortcut"]="Shortcut",
            ["history_item"]="History",
            ["launch_all"]="Launch all",
            ["show_panel"]="Show bar",
            ["hide_panel"]="Hide bar",
            ["export"]="Export",
            ["import"]="Import",
            ["no_matches"]="No matches. Try a different name or URL.",
            ["history_empty"]="Visited pages will appear here.",
            ["marks_empty"]="Click the star in the address bar or drag a link onto the bookmarks bar.",
            ["downloads_empty"]="No downloads in this session yet.",
            ["clear_history_confirm"]="Delete all StenBrowser history entries? Bookmarks will be kept.",
            ["pin_name"]="Name",
            ["pin_name_ph"]="For example, Mail",
            ["pin_url"]="Website URL",
            ["pin_url_err"]="Enter a valid website address, e.g. example.com",
            ["save"]="Save",
            ["window_word"]="Window",
            ["file_word"]="File",
            ["new_tab_short"]="+ Tab",
            ["inspect_side"]="Inspect (side panel)",
            ["devtools_detach"]="Detach DevTools to separate window",
            ["devtools_need_page"]="Open any webpage to use DevTools.",
            ["devtools_loading"]="Opening DevTools…",
            ["devtools_open_prompt"]="DevTools is not open for this tab yet.",
            ["devtools_open_tab"]="Open DevTools for this tab",
            ["devtools_embed_failed"]="Could not dock the DevTools window automatically.",
            ["devtools_side_suffix"]=" (docked)",
            ["update_available"]="New version available: StenBrowser {0} (you have {1})",
            ["update_now"]="Update now",
            ["update_downloading"]="Downloading update… {0}%",
            ["update_installing"]="Installing update and restarting…",
            ["update_check"]="Check for updates",
            ["update_checking"]="Checking…",
            ["update_latest"]="You have the latest version ({0}).",
            ["update_error"]="Update failed: {0}",
            ["update_readonly"]="Cannot write to the StenBrowser folder. Move StenBrowser.exe to a writable folder or download manually.",
            ["loading"]="Loading…",
            ["not_loaded"]="Not loaded",
            ["error_open_page"]="Could not open page",
            ["retry"]="Retry",
            ["open_in_app"]="Open in default app",
            ["try_open_in_browser"]="Try opening in browser",
            ["local_file_tip"]="Local file on computer",
            ["https_tip"]="Secure HTTPS connection",
            ["check_url_tip"]="Check the website address",
            ["search_tip"]="Search",
            ["settings_tip"]="StenBrowser Settings",
            ["confirm_close_prefix"]="Close StenBrowser and all open tabs (",
            ["confirm_close_suffix"]=")?",
            ["tab_abbr"]="tabs",
            ["ext_section"]="Chrome / Edge Extensions",
            ["ext_hint"]="Load an unpacked extension folder containing manifest.json.",
            ["ext_add"]="Load extension folder…",
            ["plugins_live_hint"]="CSS/JS plugin changes apply immediately to open tabs and on reload.",
            ["plugins_custom_empty"]="You can add your own .js or .css plugin files.",
            ["plugins_add_js"]="+ Add .js / .css",
            ["set_show_translator"]="Show translator button in toolbar",
            ["set_show_translator_desc"]="Built-in page & text translator (Ctrl+Shift+L)",
            ["set_search_default"]="Default search engine",
            ["set_search_custom"]="Custom search URL (optional, use {q})",
            ["set_search_custom_ph"]="e.g. https://example.com/search?q={q}",
            ["set_sug_local"]="Suggestions in address bar and start page",
            ["set_sug_local_desc"]="Open tabs, bookmarks, shortcuts and history",
            ["set_sug_online"]="Live online search suggestions",
            ["set_sug_online_desc"]="Fetched from selected engine (disabled in private tabs)",
            ["set_startup"]="On startup",
            ["set_startup_new"]="Open a new tab",
            ["set_startup_restore"]="Restore previous tabs",
            ["set_startup_url"]="Open a specific page",
            ["set_theme"]="Color theme",
            ["set_accent"]="Accent color",
            ["set_corners"]="Corner rounding",
            ["set_font"]="Interface font",
            ["set_scale"]="Interface scale",
            ["set_wallpaper"]="New tab wallpaper",
            ["set_wallpaper_pick"]="Choose custom image…",
            ["set_wallpaper_dim"]="Wallpaper dimming",
            ["set_home_elements"]="Start page elements",
            ["set_show_clock"]="Show clock",
            ["set_clock_24"]="24-hour clock format",
            ["set_show_sec"]="Show seconds",
            ["set_show_greeting"]="Show greeting",
            ["set_custom_greeting"]="Custom greeting text",
            ["set_show_shortcuts"]="Show site shortcuts",
            ["set_toolbar"]="Toolbar",
            ["set_show_home"]="Home button",
            ["set_show_bookmarks"]="Bookmarks bar",
            ["set_show_openfile"]="Open file button",
            ["set_show_loading"]="Loading bar",
            ["set_compact_tabs"]="Compact tabs",
            ["set_always_close"]="Always show close button on tabs",
            ["set_tab_width"]="Tab width",
            ["set_zoom_default"]="Default page zoom",
            ["set_tabs_behavior"]="Tab behavior",
            ["set_open_next"]="Open new tabs next to active tab",
            ["set_switch_new"]="Switch to newly opened tab",
            ["set_confirm_close"]="Confirm when closing multiple tabs",
            ["set_open_files_new"]="Open local files in a new tab",
            ["set_perf"]="Performance & Memory",
            ["set_animations"]="Smooth UI animations",
            ["set_lazy_restore"]="Lazy-load restored tabs on startup",
            ["set_auto_sleep"]="Sleep inactive tabs",
            ["set_hw_accel"]="Hardware acceleration (GPU)",
            ["set_mute_bg"]="Auto-mute background tabs",
            ["set_free_ram"]="Free memory now",
            ["set_tracking"]="Tracking prevention",
            ["set_save_history"]="Save browsing history",
            ["set_autofill"]="Autofill forms",
            ["set_save_pwd"]="Offer to save passwords",
            ["set_scripts"]="Allow JavaScript on websites",
            ["set_popups"]="Block pop-up windows",
            ["set_statusbar"]="Show link URL on hover",
            ["set_devtools"]="Enable DevTools (F12)",
            ["set_clear_exit"]="Clear history on exit",
            ["set_clear_data"]="Clear browsing data",
            ["set_dl_folder"]="Downloads folder",
            ["set_choose_folder"]="Choose folder…",
            ["set_default"]="Default",
            ["set_open_folder"]="Open folder",
            ["set_ask_dl"]="Ask where to save each file",
            ["set_open_dl_start"]="Open downloads panel when starting",
            ["set_profile"]="Profile & Data",
            ["set_profile_folder"]="Profile folder",
            ["set_reset"]="Reset settings to defaults",
            ["set_not_found"]="No settings found:",
            ["tabs_and_windows"]="Tabs & Windows",
            ["system_downloads"]="System Downloads folder",
            ["set_show_logo"]="Show the StenBrowser logo",
            ["set_show_date"]="Show date below clock",
            ["set_shortcut_labels"]="Show shortcut names",
            ["set_home_motion"]="Animate the sky",
            ["wall_valley"]="Valley",
            ["wall_honey"]="Honey",
            ["wall_graphite"]="Graphite",
            ["wall_custom"]="Custom",
            ["wall_dusk"]="Twilight",
            ["wall_north"]="North",
            ["wall_same"]="Same as home",
            ["tor_anonymity"]="Full anonymity",
            ["tor_connect"]="Connect",
            ["tor_configure"]="Tor settings",
            ["tor_missing"]="tor.exe not found",
            ["tor_failed"]="Connection failed",
            ["tor_connect_first"]="Connect to Tor to browse",
            ["tor_local_bridges"]="Use active obfs4 bridges from local Tor Browser when the list is empty",
            ["tor_auto"]="Connect when opening the Tor window",
            ["tor_downloads"]="Block file downloads",
            ["tor_blocked"]="Download blocked",
            ["tor_title"]="Tor",["tor_desc"]="The Tor window uses a separate private profile. Search suggestions and regular history are disabled.",
            ["tor_disclaimer"]="StenBrowser lacks Tor Browser’s fingerprinting defenses. Sites may recognize your device.",
            ["tor_path"]="Path to tor.exe",["tor_path_hint"]="Leave blank to use the built-in Tor client.",
            ["tor_browse"]="Pick tor.exe…",["tor_detect"]="Check",
            ["tor_found"]="tor.exe found: {0}",["tor_not_found"]="tor.exe not found. Clear the path to use built-in Tor.",
            ["tor_lyrebird"]="The bridge list uses obfs4 bridges — install lyrebird.exe next to tor.exe (bundled in Tor Expert Bundle) or remove the obfs4 bridges.",
            ["tor_bridge_type"]="snowflake and meek bridges need their own helper programs, which are not bundled — please use obfs4 or plain bridges instead.",
            ["tor_bridges"]="Bridges, one per line (optional)",
            ["tor_bridges_hint"]="Tor blocked by your ISP? Paste bridges from bridges.torproject.org. obfs4 bridges need lyrebird.exe next to tor.exe (from the Expert Bundle). Example: obfs4 192.0.2.1:443 6Ed8… cert=AbCd123… iat-mode=0",
            ["tor_open"]="Open Tor window",["tor_window_title"]="Tor",
            ["tor_status_idle"]="Ready to start",["tor_status_starting"]="Starting Tor…",
            ["tor_status_connecting"]="Connecting to Tor… {0}%",["tor_status_ready"]="Tor is connected",
            ["tor_status_error"]="Tor failed to start: {0}",["tor_exited"]="Tor exited (code {0})",
            ["tor_new_identity"]="New identity",["tor_identity_done"]="New circuit requested",["tor_identity_fail"]="Could not switch identity",
            ["tor_home_title"]="StenBrowser Tor",["tor_home_sub"]="Tor cannot guarantee anonymity. Signing in can identify you.",
            ["tor_go"]="Go",["tor_search"]="Search via DuckDuckGo .onion",["tor_search_hint"]="Search, enter a URL or .onion address",
        },
        ["uk"]=new Dictionary<string,string> {
            ["new_tab"]="Нова вкладка",["private_tab"]="Приватна вкладка",["settings"]="Налаштування",
            ["bookmarks"]="Закладки",["history"]="Історія",["downloads"]="Завантаження",
            ["tabs"]="Вкладки",["plugins"]="Плагіни",["translator"]="Перекладач",["devtools"]="DevTools",["about"]="Про браузер",
            ["search_placeholder"]="Пошук, адреса сайту або шлях до файлу",
            ["home_search_placeholder"]="Введіть запит, адресу сайту або шлях до файлу",
            ["open_file"]="Відкрити файл",["customize"]="Налаштувати",
            ["back"]="Назад",["forward"]="Вперед",["reload"]="Оновити",["stop"]="Зупинити",["home"]="На головну",
            ["split"]="Два сайти поруч",["menu"]="Меню StenBrowser",
            ["new_window"]="Нове вікно",["reopen_tab"]="Повернути закриту вкладку",["all_tabs"]="Усі вкладки",
            ["show_bookmarks_bar"]="Показати панель закладок",["hide_bookmarks_bar"]="Сховати панель закладок",
            ["dark_theme"]="Темна тема",["light_theme"]="Світла тема",["system_theme"]="Системна",
            ["fullscreen"]="На весь екран",["print"]="Друк",["translate_page"]="Перекласти сторінку",
            ["show_original"]="Показати оригінал",["translating"]="Переклад…",
            ["close"]="Закрити",["search"]="Пошук",["clear_history"]="Очистити історію",["clear_done"]="Прибрати завершені",
            ["open_computer_file"]="Відкрити файл з комп’ютера…",["cancel"]="Скасувати",["pause"]="Пауза",["resume"]="Продовжити",
            ["open"]="Відкрити",["show_folder"]="Показати в папці",["open_in_tab"]="У вкладці",
            ["completed"]="Завантажено",["interrupted"]="Перервано",["downloading"]="Завантаження…",["paused"]="Пауза",
            ["add"]="Додати",["pin_tab"]="Закріпити вкладку",["unpin_tab"]="Відкріпити вкладку",["duplicate"]="Дублювати",
            ["move"]="Перемістити",["copy_url"]="Копіювати адресу",["close_right"]="Закрити вкладки праворуч",["close_others"]="Закрити інші вкладки",
            ["close_tab"]="Закрити вкладку",["general"]="Основні",["appearance"]="Зовнішній вигляд",["customization"]="Кастомізація",
            ["optimization"]="Оптимізація",["privacy"]="Приватність",["files"]="Завантаження та файли",
            ["search_settings"]="Пошук по всіх налаштуваннях…",["language"]="Мова інтерфейсу",
            ["greeting_morning"]="Доброго ранку",["greeting_day"]="Добрий день",["greeting_evening"]="Добрий вечір",["greeting_night"]="Доброї ночі",
            ["private_hint"]="StenBrowser не зберігає історію цієї вкладки.",
            ["find_btn"]="Знайти",["pick_engine"]="Обрати пошуковик",
            ["translate_to"]="Перекласти на",["translate_now"]="Перекласти",["quick_translate"]="Швидкий перекладач тексту",
            ["enter_text"]="Введіть текст для перекладу…",
            ["bookmark_tip"]="Додати закладку",["bookmark_rm_tip"]="Прибрати закладку",
            ["plugins_hint"]="Вбудовані плагіни, власні JS/CSS скрипти та розширення Chrome/Edge.",
            ["tab_sleeping"]="Спить · економія ОЗП",["tab_deferred"]="Відкладена · натисніть, щоб запустити",
            ["recently_closed"]="Нещодавно закриті",
            ["copy"]="Копіювати",["remove"]="Прибрати",["save_file"]="Зберегти файл",["ui_language"]="Мова інтерфейсу",
            ["text_translator"]="Швидкий перекладач тексту",["nothing_to_translate"]="Немає тексту",
            ["translated_ok"]="Перекладено",["translate_failed"]="Помилка перекладу",
            ["plugins_builtin"]="Вбудовані плагіни",["plugins_custom"]="Власні JS / CSS плагіни",
            ["dl_cancel_confirm"]="Скасувати завантаження?",["dl_done"]="Завантажено",["dl_file"]="Файл",
            ["dl_folder"]="Показати в папці",["dl_hint"]="Натисніть на файл, щоб відкрити або показати його в папці.",
            ["dl_history"]="Історія завантажень",["dl_interrupted"]="Перервано",["dl_open_tab"]="У вкладці",
            ["dl_pause"]="Пауза",["dl_paused"]="Пауза",["dl_resume"]="Продовжити",
            ["restore_win"]="Відновити",
            ["maximize_win"]="Розгорнути",
            ["minimize_win"]="Згорнути",
            ["close_app"]="Закрити StenBrowser",
            ["tabs_list"]="Список вкладок",
            ["zoom_label"]="Масштаб",
            ["zoom_in"]="Збільшити",
            ["zoom_out"]="Зменшити",
            ["zoom_reset"]="Скинути",
            ["exit_split"]="Вийти з розділення",
            ["sound"]="Звук",
            ["mute"]="Вимкнути звук",
            ["unmute"]="Увімкнути звук",
            ["launch_tab"]="Запустити вкладку",
            ["move_left"]="Ліворуч",
            ["move_right"]="Праворуч",
            ["move_start"]="На початок",
            ["move_end"]="У кінець",
            ["to_new_window"]="У нове вікно",
            ["to_window"]="У вікно",
            ["move_up"]="Перемістити вище",
            ["move_down"]="Перемістити нижче",
            ["detach_window"]="Винести в нове вікно",
            ["open_in_new_tab"]="Відкрити в новій вкладці",
            ["edit"]="Змінити",
            ["delete_bookmark"]="Видалити закладку",
            ["bookmarks_bar_empty"]="Перетягніть посилання або натисніть ☆ в адресному рядку",
            ["add_shortcut"]="Додати ярлик",
            ["to_tab"]="До вкладки",
            ["bookmark"]="Закладка",
            ["shortcut"]="Ярлик",
            ["history_item"]="Історія",
            ["launch_all"]="Запустити всі",
            ["show_panel"]="Показати панель",
            ["hide_panel"]="Сховати панель",
            ["export"]="Експорт",
            ["import"]="Імпорт",
            ["no_matches"]="Збігів немає.",
            ["history_empty"]="Тут з'являться відвідані сторінки.",
            ["marks_empty"]="Натисніть на зірку в адресному рядку.",
            ["downloads_empty"]="Завантажень поки немає.",
            ["clear_history_confirm"]="Видалити всю історію StenBrowser? Закладки збережуться.",
            ["pin_name"]="Назва",
            ["pin_name_ph"]="Наприклад, Пошта",
            ["pin_url"]="Адреса сайту",
            ["pin_url_err"]="Введіть адресу сайту, наприклад example.com",
            ["save"]="Зберегти",
            ["window_word"]="Вікно",
            ["file_word"]="Файл",
            ["new_tab_short"]="+ Вкладка",
            ["inspect_side"]="Переглянути код (збоку)",
            ["devtools_detach"]="Відкріпити DevTools в окреме вікно",
            ["devtools_need_page"]="Відкрийте будь-яку веб-сторінку для DevTools.",
            ["devtools_loading"]="Відкриття DevTools…",
            ["devtools_open_prompt"]="Для цієї вкладки DevTools ще не відкрито.",
            ["devtools_open_tab"]="Відкрити DevTools для цієї вкладки",
            ["devtools_embed_failed"]="Не вдалося автоматично вбудувати вікно DevTools.",
            ["devtools_side_suffix"]=" (збоку)",
            ["update_available"]="Доступна нова версія: StenBrowser {0} (у вас {1})",
            ["update_now"]="Оновити зараз",
            ["update_downloading"]="Завантаження оновлення… {0}%",
            ["update_installing"]="Встановлення оновлення та перезапуск…",
            ["update_check"]="Перевірити оновлення",
            ["update_checking"]="Перевірка…",
            ["update_latest"]="У вас остання версія ({0}).",
            ["update_error"]="Помилка оновлення: {0}",
            ["update_readonly"]="Немає прав запису в папку StenBrowser. Перемістіть StenBrowser.exe або завантажте вручну.",
            ["loading"]="Завантаження…",
            ["not_loaded"]="Не завантажена",
            ["error_open_page"]="Не вдалося відкрити сторінку",
            ["retry"]="Повторити",
            ["open_in_app"]="Відкрити у програмі",
            ["try_open_in_browser"]="Спробувати у браузері",
            ["local_file_tip"]="Локальний файл",
            ["https_tip"]="Захищене з'єднання HTTPS",
            ["check_url_tip"]="Перевірте адресу сайту",
            ["search_tip"]="Пошук",
            ["settings_tip"]="Налаштування StenBrowser",
            ["confirm_close_prefix"]="Закрити StenBrowser і всі вкладки (",
            ["confirm_close_suffix"]=")?",
            ["tab_abbr"]="вкл.",
            ["ext_section"]="Розширення Chrome / Edge",
            ["ext_hint"]="Підключіть папку з manifest.json.",
            ["ext_add"]="Підключити папку розширення…",
            ["plugins_live_hint"]="Зміни застосовуються одразу до відкритих вкладок.",
            ["plugins_custom_empty"]="Додайте власні .js або .css плагіни.",
            ["plugins_add_js"]="+ Додати .js / .css",
            ["set_show_translator"]="Показувати кнопку перекладача",
            ["set_show_translator_desc"]="Вбудований переклад сторінок і тексту (Ctrl+Shift+L)",
            ["set_search_default"]="Пошук за замовчуванням",
            ["set_search_custom"]="Свій шаблон пошуку ({q})",
            ["set_search_custom_ph"]="Наприклад, https://example.com/search?q={q}",
            ["set_sug_local"]="Підказки в адресному рядку",
            ["set_sug_local_desc"]="Вкладки, закладки, ярлики та історія",
            ["set_sug_online"]="Онлайн-підказки пошуковика",
            ["set_sug_online_desc"]="Вимкнено у приватних вкладках",
            ["set_startup"]="Запуск браузера",
            ["set_startup_new"]="Відкривати нову вкладку",
            ["set_startup_restore"]="Відновлювати минулі вкладки",
            ["set_startup_url"]="Відкривати задану сторінку",
            ["set_theme"]="Тема оформлення",
            ["set_accent"]="Акцентний колір",
            ["set_corners"]="Заокруглення",
            ["set_font"]="Шрифт інтерфейсу",
            ["set_scale"]="Масштаб інтерфейсу",
            ["set_wallpaper"]="Фон нової вкладки",
            ["set_wallpaper_pick"]="Обрати своє фото…",
            ["set_wallpaper_dim"]="Затемнення фону",
            ["set_home_elements"]="Елементи стартової сторінки",
            ["set_show_clock"]="Показувати годинник",
            ["set_clock_24"]="24-годинний формат",
            ["set_show_sec"]="Показувати секунди",
            ["set_show_greeting"]="Показувати вітання",
            ["set_custom_greeting"]="Свій текст вітання",
            ["set_show_shortcuts"]="Показувати ярлики",
            ["set_toolbar"]="Панель інструментів",
            ["set_show_home"]="Кнопка «Додому»",
            ["set_show_bookmarks"]="Панель закладок",
            ["set_show_openfile"]="Кнопка «Відкрити файл»",
            ["set_show_loading"]="Індикатор завантаження",
            ["set_compact_tabs"]="Компактні вкладки",
            ["set_always_close"]="Завжди показувати кнопку закриття",
            ["set_tab_width"]="Ширина вкладок",
            ["set_zoom_default"]="Масштаб сторінок за замовчуванням",
            ["set_tabs_behavior"]="Поведінка вкладок",
            ["set_open_next"]="Відкривати поруч із поточною",
            ["set_switch_new"]="Перемикатися на нову вкладку",
            ["set_confirm_close"]="Питати при закритті багатьох вкладок",
            ["set_open_files_new"]="Відкривати файли у новій вкладці",
            ["set_perf"]="Продуктивність і пам'ять",
            ["set_animations"]="Плавні анімації",
            ["set_lazy_restore"]="Відкладене завантаження вкладок",
            ["set_auto_sleep"]="Присипляти неактивні вкладки",
            ["set_hw_accel"]="Апаратне прискорення (GPU)",
            ["set_mute_bg"]="Глушити фонові вкладки",
            ["set_free_ram"]="Звільнити пам'ять зараз",
            ["set_tracking"]="Захист від відстеження",
            ["set_save_history"]="Зберігати історію",
            ["set_autofill"]="Автозаповнення форм",
            ["set_save_pwd"]="Зберігати паролі",
            ["set_scripts"]="Дозволити JavaScript",
            ["set_popups"]="Блокувати спливаючі вікна",
            ["set_statusbar"]="Показувати URL при наведенні",
            ["set_devtools"]="Дозволити DevTools (F12)",
            ["set_clear_exit"]="Очищати історію при виході",
            ["set_clear_data"]="Очищення даних",
            ["set_dl_folder"]="Папка завантажень",
            ["set_choose_folder"]="Обрати папку…",
            ["set_default"]="За замовчуванням",
            ["set_open_folder"]="Відкрити папку",
            ["set_ask_dl"]="Питати, куди зберігати",
            ["set_open_dl_start"]="Відкривати панель завантажень при старті",
            ["set_profile"]="Профіль і дані",
            ["set_profile_folder"]="Папка профілю",
            ["set_reset"]="Скинути налаштування",
            ["set_not_found"]="Не знайдено:",
            ["tabs_and_windows"]="Вкладки і вікна",
            ["system_downloads"]="Системна папка «Завантаження»",
            ["set_show_logo"]="Показувати логотип StenBrowser",
            ["set_show_date"]="Показувати дату під годинником",
            ["set_shortcut_labels"]="Показувати назви ярликів",
            ["set_home_motion"]="Анімація неба",
            ["wall_valley"]="Долина",
            ["wall_honey"]="Мед",
            ["wall_graphite"]="Графіт",
            ["wall_custom"]="Власний фон",
            ["wall_dusk"]="Сутінки",
            ["wall_north"]="Північ",
            ["wall_same"]="Як на головній",
            ["tor_anonymity"]="Повна анонімність",
            ["tor_connect"]="Підключитися",
            ["tor_configure"]="Налаштування Tor",
            ["tor_missing"]="tor.exe не знайдено",
            ["tor_failed"]="Не вдалося підключитися",
            ["tor_connect_first"]="Спочатку підключіться до Tor",
            ["tor_local_bridges"]="Брати активні мости obfs4 з Tor Browser, якщо список порожній",
            ["tor_auto"]="Підключатися під час відкриття вікна Tor",
            ["tor_downloads"]="Блокувати завантаження файлів",
            ["tor_blocked"]="Завантаження заблоковано",
            ["tor_title"]="Tor",["tor_desc"]="Вікно Tor має окремий приватний профіль. Підказки пошуку й звичайну історію вимкнено.",
            ["tor_disclaimer"]="StenBrowser не має захисту Tor Browser від цифрових відбитків. Сайти можуть упізнати ваш пристрій.",
            ["tor_path"]="Шлях до tor.exe",["tor_path_hint"]="Залиште поле порожнім, щоб використовувати вбудований Tor.",
            ["tor_browse"]="Вибрати tor.exe…",["tor_detect"]="Перевірити",
            ["tor_found"]="tor.exe знайдено: {0}",["tor_not_found"]="tor.exe не знайдено. Очистьте поле для вбудованого Tor.",
            ["tor_lyrebird"]="Указані obfs4-мости, потрібен lyrebird.exe поруч із tor.exe (є в Tor Expert Bundle). Завантажте його або приберіть obfs4-мости.",
            ["tor_bridge_type"]="Мости snowflake та meek потребують власних програм-помічників, яких тут немає — будь ласка, використовуйте мости obfs4 або звичайні.",
            ["tor_bridges"]="Мости, по одному в рядку (необов'язково)",
            ["tor_bridges_hint"]="Провайдер ріже Tor? Вставте мости з bridges.torproject.org. Для obfs4 потрібен lyrebird.exe поруч із tor.exe (з Expert Bundle). Приклад: obfs4 192.0.2.1:443 6Ed8… cert=AbCd123… iat-mode=0",
            ["tor_open"]="Відкрити Tor-вікно",["tor_window_title"]="Tor",
            ["tor_status_idle"]="Готово до запуску",["tor_status_starting"]="Запускаємо Tor…",
            ["tor_status_connecting"]="Підключаємося до Tor… {0}%",["tor_status_ready"]="Tor підключено",
            ["tor_status_error"]="Tor не запустився: {0}",["tor_exited"]="Tor завершив роботу (код {0})",
            ["tor_new_identity"]="Нова особистість",["tor_identity_done"]="Новий ланцюг запитано",["tor_identity_fail"]="Не вдалося змінити особистість",
            ["tor_home_title"]="StenBrowser Tor",["tor_home_sub"]="Tor не гарантує анонімності. Вхід в акаунт може розкрити вашу особу.",
            ["tor_go"]="Перейти",["tor_search"]="Шукати через DuckDuckGo .onion",["tor_search_hint"]="Пошук, адреса сайту або .onion",
        },
        ["kk"]=new Dictionary<string,string> {
            ["new_tab"]="Жаңа қойынды",["private_tab"]="Жеке қойынды",["settings"]="Баптаулар",
            ["bookmarks"]="Бетбелгілер",["history"]="Тарих",["downloads"]="Жүктемелер",
            ["tabs"]="Қойындылар",["plugins"]="Плагиндер",["translator"]="Аудармашы",["devtools"]="DevTools",["about"]="Браузер туралы",
            ["search_placeholder"]="Іздеу, сайт мекенжайы немесе файл жолы",
            ["home_search_placeholder"]="Сұрауды, сайтты немесе файл жолын енгізіңіз",
            ["open_file"]="Файлды ашу",["customize"]="Баптау",
            ["back"]="Артқа",["forward"]="Алға",["reload"]="Жаңарту",["stop"]="Тоқтату",["home"]="Басты бет",
            ["split"]="Екі сайт қатар",["menu"]="StenBrowser мәзірі",
            ["new_window"]="Жаңа терезе",["reopen_tab"]="Жабылған қойындыны қайтару",["all_tabs"]="Барлық қойындылар",
            ["show_bookmarks_bar"]="Бетбелгі тақтасын көрсету",["hide_bookmarks_bar"]="Бетбелгі тақтасын жасыру",
            ["dark_theme"]="Қараңғы тақырып",["light_theme"]="Жарық тақырып",["system_theme"]="Жүйелік",
            ["fullscreen"]="Толық экран",["print"]="Басып шығару",["translate_page"]="Бетті аудару",
            ["show_original"]="Түпнұсқаны көрсету",["translating"]="Аударылуда…",
            ["close"]="Жабу",["search"]="Іздеу",["clear_history"]="Тарихты тазалау",["clear_done"]="Аяқталғандарды өшіру",
            ["open_computer_file"]="Компьютерден файл ашу…",["cancel"]="Болдырмау",["pause"]="Кідірту",["resume"]="Жалғастыру",
            ["open"]="Ашу",["show_folder"]="Қалтада көрсету",["open_in_tab"]="Қойындыда ашу",
            ["completed"]="Жүктелді",["interrupted"]="Үзілді",["downloading"]="Жүктелуде…",["paused"]="Кідіртілді",
            ["add"]="Қосу",["pin_tab"]="Бекіту",["unpin_tab"]="Босату",["duplicate"]="Көшірмесі",
            ["move"]="Жылжыту",["copy_url"]="Сілтемені көшіру",["close_right"]="Оң жақтағыларды жабу",["close_others"]="Басқаларын жабу",
            ["close_tab"]="Қойындыны жабу",["general"]="Негізгі",["appearance"]="Сыртқы түрі",["customization"]="Даралау",
            ["optimization"]="Оңтайландыру",["privacy"]="Құпиялылық",["files"]="Жүктемелер мен файлдар",
            ["search_settings"]="Баптауларды іздеу…",["language"]="Интерфейс тілі",
            ["greeting_morning"]="Қайырлы таң",["greeting_day"]="Қайырлы күн",["greeting_evening"]="Қайырлы кеш",["greeting_night"]="Қайырлы түн",
            ["private_hint"]="StenBrowser бұл қойынды тарихын сақтамайды.",
            ["find_btn"]="Іздеу",["pick_engine"]="Іздеу жүйесін таңдау",
            ["translate_to"]="Аудару тілі",["translate_now"]="Аудару",["quick_translate"]="Жылдам аудармашы",
            ["enter_text"]="Аударғыңыз келетін мәтінді енгізіңіз…",
            ["bookmark_tip"]="Бетбелгі қосу",["bookmark_rm_tip"]="Бетбелгіні өшіру",
            ["plugins_hint"]="Кірістірілген плагиндер, JS/CSS скрипттер және Chrome/Edge кеңейтімдері.",
            ["tab_sleeping"]="Ұйқыда · ЖЖҚ үнемдеу",["tab_deferred"]="Кейінге қалдырылған",
            ["recently_closed"]="Жақында жабылғандар",
            ["copy"]="Көшіру",["remove"]="Өшіру",["save_file"]="Файлды сақтау",["ui_language"]="Интерфейс тілі",
            ["text_translator"]="Жылдам аудармашы",["nothing_to_translate"]="Мәтін жоқ",
            ["translated_ok"]="Аударылды",["translate_failed"]="Аударма қатесі",
            ["plugins_builtin"]="Кірістірілген плагиндер",["plugins_custom"]="Жеке JS / CSS плагиндер",
            ["dl_cancel_confirm"]="Жүктеуді тоқтату?",["dl_done"]="Жүктелді",["dl_file"]="Файл",
            ["dl_folder"]="Қалтада көрсету",["dl_hint"]="Файлды ашу немесе қалтада көрсету үшін басыңыз.",
            ["dl_history"]="Жүктеме тарихы",["dl_interrupted"]="Үзілді",["dl_open_tab"]="Қойындыда ашу",
            ["dl_pause"]="Кідірту",["dl_paused"]="Кідіртілді",["dl_resume"]="Жалғастыру",
            ["restore_win"]="Қалпына келтіру",
            ["maximize_win"]="Жазу",
            ["minimize_win"]="Жию",
            ["close_app"]="StenBrowser жабу",
            ["tabs_list"]="Қойындылар тізімі",
            ["zoom_label"]="Масштаб",
            ["zoom_in"]="Үлкейту",
            ["zoom_out"]="Кішірейту",
            ["zoom_reset"]="Қалпына келтіру",
            ["exit_split"]="Бөлуден шығу",
            ["sound"]="Дыбыс",
            ["mute"]="Дыбысты өшіру",
            ["unmute"]="Дыбысты қосу",
            ["launch_tab"]="Қойындыны іске қосу",
            ["move_left"]="Солға",
            ["move_right"]="Оңға",
            ["move_start"]="Басына",
            ["move_end"]="Соңына",
            ["to_new_window"]="Жаңа терезеге",
            ["to_window"]="Терезеге",
            ["move_up"]="Жоғары",
            ["move_down"]="Төмен",
            ["detach_window"]="Жаңа терезеге шығару",
            ["open_in_new_tab"]="Жаңа қойындыда ашу",
            ["edit"]="Өзгерту",
            ["delete_bookmark"]="Бетбелгіні өшіру",
            ["bookmarks_bar_empty"]="Сілтемені сүйреңіз немесе ☆ басыңыз",
            ["add_shortcut"]="Таңбаша қосу",
            ["to_tab"]="Қойындыға",
            ["bookmark"]="Бетбелгі",
            ["shortcut"]="Таңбаша",
            ["history_item"]="Тарих",
            ["launch_all"]="Барлығын қосу",
            ["show_panel"]="Тақтаны көрсету",
            ["hide_panel"]="Тақтаны жасыру",
            ["export"]="Экспорт",
            ["import"]="Импорт",
            ["no_matches"]="Сәйкестік жоқ.",
            ["history_empty"]="Қаралған беттер осында шығады.",
            ["marks_empty"]="Жұлдызшаны басып бетбелгі қосыңыз.",
            ["downloads_empty"]="Әзірге жүктемелер жоқ.",
            ["clear_history_confirm"]="StenBrowser тарихын тазалау керек пе?",
            ["pin_name"]="Атауы",
            ["pin_name_ph"]="Мысалы, Пошта",
            ["pin_url"]="Сайт мекенжайы",
            ["pin_url_err"]="Дұрыс мекенжай енгізіңіз, мыс. example.com",
            ["save"]="Сақтау",
            ["window_word"]="Терезе",
            ["file_word"]="Файл",
            ["new_tab_short"]="+ Қойынды",
            ["inspect_side"]="Кодты қарау (бүйірде)",
            ["devtools_detach"]="DevTools бөлек терезеге шығару",
            ["devtools_need_page"]="DevTools үшін кез келген веб-бетті ашыңыз.",
            ["devtools_loading"]="DevTools ашылуда…",
            ["devtools_open_prompt"]="Бұл қойынды үшін DevTools әлі ашылмаған.",
            ["devtools_open_tab"]="Осы қойынды үшін DevTools ашу",
            ["devtools_embed_failed"]="DevTools терезесін автоматты түрде ендіру мүмкін болмады.",
            ["devtools_side_suffix"]=" (бүйірде)",
            ["update_available"]="Жаңа нұсқа қолжетімді: StenBrowser {0} (сізде {1})",
            ["update_now"]="Қазір жаңарту",
            ["update_downloading"]="Жаңарту жүктелуде… {0}%",
            ["update_installing"]="Жаңарту орнатылуда және қайта іске қосылуда…",
            ["update_check"]="Жаңартуларды тексеру",
            ["update_checking"]="Тексеру…",
            ["update_latest"]="Сізде соңғы нұсқа ({0}).",
            ["update_error"]="Жаңарту қатесі: {0}",
            ["update_readonly"]="StenBrowser қалтасына жазу рұқсаты жоқ. StenBrowser.exe файлын басқа қалтаға жылжытыңыз.",
            ["loading"]="Жүктелуде…",
            ["not_loaded"]="Жүктелмеген",
            ["error_open_page"]="Бетті ашу мүмкін болмады",
            ["retry"]="Қайталау",
            ["open_in_app"]="Бағдарламада ашу",
            ["try_open_in_browser"]="Браузерде ашу",
            ["local_file_tip"]="Жергілікті файл",
            ["https_tip"]="Қорғалған HTTPS",
            ["check_url_tip"]="Мекенжайды тексеріңіз",
            ["search_tip"]="Іздеу",
            ["settings_tip"]="StenBrowser баптаулары",
            ["confirm_close_prefix"]="StenBrowser жабу (",
            ["confirm_close_suffix"]=")?",
            ["tab_abbr"]="қой.",
            ["ext_section"]="Chrome / Edge кеңейтімдері",
            ["ext_hint"]="manifest.json бар қалтаны қосыңыз.",
            ["ext_add"]="Кеңейтім қалтасын қосу…",
            ["plugins_live_hint"]="Өзгерістер бірден қолданылады.",
            ["plugins_custom_empty"]="Өз .js немесе .css плагиндеріңізді қосыңыз.",
            ["plugins_add_js"]="+ .js / .css қосу",
            ["set_show_translator"]="Аудармашы батырмасын көрсету",
            ["set_show_translator_desc"]="Кірістірілген аудармашы (Ctrl+Shift+L)",
            ["set_search_default"]="Әдепкі іздеу жүйесі",
            ["set_search_custom"]="Өз іздеу сілтемесі ({q})",
            ["set_search_custom_ph"]="https://example.com/search?q={q}",
            ["set_sug_local"]="Мекенжай жолындағы кеңестер",
            ["set_sug_local_desc"]="Қойындылар, бетбелгілер, тарих",
            ["set_sug_online"]="Онлайн іздеу ұсыныстары",
            ["set_sug_online_desc"]="Жеке қойындыларда өшірулі",
            ["set_startup"]="Іске қосу",
            ["set_startup_new"]="Жаңа қойынды ашу",
            ["set_startup_restore"]="Алдыңғы қойындыларды қалпына келтіру",
            ["set_startup_url"]="Белгілі бетті ашу",
            ["set_theme"]="Тақырып",
            ["set_accent"]="Акцент түсі",
            ["set_corners"]="Бұрыш дөңгелектеуі",
            ["set_font"]="Қаріп",
            ["set_scale"]="Интерфейс масштабы",
            ["set_wallpaper"]="Жаңа қойынды фоны",
            ["set_wallpaper_pick"]="Сурет таңдау…",
            ["set_wallpaper_dim"]="Фонды күңгірттеу",
            ["set_home_elements"]="Басты бет элементтері",
            ["set_show_clock"]="Сағатты көрсету",
            ["set_clock_24"]="24-сағаттық формат",
            ["set_show_sec"]="Секундтарды көрсету",
            ["set_show_greeting"]="Сәлемдесуді көрсету",
            ["set_custom_greeting"]="Өз сәлемдесу мәтіні",
            ["set_show_shortcuts"]="Таңбашаларды көрсету",
            ["set_toolbar"]="Құралдар тақтасы",
            ["set_show_home"]="«Басты бет» батырмасы",
            ["set_show_bookmarks"]="Бетбелгі тақтасы",
            ["set_show_openfile"]="«Файлды ашу» батырмасы",
            ["set_show_loading"]="Жүктеу индикаторы",
            ["set_compact_tabs"]="Ықшам қойындылар",
            ["set_always_close"]="Жабу батырмасын әрқашан көрсету",
            ["set_tab_width"]="Қойынды ені",
            ["set_zoom_default"]="Әдепкі масштаб",
            ["set_tabs_behavior"]="Қойынды әрекеттері",
            ["set_open_next"]="Ағымдағының жанында ашу",
            ["set_switch_new"]="Жаңа қойындыға ауысу",
            ["set_confirm_close"]="Бірнеше қойындыны жапқанда сұрау",
            ["set_open_files_new"]="Файлдарды жаңа қойындыда ашу",
            ["set_perf"]="Өнімділік және жады",
            ["set_animations"]="Анимациялар",
            ["set_lazy_restore"]="Кейінге қалдырып жүктеу",
            ["set_auto_sleep"]="Қойындыларды ұйықтату",
            ["set_hw_accel"]="Аппараттық үдету (GPU)",
            ["set_mute_bg"]="Фондағы дыбысты өшіру",
            ["set_free_ram"]="Жадыны босату",
            ["set_tracking"]="Бақылаудан қорғау",
            ["set_save_history"]="Тарихты сақтау",
            ["set_autofill"]="Автотолтыру",
            ["set_save_pwd"]="Құпиясөздерді сақтау",
            ["set_scripts"]="JavaScript рұқсат ету",
            ["set_popups"]="Қалқымалы терезелерді бұғаттау",
            ["set_statusbar"]="Сілтеме URL көрсету",
            ["set_devtools"]="DevTools рұқсат ету (F12)",
            ["set_clear_exit"]="Шыққанда тарихты тазалау",
            ["set_clear_data"]="Деректерді тазалау",
            ["set_dl_folder"]="Жүктеме қалтасы",
            ["set_choose_folder"]="Қалта таңдау…",
            ["set_default"]="Әдепкі",
            ["set_open_folder"]="Қалтаны ашу",
            ["set_ask_dl"]="Қайда сақтауды сұрау",
            ["set_open_dl_start"]="Жүктеу басталғанда тақтаны ашу",
            ["set_profile"]="Профиль және деректер",
            ["set_profile_folder"]="Профиль қалтасы",
            ["set_reset"]="Баптауларды қалпына келтіру",
            ["set_not_found"]="Табылмады:",
            ["tabs_and_windows"]="Қойындылар мен терезелер",
            ["system_downloads"]="Жүйелік «Жүктемелер»",
            ["set_show_logo"]="StenBrowser логотипін көрсету",
            ["set_show_date"]="Сағат астында күнді көрсету",
            ["set_shortcut_labels"]="Таңбаша атауларын көрсету",
            ["set_home_motion"]="Аспан анимациясы",
            ["wall_valley"]="Алқап",
            ["wall_honey"]="Бал",
            ["wall_graphite"]="Графит",
            ["wall_custom"]="Өз фоным",
            ["wall_dusk"]="Ымырт",
            ["wall_north"]="Солтүстік",
            ["wall_same"]="Басты беттегідей",
            ["tor_anonymity"]="Толық анонимдік",
            ["tor_connect"]="Қосылу",
            ["tor_configure"]="Tor баптаулары",
            ["tor_missing"]="tor.exe табылмады",
            ["tor_failed"]="Қосылу мүмкін болмады",
            ["tor_connect_first"]="Алдымен Tor желісіне қосылыңыз",
            ["tor_local_bridges"]="Тізім бос болса, Tor Browser ішіндегі obfs4 көпірлерін пайдалану",
            ["tor_auto"]="Tor терезесін ашқанда қосылу",
            ["tor_downloads"]="Файл жүктеуді бұғаттау",
            ["tor_blocked"]="Жүктеу бұғатталды",
            ["tor_title"]="Tor",["tor_desc"]="Tor терезесі бөлек жеке профильді қолданады. Іздеу ұсыныстары мен жалпы тарих өшірілген.",
            ["tor_disclaimer"]="StenBrowser браузерінде Tor Browser сияқты цифрлық ізден қорғау жоқ. Сайттар құрылғыңызды тани алады.",
            ["tor_path"]="tor.exe жолы",["tor_path_hint"]="Кірістірілген Tor үшін өрісті бос қалдырыңыз.",
            ["tor_browse"]="tor.exe таңдау…",["tor_detect"]="Тексеру",
            ["tor_found"]="tor.exe табылды: {0}",["tor_not_found"]="tor.exe табылмады. Кірістірілген Tor үшін өрісті тазалаңыз.",
            ["tor_lyrebird"]="obfs4 көпірлері көрсетілген, tor.exe жанында lyrebird.exe қажет (Tor Expert Bundle-да бар). Оны жүктеп алыңыз немесе obfs4 көпірлерін алып тастаңыз.",
            ["tor_bridge_type"]="snowflake және meek көпірлері арнайы көмекші бағдарламаларды қажет етеді, олар мұнда жоқ — obfs4 немесе қарапайым көпірлерді пайдаланыңыз.",
            ["tor_bridges"]="Көпірлер, әр жолда біреуден (міндетті емес)",
            ["tor_bridges_hint"]="Провайдер Tor-ды кеседі ме? bridges.torproject.org сайтынан көпірлерді енгізіңіз. obfs4 үшін tor.exe жанында lyrebird.exe болуы керек (Expert Bundle-дан). Мысал: obfs4 192.0.2.1:443 6Ed8… cert=AbCd123… iat-mode=0",
            ["tor_open"]="Tor терезесін ашу",["tor_window_title"]="Tor",
            ["tor_status_idle"]="Іске қосуға дайын",["tor_status_starting"]="Tor іске қосылуда…",
            ["tor_status_connecting"]="Tor-ға қосылуда… {0}%",["tor_status_ready"]="Tor қосылды",
            ["tor_status_error"]="Tor іске қосылмады: {0}",["tor_exited"]="Tor жұмысын аяқтады (код {0})",
            ["tor_new_identity"]="Жаңа тұлға",["tor_identity_done"]="Жаңа тізбек сұралды",["tor_identity_fail"]="Тұлғаны өзгерту мүмкін болмады",
            ["tor_home_title"]="StenBrowser Tor",["tor_home_sub"]="Tor анонимдікке кепілдік бермейді. Аккаунтқа кірсеңіз, сайт сізді тани алады.",
            ["tor_go"]="Өту",["tor_search"]="DuckDuckGo .onion арқылы іздеу",["tor_search_hint"]="Іздеу, сайт мекенжайы немесе .onion",
        },
        ["de"]=new Dictionary<string,string> {
            ["new_tab"]="Neuer Tab",["private_tab"]="Privater Tab",["settings"]="Einstellungen",
            ["bookmarks"]="Lesezeichen",["history"]="Verlauf",["downloads"]="Downloads",
            ["tabs"]="Tabs",["plugins"]="Plugins",["translator"]="Übersetzer",["devtools"]="DevTools",["about"]="Über StenBrowser",
            ["search_placeholder"]="Suche, Webadresse oder Dateipfad",
            ["home_search_placeholder"]="Suchbegriff, URL oder Dateipfad eingeben",
            ["open_file"]="Datei öffnen",["customize"]="Anpassen",
            ["back"]="Zurück",["forward"]="Vorwärts",["reload"]="Neu laden",["stop"]="Stoppen",["home"]="Startseite",
            ["split"]="Geteilte Ansicht",["menu"]="StenBrowser-Menü",
            ["new_window"]="Neues Fenster",["reopen_tab"]="Geschlossenen Tab öffnen",["all_tabs"]="Alle Tabs",
            ["show_bookmarks_bar"]="Lesezeichenleiste anzeigen",["hide_bookmarks_bar"]="Lesezeichenleiste ausblenden",
            ["dark_theme"]="Dunkles Design",["light_theme"]="Helles Design",["system_theme"]="System",
            ["fullscreen"]="Vollbild",["print"]="Drucken",["translate_page"]="Seite übersetzen",
            ["show_original"]="Original anzeigen",["translating"]="Übersetze…",
            ["close"]="Schließen",["search"]="Suchen",["clear_history"]="Verlauf löschen",["clear_done"]="Fertige entfernen",
            ["open_computer_file"]="Datei vom Computer öffnen…",["cancel"]="Abbrechen",["pause"]="Pause",["resume"]="Fortsetzen",
            ["open"]="Öffnen",["show_folder"]="Im Ordner zeigen",["open_in_tab"]="Im Tab öffnen",
            ["completed"]="Fertig",["interrupted"]="Unterbrochen",["downloading"]="Lädt…",["paused"]="Pausiert",
            ["add"]="Hinzufügen",["pin_tab"]="Tab anheften",["unpin_tab"]="Tab lösen",["duplicate"]="Duplizieren",
            ["move"]="Verschieben",["copy_url"]="URL kopieren",["close_right"]="Tabs rechts schließen",["close_others"]="Andere schließen",
            ["close_tab"]="Tab schließen",["general"]="Allgemein",["appearance"]="Erscheinungsbild",["customization"]="Anpassung",
            ["optimization"]="Optimierung",["privacy"]="Datenschutz",["files"]="Downloads & Dateien",
            ["search_settings"]="Einstellungen durchsuchen…",["language"]="Sprache der Oberfläche",
            ["greeting_morning"]="Guten Morgen",["greeting_day"]="Guten Tag",["greeting_evening"]="Guten Abend",["greeting_night"]="Gute Nacht",
            ["private_hint"]="StenBrowser speichert keinen Verlauf für diesen Tab.",
            ["find_btn"]="Suchen",["pick_engine"]="Suchmaschine wählen",
            ["translate_to"]="Übersetzen nach",["translate_now"]="Übersetzen",["quick_translate"]="Schnellübersetzer",
            ["enter_text"]="Text zum Übersetzen eingeben…",
            ["bookmark_tip"]="Lesezeichen hinzufügen",["bookmark_rm_tip"]="Lesezeichen entfernen",
            ["plugins_hint"]="Integrierte Plugins, eigene JS/CSS-Skripte und Chrome/Edge-Erweiterungen.",
            ["tab_sleeping"]="Schläft · spart RAM",["tab_deferred"]="Zurückgestellt · klicken zum Starten",
            ["recently_closed"]="Kürzlich geschlossen",
            ["copy"]="Kopieren",["remove"]="Entfernen",["save_file"]="Datei speichern",["ui_language"]="Sprache der Oberfläche",
            ["text_translator"]="Schnellübersetzer",["nothing_to_translate"]="Kein Text",
            ["translated_ok"]="Übersetzt",["translate_failed"]="Fehler bei der Übersetzung",
            ["plugins_builtin"]="Integrierte Plugins",["plugins_custom"]="Eigene JS / CSS-Plugins",
            ["dl_cancel_confirm"]="Download abbrechen?",["dl_done"]="Abgeschlossen",["dl_file"]="Datei",
            ["dl_folder"]="Im Ordner zeigen",["dl_hint"]="Klicken Sie auf eine Datei, um sie zu öffnen.",
            ["dl_history"]="Download-Verlauf",["dl_interrupted"]="Unterbrochen",["dl_open_tab"]="Im Tab öffnen",
            ["dl_pause"]="Pause",["dl_paused"]="Pausiert",["dl_resume"]="Fortsetzen",
            ["restore_win"]="Wiederherstellen",
            ["maximize_win"]="Maximieren",
            ["minimize_win"]="Minimieren",
            ["close_app"]="StenBrowser schließen",
            ["tabs_list"]="Tab-Liste",
            ["zoom_label"]="Zoom",
            ["zoom_in"]="Vergrößern",
            ["zoom_out"]="Verkleinern",
            ["zoom_reset"]="Zurücksetzen",
            ["exit_split"]="Teilung beenden",
            ["sound"]="Ton",
            ["mute"]="Stummschalten",
            ["unmute"]="Ton aktivieren",
            ["launch_tab"]="Tab starten",
            ["move_left"]="Nach links",
            ["move_right"]="Nach rechts",
            ["move_start"]="An Anfang",
            ["move_end"]="Ans Ende",
            ["to_new_window"]="In neues Fenster",
            ["to_window"]="In Fenster",
            ["move_up"]="Nach oben",
            ["move_down"]="Nach unten",
            ["detach_window"]="In neues Fenster",
            ["open_in_new_tab"]="In neuem Tab öffnen",
            ["edit"]="Bearbeiten",
            ["delete_bookmark"]="Lesezeichen löschen",
            ["bookmarks_bar_empty"]="Link hierher ziehen oder ☆ klicken",
            ["add_shortcut"]="Verknüpfung hinzufügen",
            ["to_tab"]="Zum Tab",
            ["bookmark"]="Lesezeichen",
            ["shortcut"]="Verknüpfung",
            ["history_item"]="Verlauf",
            ["launch_all"]="Alle starten",
            ["show_panel"]="Leiste zeigen",
            ["hide_panel"]="Leiste ausblenden",
            ["export"]="Export",
            ["import"]="Import",
            ["no_matches"]="Keine Treffer.",
            ["history_empty"]="Besuchte Seiten erscheinen hier.",
            ["marks_empty"]="Klicken Sie auf den Stern in der Adressleiste.",
            ["downloads_empty"]="Noch keine Downloads in dieser Sitzung.",
            ["clear_history_confirm"]="Gesamten Verlauf löschen? Lesezeichen bleiben erhalten.",
            ["pin_name"]="Name",
            ["pin_name_ph"]="Zum Beispiel Mail",
            ["pin_url"]="Website-URL",
            ["pin_url_err"]="Gültige Adresse eingeben, z. B. example.com",
            ["save"]="Speichern",
            ["window_word"]="Fenster",
            ["file_word"]="Datei",
            ["new_tab_short"]="+ Tab",
            ["inspect_side"]="Untersuchen (Seitenpanel)",
            ["devtools_detach"]="DevTools in eigenem Fenster lösen",
            ["devtools_need_page"]="Öffnen Sie eine Webseite, um DevTools zu nutzen.",
            ["devtools_loading"]="DevTools werden geöffnet…",
            ["devtools_open_prompt"]="DevTools sind für diesen Tab noch nicht geöffnet.",
            ["devtools_open_tab"]="DevTools für diesen Tab öffnen",
            ["devtools_embed_failed"]="Das DevTools-Fenster konnte nicht automatisch eingebettet werden.",
            ["devtools_side_suffix"]=" (seitlich)",
            ["update_available"]="Neue Version verfügbar: StenBrowser {0} (installiert: {1})",
            ["update_now"]="Jetzt aktualisieren",
            ["update_downloading"]="Update wird geladen… {0}%",
            ["update_installing"]="Update wird installiert und neu gestartet…",
            ["update_check"]="Nach Updates suchen",
            ["update_checking"]="Prüfe…",
            ["update_latest"]="Sie nutzen die neueste Version ({0}).",
            ["update_error"]="Update fehlgeschlagen: {0}",
            ["update_readonly"]="Kein Schreibzugriff auf den StenBrowser-Ordner. Verschieben Sie StenBrowser.exe oder laden Sie sie manuell herunter.",
            ["loading"]="Laden…",
            ["not_loaded"]="Nicht geladen",
            ["error_open_page"]="Seite konnte nicht geöffnet werden",
            ["retry"]="Erneut versuchen",
            ["open_in_app"]="In App öffnen",
            ["try_open_in_browser"]="Im Browser öffnen",
            ["local_file_tip"]="Lokale Datei",
            ["https_tip"]="Sichere HTTPS-Verbindung",
            ["check_url_tip"]="Adresse prüfen",
            ["search_tip"]="Suche",
            ["settings_tip"]="StenBrowser-Einstellungen",
            ["confirm_close_prefix"]="StenBrowser und alle Tabs schließen (",
            ["confirm_close_suffix"]=")?",
            ["tab_abbr"]="Tabs",
            ["ext_section"]="Chrome / Edge-Erweiterungen",
            ["ext_hint"]="Entpackten Ordner mit manifest.json laden.",
            ["ext_add"]="Erweiterungsordner laden…",
            ["plugins_live_hint"]="Änderungen gelten sofort für offene Tabs.",
            ["plugins_custom_empty"]="Eigene .js- oder .css-Plugins hinzufügen.",
            ["plugins_add_js"]="+ .js / .css hinzufügen",
            ["set_show_translator"]="Übersetzer-Symbol in der Leiste zeigen",
            ["set_show_translator_desc"]="Integrierter Seiten- und Textübersetzer (Strg+Umschalt+L)",
            ["set_search_default"]="Standardsuchmaschine",
            ["set_search_custom"]="Eigene Such-URL ({q})",
            ["set_search_custom_ph"]="z. B. https://example.com/search?q={q}",
            ["set_sug_local"]="Vorschläge in Adressleiste & Startseite",
            ["set_sug_local_desc"]="Offene Tabs, Lesezeichen, Verknüpfungen, Verlauf",
            ["set_sug_online"]="Live-Online-Suchvorschläge",
            ["set_sug_online_desc"]="In privaten Tabs deaktiviert",
            ["set_startup"]="Beim Start",
            ["set_startup_new"]="Neuen Tab öffnen",
            ["set_startup_restore"]="Letzte Tabs wiederherstellen",
            ["set_startup_url"]="Bestimmte Seite öffnen",
            ["set_theme"]="Farbdesign",
            ["set_accent"]="Akzentfarbe",
            ["set_corners"]="Eckenrundung",
            ["set_font"]="Schriftart",
            ["set_scale"]="Skalierung",
            ["set_wallpaper"]="Hintergrundbild",
            ["set_wallpaper_pick"]="Eigenes Bild wählen…",
            ["set_wallpaper_dim"]="Abdunkelung",
            ["set_home_elements"]="Startseiten-Elemente",
            ["set_show_clock"]="Uhr anzeigen",
            ["set_clock_24"]="24-Stunden-Format",
            ["set_show_sec"]="Sekunden anzeigen",
            ["set_show_greeting"]="Begrüßung anzeigen",
            ["set_custom_greeting"]="Eigener Begrüßungstext",
            ["set_show_shortcuts"]="Verknüpfungen anzeigen",
            ["set_toolbar"]="Symbolleiste",
            ["set_show_home"]="Startseiten-Schaltfläche",
            ["set_show_bookmarks"]="Lesezeichenleiste",
            ["set_show_openfile"]="Datei-öffnen-Schaltfläche",
            ["set_show_loading"]="Ladebalken",
            ["set_compact_tabs"]="Kompakte Tabs",
            ["set_always_close"]="Schließen-Symbol immer anzeigen",
            ["set_tab_width"]="Tab-Breite",
            ["set_zoom_default"]="Standard-Zoom",
            ["set_tabs_behavior"]="Tab-Verhalten",
            ["set_open_next"]="Neue Tabs neben aktivem öffnen",
            ["set_switch_new"]="Zu neuem Tab wechseln",
            ["set_confirm_close"]="Beim Schließen vieler Tabs fragen",
            ["set_open_files_new"]="Dateien in neuem Tab öffnen",
            ["set_perf"]="Leistung & Speicher",
            ["set_animations"]="Sanfte Animationen",
            ["set_lazy_restore"]="Tabs beim Start verzögert laden",
            ["set_auto_sleep"]="Inaktive Tabs schlafen legen",
            ["set_hw_accel"]="Hardwarebeschleunigung (GPU)",
            ["set_mute_bg"]="Hintergrund-Tabs stummschalten",
            ["set_free_ram"]="Speicher jetzt freigeben",
            ["set_tracking"]="Tracking-Schutz",
            ["set_save_history"]="Verlauf speichern",
            ["set_autofill"]="AutoFill",
            ["set_save_pwd"]="Passwörter speichern",
            ["set_scripts"]="JavaScript erlauben",
            ["set_popups"]="Pop-ups blockieren",
            ["set_statusbar"]="URL beim Hovern anzeigen",
            ["set_devtools"]="DevTools erlauben (F12)",
            ["set_clear_exit"]="Verlauf beim Beenden löschen",
            ["set_clear_data"]="Daten löschen",
            ["set_dl_folder"]="Download-Ordner",
            ["set_choose_folder"]="Ordner wählen…",
            ["set_default"]="Standard",
            ["set_open_folder"]="Ordner öffnen",
            ["set_ask_dl"]="Speicherort immer erfragen",
            ["set_open_dl_start"]="Download-Panel beim Start öffnen",
            ["set_profile"]="Profil & Daten",
            ["set_profile_folder"]="Profilordner",
            ["set_reset"]="Einstellungen zurücksetzen",
            ["set_not_found"]="Nichts gefunden:",
            ["tabs_and_windows"]="Tabs & Fenster",
            ["system_downloads"]="System-Ordner «Downloads»",
            ["set_show_logo"]="StenBrowser-Logo anzeigen",
            ["set_show_date"]="Datum unter der Uhr anzeigen",
            ["set_shortcut_labels"]="Namen der Verknüpfungen anzeigen",
            ["set_home_motion"]="Himmel animieren",
            ["wall_valley"]="Tal",
            ["wall_honey"]="Honig",
            ["wall_graphite"]="Graphit",
            ["wall_custom"]="Eigenes Bild",
            ["wall_dusk"]="Dämmerung",
            ["wall_north"]="Nordlicht",
            ["wall_same"]="Wie die Startseite",
            ["tor_anonymity"]="Vollständige Anonymität",
            ["tor_connect"]="Verbinden",
            ["tor_configure"]="Tor-Einstellungen",
            ["tor_missing"]="tor.exe nicht gefunden",
            ["tor_failed"]="Verbindung fehlgeschlagen",
            ["tor_connect_first"]="Zuerst mit Tor verbinden",
            ["tor_local_bridges"]="Bei leerer Liste aktive obfs4-Brücken aus Tor Browser verwenden",
            ["tor_auto"]="Beim Öffnen des Tor-Fensters verbinden",
            ["tor_downloads"]="Dateidownloads blockieren",
            ["tor_blocked"]="Download blockiert",
            ["tor_title"]="Tor",["tor_desc"]="Das Tor-Fenster nutzt ein eigenes privates Profil ohne Suchvorschläge oder normalen Verlauf.",
            ["tor_disclaimer"]="StenBrowser bietet keinen Fingerprinting-Schutz wie Tor Browser. Websites können dein Gerät erkennen.",
            ["tor_path"]="Pfad zu tor.exe",["tor_path_hint"]="Leer lassen, um den integrierten Tor-Client zu verwenden.",
            ["tor_browse"]="tor.exe auswählen…",["tor_detect"]="Prüfen",
            ["tor_found"]="tor.exe gefunden: {0}",["tor_not_found"]="tor.exe nicht gefunden. Für den integrierten Tor-Client das Feld leeren.",
            ["tor_lyrebird"]="Die Bridge-Liste nutzt obfs4-Bridges — legen Sie lyrebird.exe neben tor.exe (im Tor Expert Bundle enthalten) oder entfernen Sie die obfs4-Bridges.",
            ["tor_bridge_type"]="snowflake- und meek-Bridges brauchen eigene Hilfsprogramme, die hier nicht enthalten sind — bitte verwenden Sie obfs4- oder Standard-Bridges.",
            ["tor_bridges"]="Bridges, eine pro Zeile (optional)",
            ["tor_bridges_hint"]="Der Provider blockiert Tor? Fügen Sie Bridges von bridges.torproject.org ein. obfs4-Bridges brauchen lyrebird.exe neben tor.exe (aus dem Expert Bundle). Beispiel: obfs4 192.0.2.1:443 6Ed8… cert=AbCd123… iat-mode=0",
            ["tor_open"]="Tor-Fenster öffnen",["tor_window_title"]="Tor",
            ["tor_status_idle"]="Bereit zum Start",["tor_status_starting"]="Tor wird gestartet…",
            ["tor_status_connecting"]="Verbindung zu Tor… {0}%",["tor_status_ready"]="Tor ist verbunden",
            ["tor_status_error"]="Tor konnte nicht starten: {0}",["tor_exited"]="Tor beendet (Code {0})",
            ["tor_new_identity"]="Neue Identität",["tor_identity_done"]="Neue Verbindung angefordert",["tor_identity_fail"]="Identität konnte nicht gewechselt werden",
            ["tor_home_title"]="StenBrowser Tor",["tor_home_sub"]="Tor garantiert keine Anonymität. Eine Anmeldung kann dich identifizieren.",
            ["tor_go"]="Los",["tor_search"]="DuckDuckGo .onion durchsuchen",["tor_search_hint"]="Suche, Webadresse oder .onion",
        },
    };
    static readonly Dictionary<string,string> Ru = new Dictionary<string,string> {
        ["new_tab"]="Новая вкладка",["private_tab"]="Приватная вкладка",["settings"]="Настройки",
        ["bookmarks"]="Закладки",["history"]="История",["downloads"]="Загрузки",
        ["tabs"]="Вкладки",["plugins"]="Плагины",["translator"]="Переводчик",["devtools"]="DevTools",["about"]="О браузере",
        ["search_placeholder"]="Поиск, адрес сайта или путь к файлу",
        ["home_search_placeholder"]="Введите запрос, адрес сайта или путь к файлу",
        ["open_file"]="Открыть файл",["customize"]="Настроить",
        ["back"]="Назад",["forward"]="Вперёд",["reload"]="Обновить",["stop"]="Остановить загрузку",["home"]="На главную",
        ["split"]="Два сайта рядом",["menu"]="Меню StenBrowser",
        ["new_window"]="Новое окно",["reopen_tab"]="Вернуть закрытую вкладку",["all_tabs"]="Все вкладки",
        ["show_bookmarks_bar"]="Показать панель закладок",["hide_bookmarks_bar"]="Скрыть панель закладок",
        ["dark_theme"]="Тёмная тема",["light_theme"]="Светлая тема",["system_theme"]="Системная",
        ["fullscreen"]="На весь экран",["print"]="Печать",["translate_page"]="Перевести страницу",
        ["show_original"]="Показать оригинал",["translating"]="Перевод…",
        ["close"]="Закрыть",["search"]="Поиск",["clear_history"]="Очистить историю",["clear_done"]="Убрать завершённые",
        ["open_computer_file"]="Открыть файл с компьютера…",["cancel"]="Отменить",["pause"]="Пауза",["resume"]="Продолжить",
        ["open"]="Открыть",["show_folder"]="Показать в папке",["open_in_tab"]="Во вкладке",
        ["completed"]="Загружено",["interrupted"]="Прервано",["downloading"]="Загрузка…",["paused"]="Пауза",
        ["add"]="Добавить",["pin_tab"]="Закрепить вкладку",["unpin_tab"]="Открепить вкладку",["duplicate"]="Дублировать",
        ["move"]="Переместить",["copy_url"]="Копировать адрес",["close_right"]="Закрыть вкладки справа",["close_others"]="Закрыть другие вкладки",
        ["close_tab"]="Закрыть вкладку",["general"]="Основные",["appearance"]="Внешний вид",["customization"]="Кастомизация",
        ["optimization"]="Оптимизация",["privacy"]="Приватность",["files"]="Загрузки и файлы",
        ["search_settings"]="Поиск по всем настройкам…",["language"]="Язык интерфейса",
        ["greeting_morning"]="Доброе утро",["greeting_day"]="Добрый день",["greeting_evening"]="Добрый вечер",["greeting_night"]="Доброй ночи",
        ["private_hint"]="StenBrowser не сохраняет просмотры этой вкладки в истории.",
        ["find_btn"]="Найти",["pick_engine"]="Выбрать поисковик",
        ["translate_to"]="Перевести на",["translate_now"]="Перевести",["quick_translate"]="Быстрый переводчик текста",
        ["enter_text"]="Введите текст для перевода…",
        ["bookmark_tip"]="Добавить закладку",["bookmark_rm_tip"]="Убрать закладку",
        ["plugins_hint"]="Встроенные плагины, свои JS/CSS скрипты и расширения Chrome/Edge.",
        ["tab_sleeping"]="Спит · экономия ОЗУ",["tab_deferred"]="Отложена · нажмите, чтобы запустить",
        ["recently_closed"]="Недавно закрытые",
        ["copy"]="Копировать",["remove"]="Убрать",["save_file"]="Сохранить файл",["ui_language"]="Язык интерфейса",
        ["text_translator"]="Быстрый переводчик текста",["nothing_to_translate"]="Нет текста для перевода",
        ["translated_ok"]="Переведено",["translate_failed"]="Не удалось перевести",
        ["plugins_builtin"]="Встроенные плагины",["plugins_custom"]="Свои JS / CSS плагины",
        ["dl_cancel_confirm"]="Отменить загрузку?",["dl_done"]="Загружено",["dl_file"]="Файл",
        ["dl_folder"]="Показать в папке",["dl_hint"]="Нажмите на файл, чтобы показать его в Проводнике, или откройте любой локальный файл кнопкой ниже.",
        ["dl_history"]="История загрузок",["dl_interrupted"]="Прервано",["dl_open_tab"]="Во вкладке",
        ["dl_pause"]="Пауза",["dl_paused"]="Пауза",["dl_resume"]="Продолжить",
            ["restore_win"]="Восстановить",
            ["maximize_win"]="Развернуть",
            ["minimize_win"]="Свернуть",
            ["close_app"]="Закрыть StenBrowser",
            ["tabs_list"]="Список вкладок",
            ["zoom_label"]="Масштаб",
            ["zoom_in"]="Увеличить",
            ["zoom_out"]="Уменьшить",
            ["zoom_reset"]="Сбросить",
            ["exit_split"]="Выйти из разделения",
            ["sound"]="Звук",
            ["mute"]="Отключить звук",
            ["unmute"]="Включить звук",
            ["launch_tab"]="Запустить вкладку",
            ["move_left"]="Влево",
            ["move_right"]="Вправо",
            ["move_start"]="В начало",
            ["move_end"]="В конец",
            ["to_new_window"]="В новое окно",
            ["to_window"]="В окно",
            ["move_up"]="Переместить выше",
            ["move_down"]="Переместить ниже",
            ["detach_window"]="Вынести в новое окно",
            ["open_in_new_tab"]="Открыть в новой вкладке",
            ["edit"]="Изменить",
            ["delete_bookmark"]="Удалить закладку",
            ["bookmarks_bar_empty"]="Перетащите сюда ссылку или нажмите ☆ в адресной строке",
            ["add_shortcut"]="Добавить ярлык",
            ["to_tab"]="К вкладке",
            ["bookmark"]="Закладка",
            ["shortcut"]="Ярлык",
            ["history_item"]="История",
            ["launch_all"]="Запустить все",
            ["show_panel"]="Показать панель",
            ["hide_panel"]="Скрыть панель",
            ["export"]="Экспорт",
            ["import"]="Импорт",
            ["no_matches"]="Совпадений нет. Попробуйте другое название или адрес.",
            ["history_empty"]="Здесь появятся посещённые страницы.",
            ["marks_empty"]="Нажмите на звезду в адресной строке или перетащите ссылку на панель закладок.",
            ["downloads_empty"]="Загрузок за этот сеанс пока нет.",
            ["clear_history_confirm"]="Удалить все записи из истории StenBrowser? Закладки сохранятся.",
            ["pin_name"]="Название",
            ["pin_name_ph"]="Например, Почта",
            ["pin_url"]="Адрес сайта",
            ["pin_url_err"]="Введите адрес сайта, например example.com",
            ["save"]="Сохранить",
            ["window_word"]="Окно",
            ["file_word"]="Файл",
            ["new_tab_short"]="+ Вкладка",
            ["inspect_side"]="Просмотреть код (сбоку)",
            ["devtools_detach"]="Открепить DevTools в отдельное окно",
            ["devtools_need_page"]="Откройте любую веб-страницу, чтобы использовать DevTools.",
            ["devtools_loading"]="Открываем DevTools…",
            ["devtools_open_prompt"]="Для этой вкладки DevTools ещё не открыт.",
            ["devtools_open_tab"]="Открыть DevTools для этой вкладки",
            ["devtools_embed_failed"]="Не удалось автоматически встроить окно DevTools.",
            ["devtools_side_suffix"]=" (сбоку)",
            ["update_available"]="Доступна новая версия: StenBrowser {0} (у вас {1})",
            ["update_now"]="Обновить сейчас",
            ["update_downloading"]="Загрузка обновления… {0}%",
            ["update_installing"]="Установка обновления и перезапуск…",
            ["update_check"]="Проверить обновления",
            ["update_checking"]="Проверка…",
            ["update_latest"]="У вас установлена последняя версия ({0}).",
            ["update_error"]="Ошибка обновления: {0}",
            ["update_readonly"]="Нет прав на запись в папку StenBrowser. Переместите StenBrowser.exe или скачайте обновление вручную.",
            ["loading"]="Загрузка…",
            ["not_loaded"]="Не загружена",
            ["error_open_page"]="Не удалось открыть страницу",
            ["retry"]="Повторить",
            ["open_in_app"]="Открыть в программе",
            ["try_open_in_browser"]="Попробовать открыть в браузере",
            ["local_file_tip"]="Локальный файл на компьютере",
            ["https_tip"]="Защищённое соединение HTTPS",
            ["check_url_tip"]="Проверьте адрес сайта",
            ["search_tip"]="Поиск",
            ["settings_tip"]="Настройки StenBrowser",
            ["confirm_close_prefix"]="Закрыть StenBrowser и все открытые вкладки (",
            ["confirm_close_suffix"]=")?",
            ["tab_abbr"]="вкл.",
            ["ext_section"]="Расширения Chrome / Edge",
            ["ext_hint"]="Можно подключить распакованное расширение (папку с manifest.json).",
            ["ext_add"]="Подключить папку расширения…",
            ["plugins_live_hint"]="Изменения CSS/JS плагинов применяются сразу к открытым вкладкам и после перезагрузки.",
            ["plugins_custom_empty"]="Вы можете подключить любые свои .js или .css плагины.",
            ["plugins_add_js"]="+ Добавить .js / .css",
            ["set_show_translator"]="Показывать кнопку переводчика в панели",
            ["set_show_translator_desc"]="Встроенный перевод страниц и текста (Ctrl+Shift+L)",
            ["set_search_default"]="Поиск по умолчанию",
            ["set_search_custom"]="Своя поисковая строка (необязательно, используйте {q})",
            ["set_search_custom_ph"]="Например, https://example.com/search?q={q}",
            ["set_sug_local"]="Подсказки в адресной строке и на главной",
            ["set_sug_local_desc"]="Открытые вкладки, закладки, ярлыки и история",
            ["set_sug_online"]="Живые онлайн-предложения поисковика",
            ["set_sug_online_desc"]="Подгружаются с выбранного поисковика (отключено в приватных вкладках)",
            ["set_startup"]="Запуск браузера",
            ["set_startup_new"]="Открывать новую вкладку",
            ["set_startup_restore"]="Восстанавливать прошлые вкладки",
            ["set_startup_url"]="Открывать заданную страницу",
            ["set_theme"]="Тема оформления",
            ["set_accent"]="Акцентный цвет",
            ["set_corners"]="Скругление элементов",
            ["set_font"]="Шрифт интерфейса",
            ["set_scale"]="Масштаб интерфейса",
            ["set_wallpaper"]="Фон новой вкладки",
            ["set_wallpaper_pick"]="Выбрать свою картинку…",
            ["set_wallpaper_dim"]="Затемнение фона",
            ["set_home_elements"]="Элементы стартовой страницы",
            ["set_show_clock"]="Показывать часы",
            ["set_clock_24"]="24-часовой формат времени",
            ["set_show_sec"]="Показывать секунды",
            ["set_show_greeting"]="Показывать приветствие",
            ["set_custom_greeting"]="Свой текст приветствия",
            ["set_show_shortcuts"]="Показывать ярлыки сайтов",
            ["set_toolbar"]="Панель инструментов",
            ["set_show_home"]="Кнопка «Домой»",
            ["set_show_bookmarks"]="Панель закладок",
            ["set_show_openfile"]="Кнопка «Открыть файл»",
            ["set_show_loading"]="Индикатор загрузки",
            ["set_compact_tabs"]="Компактные вкладки",
            ["set_always_close"]="Всегда показывать крестик на вкладках",
            ["set_tab_width"]="Ширина вкладок",
            ["set_zoom_default"]="Масштаб страниц по умолчанию",
            ["set_tabs_behavior"]="Поведение вкладок",
            ["set_open_next"]="Открывать новые вкладки рядом с текущей",
            ["set_switch_new"]="Переключаться на новую вкладку",
            ["set_confirm_close"]="Спрашивать при закрытии нескольких вкладок",
            ["set_open_files_new"]="Открывать файлы в новой вкладке",
            ["set_perf"]="Производительность и память",
            ["set_animations"]="Плавные анимации интерфейса",
            ["set_lazy_restore"]="Отложенная загрузка вкладок при старте",
            ["set_auto_sleep"]="Усыплять неактивные вкладки",
            ["set_hw_accel"]="Аппаратное ускорение (GPU)",
            ["set_mute_bg"]="Автоматически заглушать фоновые вкладки",
            ["set_free_ram"]="Освободить память сейчас",
            ["set_tracking"]="Защита от отслеживания",
            ["set_save_history"]="Сохранять историю просмотров",
            ["set_autofill"]="Автозаполнение форм",
            ["set_save_pwd"]="Предлагать сохранять пароли",
            ["set_scripts"]="Разрешить JavaScript на сайтах",
            ["set_popups"]="Блокировать всплывающие окна",
            ["set_statusbar"]="Показывать URL при наведении",
            ["set_devtools"]="Разрешить DevTools (F12)",
            ["set_clear_exit"]="Очищать историю при выходе",
            ["set_clear_data"]="Очистка данных",
            ["set_dl_folder"]="Папка загрузок",
            ["set_choose_folder"]="Выбрать папку…",
            ["set_default"]="По умолчанию",
            ["set_open_folder"]="Открыть папку",
            ["set_ask_dl"]="Спрашивать, куда сохранять каждый файл",
            ["set_open_dl_start"]="Открывать панель загрузок при скачивании",
            ["set_profile"]="Профиль и данные",
            ["set_profile_folder"]="Папка профиля",
            ["set_reset"]="Сбросить настройки по умолчанию",
            ["set_not_found"]="Настроек не найдено:",
            ["tabs_and_windows"]="Вкладки и окна",
            ["system_downloads"]="Системная папка «Загрузки»",
            ["set_show_logo"]="Показывать логотип StenBrowser",
            ["set_show_date"]="Показывать дату под часами",
            ["set_shortcut_labels"]="Показывать названия ярлыков",
            ["set_home_motion"]="Анимировать небо",
            ["wall_valley"]="Долина",
            ["wall_honey"]="Мёд",
            ["wall_graphite"]="Графит",
            ["wall_custom"]="Свой фон",
            ["wall_dusk"]="Сумерки",
            ["wall_north"]="Север",
            ["wall_same"]="Как на главной",
            ["tor_anonymity"]="Полная анонимность",
            ["tor_connect"]="Подключиться",
            ["tor_configure"]="Настройки Tor",
            ["tor_missing"]="Файл tor.exe не найден",
            ["tor_failed"]="Не удалось подключиться",
            ["tor_connect_first"]="Сначала подключитесь к Tor",
            ["tor_local_bridges"]="Брать активные мосты obfs4 из установленного Tor Browser, если список пуст",
            ["tor_auto"]="Подключаться при открытии окна Tor",
            ["tor_downloads"]="Блокировать скачивание файлов",
            ["tor_blocked"]="Скачивание заблокировано",
            ["tor_title"]="Tor",["tor_desc"]="В окне Tor используется отдельный приватный профиль. Поисковые подсказки и общая история отключены.",
            ["tor_disclaimer"]="В StenBrowser нет защиты от цифровых отпечатков на уровне Tor Browser. Сайты могут узнать ваше устройство.",
            ["tor_path"]="Путь к tor.exe",["tor_path_hint"]="Оставьте поле пустым, чтобы использовать встроенный Tor.",
            ["tor_browse"]="Выбрать tor.exe…",["tor_detect"]="Проверить",
            ["tor_found"]="tor.exe найден: {0}",["tor_not_found"]="Файл tor.exe не найден. Очистите поле пути, чтобы использовать встроенный Tor.",
            ["tor_lyrebird"]="Указаны obfs4-мосты, нужен lyrebird.exe рядом с tor.exe (есть в Tor Expert Bundle). Скачайте его или уберите obfs4-мосты.",
            ["tor_bridge_type"]="Мосты snowflake и meek требуют собственных программ-помощников, которых здесь нет — пожалуйста, используйте мосты obfs4 или обычные.",
            ["tor_bridges"]="Мосты, по одному в строке (необязательно)",
            ["tor_bridges_hint"]="Провайдер режет Tor? Вставьте мосты с bridges.torproject.org. Для obfs4 нужен lyrebird.exe рядом с tor.exe (из Expert Bundle). Пример: obfs4 192.0.2.1:443 6Ed8… cert=AbCd123… iat-mode=0",
            ["tor_open"]="Открыть Tor-окно",["tor_window_title"]="Tor",
            ["tor_status_idle"]="Готов к запуску",["tor_status_starting"]="Запускаем Tor…",
            ["tor_status_connecting"]="Подключаемся к Tor… {0}%",["tor_status_ready"]="Tor подключён",
            ["tor_status_error"]="Tor не запустился: {0}",["tor_exited"]="Tor завершил работу (код {0})",
            ["tor_new_identity"]="Новая личность",["tor_identity_done"]="Запрошена новая цепочка Tor",["tor_identity_fail"]="Не удалось сменить личность",
            ["tor_home_title"]="StenBrowser Tor",["tor_home_sub"]="Tor не гарантирует анонимность. При входе в аккаунт сайт узнает вас.",
            ["tor_go"]="Перейти",["tor_search"]="Искать через DuckDuckGo .onion",["tor_search_hint"]="Поиск, адрес сайта или .onion",
    };
    static readonly Dictionary<string,Dictionary<string,string>> OrderDict=new Dictionary<string,Dictionary<string,string>> {
        ["ru"]=new Dictionary<string,string> {
            ["order_title"]="Порядок",["order_spaces"]="Пространства",["order_planet_tip"]="Пространства",
            ["order_modal_title"]="Какое пространство выбрать?",
            ["order_modal_sub"]="У каждого — своя тема, акцент, обои, поисковик и набор вкладок.",
            ["order_space_current"]="сейчас",["order_space_new"]="Новое пространство",["order_space_create"]="Создать пространство",
            ["order_clean_banner"]="Может закроем?",["order_dupes"]="дубликаты",["order_sleep"]="спящие",["order_nottoday"]="не сегодня",
            ["order_clean_action"]="Убрать лишнее",["order_clean_left"]="Оставить",["order_freed"]="освободим ~{0} МБ",
            ["order_folders"]="Папки",["order_saved_folders"]="Сохранённые папки",["order_no_folders"]="Сохранённых папок пока нет",
            ["order_folder_all"]="Открыть всё",["order_folder_collapse"]="Свернуть",["order_folder_close"]="Закрыть в папку",["order_folder_out"]="Убрать из папки",
            ["order_folder_del"]="Удалить папку",["order_folder_new"]="Новая папка",
            ["order_domain_group"]="Собрать домен «{0}» в папку ({1})",["order_domain_tab"]="Собрать вкладки с домена {0}",
            ["order_kids_title"]="Родительский контроль",["order_kids_text"]="Сайт не входит в список разрешённых в пространстве «Дети».",
            ["order_kids_back"]="Назад",["order_rule_learned"]="Правило сохранено: {0} → {1}",
            ["order_rules"]="Правила папок",["order_rule_forget"]="Забыть",
            ["order_space_delete"]="Удалить пространство",["order_kid_allowed"]="Разрешённые сайты (через запятую)",
            ["order_kid_toggle"]="Детский режим (белый список, без рекламы)",["order_hint"]="1–9 — выбор · Esc — закрыть · Ctrl+Space — следующее пространство",["order_space_icon"]="Иконка",["order_space_color"]="Цвет",["order_spaces_empty"]="Пространств пока нет",["order_spaces_empty_sub"]="Создайте первое — своё пространство для работы, отдыха или детей: свои вкладки, папки, тема, обои и поисковик.",
        },
        ["en"]=new Dictionary<string,string> {
            ["order_title"]="Order",["order_spaces"]="Spaces",["order_planet_tip"]="Spaces",
            ["order_modal_title"]="Which space should we pick?",
            ["order_modal_sub"]="Each space has its own theme, accent, wallpaper, search engine and set of tabs.",
            ["order_space_current"]="current",["order_space_new"]="New space",["order_space_create"]="Create space",
            ["order_clean_banner"]="Maybe close some?",["order_dupes"]="duplicates",["order_sleep"]="sleeping",["order_nottoday"]="not today",
            ["order_clean_action"]="Clean up",["order_clean_left"]="Keep them",["order_freed"]="free ~{0} MB",
            ["order_folders"]="Folders",["order_saved_folders"]="Saved folders",["order_no_folders"]="No saved folders yet",
            ["order_folder_all"]="Open all",["order_folder_collapse"]="Collapse",["order_folder_close"]="Close into folder",["order_folder_out"]="Remove from folder",
            ["order_folder_del"]="Delete folder",["order_folder_new"]="New folder",
            ["order_domain_group"]="Collect {0} tabs into a folder ({1})",["order_domain_tab"]="Collect tabs from {0}",
            ["order_kids_title"]="Parental controls",["order_kids_text"]="This site is not on the allowed list in the Kids space.",
            ["order_kids_back"]="Back",["order_rule_learned"]="Rule saved: {0} → {1}",
            ["order_rules"]="Folder rules",["order_rule_forget"]="Forget",
            ["order_space_delete"]="Delete space",["order_kid_allowed"]="Allowed sites (comma separated)",
            ["order_kid_toggle"]="Kids mode (allow-list, no ads)",["order_hint"]="1–9 — pick · Esc — close · Ctrl+Space — next space",["order_space_icon"]="Icon",["order_space_color"]="Color",["order_spaces_empty"]="No spaces yet",["order_spaces_empty_sub"]="Create your first — a space for work, rest or kids: its own tabs, folders, theme, wallpaper and search engine.",
        },
        ["uk"]=new Dictionary<string,string> {
            ["order_title"]="Порядок",["order_spaces"]="Простори",["order_planet_tip"]="Простори",
            ["order_modal_title"]="Який простір обрати?",
            ["order_modal_sub"]="У кожного — своя тема, акцент, шпалери, пошуковик і набір вкладок.",
            ["order_space_current"]="зараз",["order_space_new"]="Новий простір",["order_space_create"]="Створити простір",
            ["order_clean_banner"]="Може закриємо?",["order_dupes"]="дублікати",["order_sleep"]="сплячі",["order_nottoday"]="не сьогодні",
            ["order_clean_action"]="Прибрати зайве",["order_clean_left"]="Залишити",["order_freed"]="звільнимо ~{0} МБ",
            ["order_folders"]="Папки",["order_saved_folders"]="Збережені папки",["order_no_folders"]="Збережених папок ще немає",
            ["order_folder_all"]="Відкрити все",["order_folder_collapse"]="Згорнути",["order_folder_close"]="Закрити в папку",["order_folder_out"]="Прибрати з папки",
            ["order_folder_del"]="Видалити папку",["order_folder_new"]="Нова папка",
            ["order_domain_group"]="Зібрати домен «{0}» у папку ({1})",["order_domain_tab"]="Зібрати вкладки з домену {0}",
            ["order_kids_title"]="Батьківський контроль",["order_kids_text"]="Сайт не входить до списку дозволених у просторі «Діти».",
            ["order_kids_back"]="Назад",["order_rule_learned"]="Правило збережено: {0} → {1}",
            ["order_rules"]="Правила папок",["order_rule_forget"]="Забути",
            ["order_space_delete"]="Видалити простір",["order_kid_allowed"]="Дозволені сайти (через кому)",
            ["order_kid_toggle"]="Дитячий режим (білий список, без реклами)",["order_hint"]="1–9 — вибір · Esc — закрити · Ctrl+Space — наступний простір",["order_space_icon"]="Іконка",["order_space_color"]="Колір",["order_spaces_empty"]="Просторів ще немає",["order_spaces_empty_sub"]="Створіть перший — свій простір для роботи, відпочинку чи дітей: свої вкладки, папки, тема, шпалери й пошуковик.",
        },
        ["kk"]=new Dictionary<string,string> {
            ["order_title"]="Тәртіп",["order_spaces"]="Кеңістіктер",["order_planet_tip"]="Кеңістіктер",
            ["order_modal_title"]="Қандай кеңістік таңдаймыз?",
            ["order_modal_sub"]="Әрбірінің өз тақырыбы, екпіні, тұсқағазы, іздеу жүйесі және қойындылары бар.",
            ["order_space_current"]="қазір",["order_space_new"]="Жаңа кеңістік",["order_space_create"]="Кеңістік жасау",
            ["order_clean_banner"]="Жабамыз ба?",["order_dupes"]="көшірмелер",["order_sleep"]="ұйықтағандар",["order_nottoday"]="бүгін емес",
            ["order_clean_action"]="Артығын тазалау",["order_clean_left"]="Қалдыру",["order_freed"]="~{0} МБ босатамыз",
            ["order_folders"]="Қалталар",["order_saved_folders"]="Сақталған қалталар",["order_no_folders"]="Әзірге сақталған қалта жоқ",
            ["order_folder_all"]="Бәрін ашу",["order_folder_collapse"]="Жинау",["order_folder_close"]="Қалтаға жабу",["order_folder_out"]="Қалтадан шығару",
            ["order_folder_del"]="Қалтаны жою",["order_folder_new"]="Жаңа қалта",
            ["order_domain_group"]="«{0}» доменін қалтаға жинақтау ({1})",["order_domain_tab"]="{0} доменінен қойындыларды жинау",
            ["order_kids_title"]="Ата-аналық бақылау",["order_kids_text"]="Сайт «Балалар» кеңістігінің рұқсат етілген тізімінде жоқ.",
            ["order_kids_back"]="Артқа",["order_rule_learned"]="Ереже сақталды: {0} → {1}",
            ["order_rules"]="Қалта ережелері",["order_rule_forget"]="Ұмыту",
            ["order_space_delete"]="Кеңістікті жою",["order_kid_allowed"]="Рұқсат етілген сайттар (үтір арқылы)",
            ["order_kid_toggle"]="Балалар режимі (ақ тізім, жарнамасыз)",["order_hint"]="1–9 — таңдау · Esc — жабу · Ctrl+Space — келесі кеңістік",["order_space_icon"]="Белгіше",["order_space_color"]="Түс",["order_spaces_empty"]="Кеңістік әзірге жоқ",["order_spaces_empty_sub"]="Біріншісін жасаңыз — жұмыс, демалыс немесе балаларға арналған кеңістік: өз қойындыларыңыз, қалталарыңыз, тақырып, тұсқағаз және іздеу жүйесі.",
        },
        ["de"]=new Dictionary<string,string> {
            ["order_title"]="Ordnung",["order_spaces"]="Spaces",["order_planet_tip"]="Spaces",
            ["order_modal_title"]="Welchen Space wählen?",
            ["order_modal_sub"]="Jeder Space hat eigenes Thema, Akzent, Wallpaper, Suchmaschine und Tabs.",
            ["order_space_current"]="aktuell",["order_space_new"]="Neuer Space",["order_space_create"]="Space erstellen",
            ["order_clean_banner"]="Vielleicht aufräumen?",["order_dupes"]="Duplikate",["order_sleep"]="schlafende",["order_nottoday"]="heute nicht",
            ["order_clean_action"]="Aufräumen",["order_clean_left"]="Behalten",["order_freed"]="ca. ~{0} MB freigeben",
            ["order_folders"]="Ordner",["order_saved_folders"]="Gespeicherte Ordner",["order_no_folders"]="Noch keine gespeicherten Ordner",
            ["order_folder_all"]="Alle öffnen",["order_folder_collapse"]="Einklappen",["order_folder_close"]="In Ordner schließen",["order_folder_out"]="Aus Ordner entfernen",
            ["order_folder_del"]="Ordner löschen",["order_folder_new"]="Neuer Ordner",
            ["order_domain_group"]="Domain „{0}“ in Ordner sammeln ({1})",["order_domain_tab"]="Tabs von {0} sammeln",
            ["order_kids_title"]="Kindersicherung",["order_kids_text"]="Diese Website steht im Space „Kinder“ nicht auf der erlaubten Liste.",
            ["order_kids_back"]="Zurück",["order_rule_learned"]="Regel gespeichert: {0} → {1}",
            ["order_rules"]="Ordner-Regeln",["order_rule_forget"]="Vergessen",
            ["order_space_delete"]="Space löschen",["order_kid_allowed"]="Erlaubte Seiten (kommagetrennt)",
            ["order_kid_toggle"]="Kindermodus (Whitelist, keine Werbung)",["order_hint"]="1–9 — wählen · Esc — schließen · Ctrl+Space — nächster Space",["order_space_icon"]="Symbol",["order_space_color"]="Farbe",["order_spaces_empty"]="Noch keine Spaces",["order_spaces_empty_sub"]="Erstellen Sie den ersten — einen Space für Arbeit, Erholung oder Kinder: eigene Tabs, Ordner, Thema, Hintergrund und Suchmaschine.",
        },
    };
    public static string T(string key) {
        if(Current!="ru" && Dict.TryGetValue(Current,out var d) && d.TryGetValue(key,out var val)) return val;
        if(Ru.TryGetValue(key,out var ruVal)) return ruVal;
        if(OrderDict.TryGetValue(Current,out var od) && od.TryGetValue(key,out var oval)) return oval;
        if(OrderDict.TryGetValue("ru",out var oru) && oru.TryGetValue(key,out var oruVal)) return oruVal;
        return key;
    }
    public static string CultureFor(string code) {
        var found=Languages.FirstOrDefault(x=>x.Code==code);
        return string.IsNullOrEmpty(found.Culture)?"ru-RU":found.Culture;
    }
 }

 public sealed class SpaceDef {
    public List<Link> Pins {get;set;}
    public List<string> PinnedSites {get;set;}=new List<string>();
    public int Id {get;set;}
    public string Name {get;set;}="";
    public string Emoji {get;set;}="";
    public string Color {get;set;}="#FFCF36";
    public int AppTheme {get;set;}=2;    // 0 светлая, 1 тёмная, 2 системная
    public int AccentIndex {get;set;}=0;
    public int Theme {get;set;}=0;       // 0 Долина, 1 Мёд, 2 Графит, 3 свой фон
    public string CustomWallpaper {get;set;}="";
    public int Engine {get;set;}=0;
    public bool KidsMode {get;set;}=false;
    public List<string> AllowedDomains {get;set;}=new List<string>();
 }

 public sealed class FolderDef {
    public int Id {get;set;}
    public int SpaceId {get;set;}
    public string Name {get;set;}="";
    public string Color {get;set;}="#8E6CEF";
    public List<string> Urls {get;set;}=new List<string>();   // сохранённые вкладки закрытой папки
 }

 public sealed class OrderRule {
    public string Domain {get;set;}="";
    public int FolderId {get;set;}
 }

 public sealed class OrderSessionItem {
    public string Url {get;set;}="";
    public string Title {get;set;}="";
    public bool Pinned {get;set;}
    public int SpaceId {get;set;}
    public int FolderId {get;set;}
    public long LastActive {get;set;}
 }

 public sealed class Preferences {
    // Language & Translator
    public string Language {get;set;}="ru";
    public string TranslateTarget {get;set;}="ru";
    public bool ShowTranslator {get;set;}=true;

    // Search & start page wallpaper
    public int Engine {get;set;}
    public string CustomSearchUrl {get;set;}="";
    public int Theme {get;set;} // 0 = Долина, 1 = Мёд, 2 = Графит, 3 = Свой фон, 4 = Сумерки, 5 = Север
    public string CustomWallpaper {get;set;}="";
    public int WallpaperDim {get;set;}=15;
    public bool Clock {get;set;}=true;
    public bool Clock24 {get;set;}=true;
    public bool ShowSeconds {get;set;}=false;
    public bool ShowGreeting {get;set;}=false;
    public string CustomGreeting {get;set;}="";
    public bool Shortcuts {get;set;}=true;
    public bool ShowShortcutLabels {get;set;}=true;
    public bool ShowDate {get;set;}=true;
    public bool ShowHomeLogo {get;set;}=true;
    public bool HomeMotion {get;set;}=true;
    public bool Restore {get;set;}
    public bool Maximized {get;set;}=true;
    public double Width {get;set;}=1260;
    public double Height {get;set;}=820;
    public int Last {get;set;}

    // Theme & Customization (DEFAULT = System theme on first launch!)
    public int AppTheme {get;set;}=2; // 0 = Светлая, 1 = Тёмная, 2 = Системная
    public int AccentIndex {get;set;}=0;
    public int CornerStyle {get;set;}=1;
    public int FontIndex {get;set;}=0;
    public double UiScale {get;set;}=1.0;
    public int TabWidthMode {get;set;}=0;
    public bool ShowHome {get;set;}=true;
    public bool ShowBookmarksBar {get;set;}=false;
    public bool ShowOpenFile {get;set;}=true;
    public bool ShowSuggestions {get;set;}=true;
    public bool OnlineSuggestions {get;set;}=true;
    public bool ShowLoadingBar {get;set;}=true;
    public bool CompactTabs {get;set;}=false;
    public bool AlwaysShowClose {get;set;}=false;
    public double DefaultZoom {get;set;}=1.0;

    // Optimization & Performance
    public bool Animations {get;set;}=true;
    public bool LazyRestore {get;set;}=true;
    public bool AutoSleepTabs {get;set;}=false;
    public int SleepMinutes {get;set;}=30;
    public bool HardwareAcceleration {get;set;}=true;
    public int DiskCacheMb {get;set;}=0;
    public bool MuteBackgroundTabs {get;set;}=false;

    // Startup & Tabs
    public int StartupMode {get;set;}=0;
    public string StartupUrl {get;set;}="";
    public string HomeUrl {get;set;}="";
    public bool OpenTabNext {get;set;}=true;
    public bool SwitchToNewTab {get;set;}=true;
    public bool ConfirmCloseMany {get;set;}=false;

    // Privacy & Security
    public bool SaveHistory {get;set;}=true;
    public bool Autofill {get;set;}=true;
    public bool SavePasswords {get;set;}=true;
    public bool EnableScripts {get;set;}=true;
    public bool StatusBar {get;set;}=true;
    public bool DevTools {get;set;}=true;
    public bool BlockPopups {get;set;}=true;
    public bool ClearOnExit {get;set;}=false;
    public int TrackingLevel {get;set;}=2;

    // Downloads & Files
    public string DownloadDir {get;set;}="";
    public bool AskDownloadPath {get;set;}=false;
    public bool OpenDownloadsOnStart {get;set;}=true;
    public bool OpenFilesInNewTab {get;set;}=true;

    // Plugins
    public List<string> EnabledPlugins {get;set;}=new List<string>{"cookie_hide"};
    public List<PluginItem> CustomPlugins {get;set;}=new List<PluginItem>();

    // Collections
    public List<string> Session {get;set;}=new List<string>();
    public List<string> PinnedUrls {get;set;}=new List<string>();
    public List<DownloadRecord> DownloadHistory {get;set;}=new List<DownloadRecord>();
    public List<Link> Pins {get;set;}=Defaults();
    public List<Link> History {get;set;}=new List<Link>();
    public List<Link> Marks {get;set;}=new List<Link>();

    // Order («Порядок»)
    public int OrderCleanupThreshold {get;set;}=15;
    public bool AutoFolders {get;set;}=true;
    public bool OrderSuggestions {get;set;}=true;
    public bool OrderShowFreedMb {get;set;}=true;
    public bool OrderShowPlanet {get;set;}=true;
    public List<SpaceDef> Spaces {get;set;}=new List<SpaceDef>();
    public List<FolderDef> OrderFolders {get;set;}=new List<FolderDef>();
    public List<OrderRule> OrderRules {get;set;}=new List<OrderRule>();
    public List<OrderSessionItem> OrderSession {get;set;}=new List<OrderSessionItem>();
    public int CurrentSpaceId {get;set;}
    public bool OrderPrefsInit {get;set;}=true;

    // Tor («Окно Tor»)
    public string TorExePath {get;set;}="";
    public string TorBridges {get;set;}="";
    public int TorSocksPort {get;set;}=9050;
    public int TorControlPort {get;set;}=9051;
    public bool TorAutoStart {get;set;}=true;
    public bool TorLocalBridges {get;set;}=true;
    public bool TorScripts {get;set;}=true;
    public bool TorBlockPopups {get;set;}=true;
    public bool TorBlockDownloads {get;set;}
    public int TorWallpaper {get;set;}=4; // -1 follows the ordinary start page
    public int TorEngine {get;set;}=-1; // -1 uses DuckDuckGo's onion service

    public static List<Link> Defaults() => new List<Link> {
        new Link("YouTube","https://www.youtube.com/","youtube"),
        new Link("Яндекс","https://ya.ru/","ya"),
        new Link("VK","https://vk.com/","vk"),
        new Link("Telegram","https://web.telegram.org/","tg"),
        new Link("GitHub","https://github.com/","github"),
    };
    static string FileName => Path.Combine(Boot.Root,"StenBrowser.json");
    static JavaScriptSerializer Serializer() => new JavaScriptSerializer {MaxJsonLength=32*1024*1024};
    public static Preferences Load() {
        try {
            var p=Serializer().Deserialize<Preferences>(File.ReadAllText(FileName));
            if(p==null) return new Preferences();
            p.Normalize();
            return p;
        } catch { return new Preferences(); }
    }
    public void Normalize() {
        if (string.IsNullOrEmpty(Language) || !Loc.Languages.Any(x=>x.Code==Language)) Language="ru";
        if (string.IsNullOrEmpty(TranslateTarget) || !Loc.TranslateLanguages.Any(x=>x.Code==TranslateTarget)) TranslateTarget=Language;
        if (Theme<0 || Theme>5) Theme=0;
        if (AppTheme<0 || AppTheme>2) AppTheme=2;
        if (AccentIndex<0 || AccentIndex>6) AccentIndex=0;
        if (CornerStyle<0 || CornerStyle>2) CornerStyle=1;
        if (FontIndex<0 || FontIndex>3) FontIndex=0;
        if (TabWidthMode<0 || TabWidthMode>2) TabWidthMode=0;
        if (Engine<0 || Engine>=Addresses.Engines.Length) Engine=0;
        if (StartupMode<0 || StartupMode>2) StartupMode=0;
        if (TrackingLevel<0 || TrackingLevel>3) TrackingLevel=2;
        if (DefaultZoom<0.5 || DefaultZoom>2.0) DefaultZoom=1.0;
        if (UiScale<0.85 || UiScale>1.25) UiScale=1.0;
        if (WallpaperDim<0 || WallpaperDim>75) WallpaperDim=15;
        if (SleepMinutes<1 || SleepMinutes>240) SleepMinutes=30;
        if (DiskCacheMb<0 || DiskCacheMb>4096) DiskCacheMb=0;
        if (Restore && StartupMode==0) StartupMode=1;
        CustomSearchUrl=CustomSearchUrl??"";
        CustomWallpaper=CustomWallpaper??"";
        CustomGreeting=CustomGreeting??"";
        StartupUrl=StartupUrl??"";
        HomeUrl=HomeUrl??"";
        DownloadDir=DownloadDir??"";
        EnabledPlugins=EnabledPlugins??new List<string>();
        CustomPlugins=CustomPlugins??new List<PluginItem>();
        DownloadHistory=DownloadHistory??new List<DownloadRecord>();
        Session=Session??new List<string>();
        PinnedUrls=PinnedUrls??new List<string>();
        Pins=Pins??Defaults();
        History=History??new List<Link>();
        Marks=Marks??new List<Link>();
        if(!OrderPrefsInit) {
            OrderCleanupThreshold=15;
            AutoFolders=true;OrderSuggestions=true;OrderShowFreedMb=true;OrderShowPlanet=true;
            OrderPrefsInit=true;
        }
        if(OrderCleanupThreshold<0) OrderCleanupThreshold=0;
        if(OrderCleanupThreshold>50) OrderCleanupThreshold=50;
        if(TorWallpaper!=-1 && TorWallpaper!=2 && TorWallpaper!=4 && TorWallpaper!=5) TorWallpaper=4;
        if(TorEngine < -1 || TorEngine>=Addresses.Engines.Length) TorEngine=-1;
        if(TorSocksPort<1024 || TorSocksPort>65535) TorSocksPort=9050;
        if(TorControlPort<1024 || TorControlPort>65535) TorControlPort=9051;
        TorExePath=(TorExePath??"").Trim();
        TorBridges=(TorBridges??"").Replace("\r\n","\n");
        Spaces=Spaces??new List<SpaceDef>();
        OrderFolders=OrderFolders??new List<FolderDef>();
        OrderRules=OrderRules??new List<OrderRule>();
        OrderSession=OrderSession??new List<OrderSessionItem>();
        foreach(var sp in Spaces) {
            if(sp.Pins==null)sp.Pins=Pins.Select(p=>new Link(p.Name,p.Url,p.Kind)).ToList();
            if(sp.PinnedSites==null)sp.PinnedSites=new List<string>();
            sp.AllowedDomains=sp.AllowedDomains??new List<string>();
            if(sp.Id<=0) sp.Id=(Spaces.Count==0?1:Spaces.Max(x=>x.Id)+1);
            if(string.IsNullOrWhiteSpace(sp.Name)) sp.Name=Loc.T("order_space_new");
            if(string.IsNullOrWhiteSpace(sp.Color)) sp.Color="#FFCF36";
        }
        foreach(var f in OrderFolders) {
            f.Urls=f.Urls??new List<string>();
            if(f.Id<=0) f.Id=(OrderFolders.Count==0?1:OrderFolders.Max(x=>x.Id)+1);
            if(string.IsNullOrWhiteSpace(f.Name)) f.Name=Loc.T("order_folder_new");
            if(string.IsNullOrWhiteSpace(f.Color)) f.Color="#8E6CEF";
        }
        OrderRules=OrderRules.Where(r=>r!=null && !string.IsNullOrWhiteSpace(r.Domain) && r.FolderId>0).ToList();
        OrderSession=OrderSession.Where(x=>x!=null && !string.IsNullOrWhiteSpace(x.Url)).ToList();
        var okFolders=new HashSet<int>(OrderFolders.Select(f=>f.Id));
        foreach(var item in OrderSession) if(item.FolderId!=0 && !okFolders.Contains(item.FolderId)) item.FolderId=0;
        if(Spaces.Count>0) {
            if(CurrentSpaceId<=0 || !Spaces.Any(s=>s.Id==CurrentSpaceId)) CurrentSpaceId=Spaces[0].Id;
            Pins=Spaces.First(sp=>sp.Id==CurrentSpaceId).Pins;
        } else CurrentSpaceId=0;
    }
    public void ResetDefaults(bool keepBookmarks) {
        var marks=keepBookmarks?new List<Link>(Marks):new List<Link>();
        var pins=keepBookmarks?new List<Link>(Pins):Defaults();
        var history=keepBookmarks?new List<Link>(History):new List<Link>();
        var fresh=new Preferences();
        Language=fresh.Language; TranslateTarget=fresh.TranslateTarget; ShowTranslator=fresh.ShowTranslator;
        Engine=fresh.Engine; CustomSearchUrl=fresh.CustomSearchUrl;
        Theme=fresh.Theme; CustomWallpaper=fresh.CustomWallpaper; WallpaperDim=fresh.WallpaperDim;
        AppTheme=fresh.AppTheme; AccentIndex=fresh.AccentIndex; CornerStyle=fresh.CornerStyle;
        FontIndex=fresh.FontIndex; UiScale=fresh.UiScale; TabWidthMode=fresh.TabWidthMode;
        Clock=fresh.Clock; Clock24=fresh.Clock24; ShowSeconds=fresh.ShowSeconds;
        ShowShortcutLabels=fresh.ShowShortcutLabels; ShowDate=fresh.ShowDate;
        ShowHomeLogo=fresh.ShowHomeLogo; HomeMotion=fresh.HomeMotion;
        TorAutoStart=fresh.TorAutoStart; TorLocalBridges=fresh.TorLocalBridges; TorScripts=fresh.TorScripts;
        TorBlockPopups=fresh.TorBlockPopups; TorBlockDownloads=fresh.TorBlockDownloads;
        TorWallpaper=fresh.TorWallpaper; TorEngine=fresh.TorEngine;
        ShowGreeting=fresh.ShowGreeting; CustomGreeting=fresh.CustomGreeting;
        Shortcuts=fresh.Shortcuts; Restore=fresh.Restore;
        ShowHome=fresh.ShowHome; ShowBookmarksBar=fresh.ShowBookmarksBar; ShowOpenFile=fresh.ShowOpenFile;
        ShowSuggestions=fresh.ShowSuggestions; OnlineSuggestions=fresh.OnlineSuggestions; ShowLoadingBar=fresh.ShowLoadingBar;
        CompactTabs=fresh.CompactTabs; AlwaysShowClose=fresh.AlwaysShowClose; DefaultZoom=fresh.DefaultZoom;
        Animations=fresh.Animations; LazyRestore=fresh.LazyRestore; AutoSleepTabs=fresh.AutoSleepTabs;
        SleepMinutes=fresh.SleepMinutes; HardwareAcceleration=fresh.HardwareAcceleration;
        DiskCacheMb=fresh.DiskCacheMb; MuteBackgroundTabs=fresh.MuteBackgroundTabs;
        StartupMode=fresh.StartupMode; StartupUrl=fresh.StartupUrl; HomeUrl=fresh.HomeUrl;
        OpenTabNext=fresh.OpenTabNext; SwitchToNewTab=fresh.SwitchToNewTab; ConfirmCloseMany=fresh.ConfirmCloseMany;
        SaveHistory=fresh.SaveHistory; Autofill=fresh.Autofill; SavePasswords=fresh.SavePasswords; EnableScripts=fresh.EnableScripts;
        StatusBar=fresh.StatusBar; DevTools=fresh.DevTools; BlockPopups=fresh.BlockPopups; ClearOnExit=fresh.ClearOnExit;
        TrackingLevel=fresh.TrackingLevel;
        DownloadDir=fresh.DownloadDir; AskDownloadPath=fresh.AskDownloadPath; OpenDownloadsOnStart=fresh.OpenDownloadsOnStart; OpenFilesInNewTab=fresh.OpenFilesInNewTab;
        EnabledPlugins=fresh.EnabledPlugins; CustomPlugins=new List<PluginItem>();
        OrderCleanupThreshold=15;AutoFolders=true;OrderSuggestions=true;OrderShowFreedMb=true;OrderShowPlanet=true;
        Spaces=new List<SpaceDef>();OrderFolders=new List<FolderDef>();OrderRules=new List<OrderRule>();OrderSession=new List<OrderSessionItem>();
        CurrentSpaceId=0;
        Marks=marks; Pins=pins; History=history;
        Normalize();
    }
    public void Save() {
        var activeSpace=Spaces.FirstOrDefault(sp=>sp.Id==CurrentSpaceId);
        if(activeSpace!=null)activeSpace.Pins=Pins;
        string tmp=FileName+"."+Guid.NewGuid().ToString("N")+".tmp";
        File.WriteAllText(tmp,Serializer().Serialize(this),Encoding.UTF8);
        if (File.Exists(FileName)) File.Replace(tmp,FileName,null); else File.Move(tmp,FileName);
    }
 }

 static class Addresses {
    public static readonly string[] Engines={"Google","Яндекс","DuckDuckGo","Bing","Brave"};
    public static readonly string[] EngineIcons={"google","ya","duck","bing","brave"};
    static readonly string[] Searches={
        "https://www.google.com/search?q=",
        "https://yandex.ru/search/?text=",
        "https://duckduckgo.com/?q=",
        "https://www.bing.com/search?q=",
        "https://search.brave.com/search?q="
    };
    static readonly string[] SuggestEndpoints={
        "https://suggestqueries.google.com/complete/search?client=firefox&hl=ru&q=",
        "https://suggest.yandex.ru/suggest-ya.cgi?uil=ru&v=4&part=",
        "https://duckduckgo.com/ac/?type=list&q=",
        "https://api.bing.com/osjson.aspx?language=ru&query=",
        "https://search.brave.com/api/suggest?q="
    };
    static readonly Regex Scheme = new Regex(@"^https?://",RegexOptions.IgnoreCase);
    static readonly Regex DrivePath = new Regex(@"^[a-zA-Z]:[\\/]");
    static readonly Regex HrefRegex = new Regex(@"href\s*=\s*[""']([^""']+)[""']",RegexOptions.IgnoreCase);
    static readonly HashSet<string> BrowserExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
        ".html",".htm",".xhtml",".mhtml",".mht",".pdf",".txt",".md",".csv",".log",".json",".xml",".svg",
        ".png",".jpg",".jpeg",".gif",".webp",".bmp",".ico",".avif",
        ".mp4",".webm",".ogg",".ogv",".mp3",".wav",".m4a",".aac",".flac"
    };
    public static string Web(string input) {
        string value=(input??"").Trim();
        if (value.Length==0 || value.Length>16000 || value.Any(Char.IsControl) || value.Contains("\\")) return null;
        bool explicitScheme=Scheme.IsMatch(value);
        string host=explicitScheme?Scheme.Replace(value,""):value;
        host=host.Split('/','?','#')[0];
        if(host.Contains("@") || host.Any(Char.IsWhiteSpace) || host.Length==0) return null;
        if(!explicitScheme && value.Any(Char.IsWhiteSpace)) return null;
        if(!explicitScheme) value=(Regex.IsMatch(host,@"^(localhost|127\.\d+\.\d+\.\d+|\[::1\])(:\d+)?$",RegexOptions.IgnoreCase)?"http://":"https://")+value;
        if(!Uri.TryCreate(value,UriKind.Absolute,out var u) || (u.Scheme!="http" && u.Scheme!="https") || u.UserInfo!="" || u.HostNameType==UriHostNameType.Basic) return null;
        if(!explicitScheme && u.HostNameType==UriHostNameType.Dns && !u.Host.TrimEnd('.').Contains(".") && !u.IsLoopback) return null;
        return u.AbsoluteUri;
    }
    public static string ExtractUrl(IDataObject data) {
        if(data==null) return null;
        try {
            if(data.GetDataPresent("StenBrowser.Link")) {
                var obj=data.GetData("StenBrowser.Link") as Link;
                if(obj!=null) return Web(obj.Url);
            }
        } catch {}
        string TryStream(string fmt,Encoding enc) {
            try {
                if(!data.GetDataPresent(fmt)) return null;
                var stream=data.GetData(fmt) as Stream;
                if(stream==null) return null;
                using(var ms=new MemoryStream()) {
                    stream.Position=0;stream.CopyTo(ms);
                    var raw=enc.GetString(ms.ToArray()).TrimEnd('\0').Trim();
                    return Web(raw.Split('\r','\n')[0].Trim());
                }
            } catch { return null; }
        }
        var u=TryStream("UniformResourceLocatorW",Encoding.Unicode);
        if(u!=null) return u;
        u=TryStream("UniformResourceLocator",Encoding.ASCII);
        if(u!=null) return u;
        try {
            foreach(var fmt in new[]{DataFormats.UnicodeText,DataFormats.Text}) {
                if(!data.GetDataPresent(fmt)) continue;
                var text=data.GetData(fmt) as string;
                if(string.IsNullOrWhiteSpace(text)) continue;
                foreach(var line in text.Split('\r','\n')) {
                    var candidate=Web(line.Trim());
                    if(candidate!=null) return candidate;
                }
            }
        } catch {}
        try {
            if(data.GetDataPresent(DataFormats.Html)) {
                var html=data.GetData(DataFormats.Html) as string;
                if(!string.IsNullOrEmpty(html)) {
                    var m=HrefRegex.Match(html);
                    if(m.Success) return Web(System.Net.WebUtility.HtmlDecode(m.Groups[1].Value));
                }
            }
        } catch {}
        return null;
    }
    public static string LocalFile(string input) {
        string value=(input??"").Trim().Trim('"');
        if(value.Length==0 || value.Length>4096 || value.Any(Char.IsControl)) return null;
        if(value.StartsWith("file://",StringComparison.OrdinalIgnoreCase)) {
            if(Uri.TryCreate(value,UriKind.Absolute,out var u) && u.IsFile && File.Exists(u.LocalPath)) return u.AbsoluteUri;
            return null;
        }
        if(DrivePath.IsMatch(value) || value.StartsWith(@"\\",StringComparison.Ordinal)) {
            try {
                string full=Path.GetFullPath(value);
                if(File.Exists(full)) return new Uri(full).AbsoluteUri;
            } catch {}
        }
        return null;
    }
    public static string LocalPath(string fileUri) {
        if(string.IsNullOrEmpty(fileUri) || !fileUri.StartsWith("file://",StringComparison.OrdinalIgnoreCase)) return null;
        if(Uri.TryCreate(fileUri,UriKind.Absolute,out var u) && u.IsFile) return u.LocalPath;
        return null;
    }
    public static bool IsBrowserFile(string path) {
        try { return BrowserExtensions.Contains(Path.GetExtension(path??"")); } catch { return false; }
    }
    public static string FormatSize(long bytes) {
        if(bytes<1024) return bytes+" Б";
        double kb=bytes/1024.0;
        if(kb<1024) return kb.ToString("0.#",CultureInfo.GetCultureInfo("ru-RU"))+" КБ";
        double mb=kb/1024.0;
        if(mb<1024) return mb.ToString("0.#",CultureInfo.GetCultureInfo("ru-RU"))+" МБ";
        return (mb/1024.0).ToString("0.##",CultureInfo.GetCultureInfo("ru-RU"))+" ГБ";
    }
    public static string SuggestUrl(int engine,string query) {
        if(engine<0 || engine>=SuggestEndpoints.Length) engine=0;
        return SuggestEndpoints[engine]+Uri.EscapeDataString(query);
    }
    public static string TranslateUrl(string text,string targetLang) {
        return "https://translate.googleapis.com/translate_a/single?client=gtx&sl=auto&tl="+Uri.EscapeDataString(targetLang)+"&dt=t&q="+Uri.EscapeDataString(text);
    }
    public static string TranslateUrlClients5(string text,string targetLang) {
        return "https://clients5.google.com/translate_a/t?client=dict-chrome-ex&sl=auto&tl="+Uri.EscapeDataString(targetLang)+"&q="+Uri.EscapeDataString(text);
    }
    public static string TranslateUrlMyMemory(string text,string targetLang) {
        return "https://api.mymemory.translated.net/get?q="+Uri.EscapeDataString(text)+"&langpair=autodetect|"+Uri.EscapeDataString(targetLang);
    }
    public static string EngineName(int engine) => engine<0?"DuckDuckGo .onion":Engines[engine];
    public static string ResolveTor(string input,int engine) {
        var value=(input??"").Trim();
        if(value.Length==0 || value.Length>16000 || value.Any(Char.IsControl)) return null;
        // Many onion services offer HTTP only. Respect an explicit scheme.
        if(Regex.IsMatch(value,@"^[a-z2-7]{56}\.onion(?=[:/?#]|$)",RegexOptions.IgnoreCase))
            return Web("http://"+value);
        var web=Web(value);
        if(web!=null) return web;
        if(value.Contains("://") || value.Contains("\\") || Regex.IsMatch(value,@"^(?:javascript|data|file|mailto|about|vbscript):",RegexOptions.IgnoreCase))return null;
        const string onion="https://duckduckgogg42xjoc72x3sjasowoarfbgcmvfimaftt6twagswzczad.onion/?q={q}";
        return Resolve(value,engine,engine<0?onion:null);
    }
    public static string Resolve(string input,int engine,string customSearch=null) {
        string value=(input??"").Trim();
        if(value.Length==0) return null;
        var web=Web(value);
        if(web!=null) return web;
        string encoded=Uri.EscapeDataString(value.Substring(0,Math.Min(8000,value.Length)));
        if(!string.IsNullOrWhiteSpace(customSearch) && customSearch.Contains("{q}") && Web(customSearch.Replace("{q}","test"))!=null)
            return customSearch.Replace("{q}",encoded);
        if(engine<0 || engine>=Searches.Length) engine=0;
        return Searches[engine]+encoded;
    }
 }

 static class FaviconCache {
    static readonly HttpClient Client = CreateClient();
    static readonly object Sync = new object();
    static readonly Dictionary<string, BitmapImage> Mem = new Dictionary<string, BitmapImage>(StringComparer.OrdinalIgnoreCase);
    static readonly HashSet<string> Failed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    static readonly HashSet<string> InFlight = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    static HttpClient CreateClient() {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
        c.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 StenBrowser/" + Boot.CurrentVersion);
        return c;
    }

    static string CacheDir => Path.Combine(Boot.Root, "Favicons");

    public static string HostOf(string url) {
        string web = Addresses.Web(url);
        if (web == null) return null;
        if (!Uri.TryCreate(web, UriKind.Absolute, out var u)) return null;
        if (u.IsLoopback) return null;
        return u.Host.ToLowerInvariant();
    }

    static string CacheFile(string host) {
        using (var sha = SHA256.Create()) {
            var h = sha.ComputeHash(Encoding.UTF8.GetBytes(host));
            var sb = new StringBuilder(32);
            for (int i = 0; i < 16; i++) sb.Append(h[i].ToString("x2"));
            return Path.Combine(CacheDir, sb.ToString() + ".png");
        }
    }

    public static BitmapImage TryGet(string url) {
        string host = HostOf(url);
        if (host == null) return null;
        lock (Sync) {
            if (Mem.TryGetValue(host, out var cached)) return cached;
        }
        try {
            string path = CacheFile(host);
            if (File.Exists(path)) {
                var img = UI.BitmapBytes(File.ReadAllBytes(path), 64);
                if (img != null) {
                    lock (Sync) { Mem[host] = img; }
                    return img;
                }
            }
        } catch {}
        return null;
    }

    public static void SaveBytes(string url, byte[] data) {
        string host = HostOf(url);
        if (host == null || data == null || data.Length < 40 || data.Length > 262144) return;
        var img = UI.BitmapBytes(data, 64);
        if (img == null) return;
        lock (Sync) {
            Mem[host] = img;
            Failed.Remove(host);
        }
        Task.Run(() => {
            try {
                Directory.CreateDirectory(CacheDir);
                string path = CacheFile(host);
                string tmp = path + "." + Guid.NewGuid().ToString("N");
                File.WriteAllBytes(tmp, data);
                if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
            } catch {}
        });
    }

    public static async Task<BitmapImage> GetOrFetchAsync(string url, string directIconUrl = null) {
        var local = TryGet(url);
        if (local != null) return local;
        string host = HostOf(url);
        if (host == null) return null;
        lock (Sync) {
            if (directIconUrl == null && (Failed.Contains(host) || InFlight.Contains(host))) return null;
            InFlight.Add(host);
        }
        try {
            var candidates = new List<string>();
            if (!string.IsNullOrWhiteSpace(directIconUrl) && Addresses.Web(directIconUrl) != null)
                candidates.Add(directIconUrl);
            candidates.Add("https://www.google.com/s2/favicons?domain=" + Uri.EscapeDataString(host) + "&sz=64");
            candidates.Add("https://" + host + "/favicon.ico");
            foreach (var src in candidates) {
                try {
                    using (var resp = await Client.GetAsync(src).ConfigureAwait(false)) {
                        if (!resp.IsSuccessStatusCode) continue;
                        var bytes = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                        if (bytes == null || bytes.Length < 40 || bytes.Length > 262144) continue;
                        var img = UI.BitmapBytes(bytes, 64);
                        if (img == null || img.PixelWidth < 8 || img.PixelHeight < 8) continue;
                        SaveBytes(url, bytes);
                        return img;
                    }
                } catch {}
            }
            lock (Sync) { Failed.Add(host); }
            return null;
        } finally {
            lock (Sync) { InFlight.Remove(host); }
        }
    }

    public static async Task<BitmapImage> FetchDirectAsync(string iconUrl) {
        if (string.IsNullOrWhiteSpace(iconUrl) || Addresses.Web(iconUrl) == null) return null;
        try {
            using (var resp = await Client.GetAsync(iconUrl).ConfigureAwait(false)) {
                if (!resp.IsSuccessStatusCode) return null;
                var bytes = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                if (bytes == null || bytes.Length < 40 || bytes.Length > 262144) return null;
                return UI.BitmapBytes(bytes, 64);
            }
        } catch { return null; }
    }
 }
}
