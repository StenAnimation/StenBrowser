package ru.stenanimation.stenbrowser;

import android.content.Context;
import android.content.SharedPreferences;
import android.content.res.Configuration;
import android.graphics.Color;
import android.net.Uri;

import org.json.JSONArray;
import org.json.JSONObject;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Set;
import java.util.regex.Pattern;

public final class AppData {
    public static final String APP_VERSION = "2.0.3";
    public static final String UPDATE_VERSION_URL = "https://stenanimation.ru/stenbrowser/version.txt";
    public static final String SITE_URL = "https://stenanimation.ru/stenbrowser/";
    public static final String GITHUB_URL = "https://github.com/StenAnimation/StenBrowser";
    public static final String SUPPORT_EMAIL = "stenbrowser@stenanimation.ru";
    public static final String HOME_URL = "stenbrowser://start";

    private static final String PREF_NAME = "stenbrowser_prefs";

    public static final int[] ACCENT_COLORS = {
            0xFFFFCF36, // Gold
            0xFF5BA8FF, // Blue
            0xFF5BD98A, // Green
            0xFFC69BFF, // Purple
            0xFFFF7A59, // Coral
            0xFF42D6C8, // Teal
            0xFFCBC8BC, // Graphite/Silver
    };
    public static final String[] ACCENT_NAMES = { "Gold", "Blue", "Green", "Purple", "Coral", "Teal", "Silver" };

    public static final String[] ENGINE_NAMES = { "Google", "Яндекс", "DuckDuckGo", "Bing", "Brave" };
    public static final String[] ENGINE_URLS = {
            "https://www.google.com/search?q=%s",
            "https://yandex.ru/search/?text=%s",
            "https://duckduckgo.com/?q=%s",
            "https://www.bing.com/search?q=%s",
            "https://search.brave.com/search?q=%s",
    };

    public static final String[] LANG_CODES = { "ru", "en", "uk", "kk", "de" };
    public static final String[] LANG_NAMES = { "Русский", "English", "Українська", "Қазақша", "Deutsch" };

    public static final String[][] TRANSLATE_LANGS = {
            { "ru", "Русский" }, { "en", "English" }, { "uk", "Українська" },
            { "kk", "Қазақша" }, { "de", "Deutsch" }, { "fr", "Français" },
            { "es", "Español" }, { "it", "Italiano" }, { "pt", "Português" },
            { "pl", "Polski" }, { "tr", "Türkçe" }, { "ja", "日本語" }, { "zh-CN", "中文" },
    };

    private static final Pattern SCHEME_PATTERN = Pattern.compile("^[a-zA-Z][a-zA-Z0-9+.-]*:");
    private static final Pattern DOMAIN_PATTERN = Pattern.compile("^[a-zA-Z0-9.-]+\\.[a-zA-Z]{2,}(/.*)?$");

    public static final Set<String> AD_HOSTS = new HashSet<>(Arrays.asList(
            "doubleclick.net", "googlesyndication.com", "googleadservices.com", "googletagmanager.com",
            "google-analytics.com", "adservice.google.com", "pagead2.googlesyndication.com",
            "an.yandex.ru", "mc.yandex.ru", "adfox.ru", "ads.youtube.com", "ads.twitter.com",
            "connect.facebook.net", "pixel.facebook.com", "taboola.com", "outbrain.com",
            "criteo.com", "adnxs.com", "rubiconproject.com", "pubmatic.com", "openx.net",
            "popads.net", "propellerads.com", "mgid.com", "directadvert.ru", "trafmag.com",
            "adroll.com", "scorecardresearch.com", "quantserve.com", "hotjar.com", "clarity.ms"
    ));

    public static final String COOKIE_HIDER_JS =
            "(function(){try{var s=document.getElementById('sb-ch');if(s)return;s=document.createElement('style');s.id='sb-ch';" +
            "s.textContent='[id*=\"cookie\" i]:not(body):not(html),[class*=\"cookie\" i]:not(body):not(html)," +
            "[id*=\"gdpr\" i],[class*=\"gdpr\" i],[id*=\"consent\" i],[class*=\"consent-banner\" i]," +
            ".cc-window,.qc-cmp2-container,#onetrust-consent-sdk,#CybotCookiebotDialog{display:none!important;visibility:hidden!important;}';" +
            "(document.head||document.documentElement).appendChild(s);}catch(e){}})();";

    public static final String DARK_READER_JS =
            "(function(){try{var s=document.getElementById('sb-dr');if(s)return;s=document.createElement('style');s.id='sb-dr';" +
            "s.textContent='html{filter:invert(0.92) hue-rotate(180deg)!important;background:#111!important;}" +
            "img,video,picture,canvas,svg,iframe,[style*=\"background-image\"]{filter:invert(1) hue-rotate(180deg)!important;}';" +
            "(document.head||document.documentElement).appendChild(s);}catch(e){}})();";

    public static final String DARK_READER_OFF_JS =
            "(function(){var s=document.getElementById('sb-dr');if(s)s.remove();})();";

    public static final String COOKIE_HIDER_OFF_JS =
            "(function(){var s=document.getElementById('sb-ch');if(s)s.remove();})();";

    public static class LinkItem {
        public String title;
        public String url;
        public long time;

        public LinkItem(String title, String url, long time) {
            this.title = title == null ? "" : title;
            this.url = url == null ? "" : url;
            this.time = time;
        }
    }

    public static class Prefs {
        private final SharedPreferences sp;
        public int themeMode;     // 0=system, 1=light, 2=dark
        public int accentIndex;   // 0..6
        public int engineIndex;   // 0..4
        public int wallpaperMode; // 0=valley, 1=yellow, 2=dark, 3=custom, 4=dusk, 5=north
        public int wallpaperDim;  // 0..80
        public boolean barBottom; // true=bottom, false=top
        public boolean adBlock;
        public boolean cookieHider;
        public boolean darkReader;
        public boolean restoreTabs;
        public boolean liveSuggestions;
        public String lang;

        public final List<LinkItem> pins = new ArrayList<>();
        public final List<LinkItem> bookmarks = new ArrayList<>();
        public final List<LinkItem> history = new ArrayList<>();
        public final List<LinkItem> downloads = new ArrayList<>();
        public final List<String> savedTabs = new ArrayList<>();

        public final List<String> spaces = new ArrayList<>();
        public String space;
        private String key(String name) { return "space." + Uri.encode(space) + "." + name; }
        public void activate(String name) {
            space = name;
            if (!spaces.contains(name)) spaces.add(name);
            pins.clear();
            if (sp.contains(key("pins"))) loadList(sp.getString(key("pins"), "[]"), pins);
            else seedDefaultPins();
            savedTabs.clear();
            loadStrings(sp.getString(key("tabs"), "[]"), savedTabs);
            engineIndex = sp.getInt(key("engine"), 0);
            wallpaperMode = sp.getInt(key("wallpaper"), 0);
            themeMode = sp.getInt(key("theme"), 2);
            accentIndex = sp.getInt(key("accent"), 0);
            save();
        }
        public List<String> folders() {
            List<String> names = new ArrayList<>();
            loadStrings(sp.getString(key("folders"), "[]"), names);
            return names;
        }
        public List<String> folder(String name) {
            List<String> urls = new ArrayList<>();
            loadStrings(sp.getString(key("folder." + name), "[]"), urls);
            return urls;
        }
        public void putFolder(String name, List<String> urls) {
            List<String> names = folders();
            SharedPreferences.Editor ed = sp.edit();
            if (urls.isEmpty()) {
                names.remove(name);
                ed.remove(key("folder." + name));
            } else {
                if (!names.contains(name)) names.add(name);
                ed.putString(key("folder." + name), stringsToJson(urls));
            }
            ed.putString(key("folders"), stringsToJson(names)).apply();
        }

        public Prefs(Context ctx) {
            sp = ctx.getSharedPreferences(PREF_NAME, Context.MODE_PRIVATE);
            int uiVersion = sp.getInt("uiVersion", 0);
            themeMode = sp.getInt("themeMode", 2);
            accentIndex = clamp(sp.getInt("accentIndex", 0), 0, ACCENT_COLORS.length - 1);
            engineIndex = clamp(sp.getInt("engineIndex", 0), 0, ENGINE_NAMES.length - 1);
            wallpaperMode = clamp(sp.getInt("wallpaperMode", 0), 0, 5);
            wallpaperDim = clamp(sp.getInt("wallpaperDim", 34), 0, 80);
            barBottom = uiVersion < 2 ? false : sp.getBoolean("barBottom", false);
            adBlock = sp.getBoolean("adBlock", true);
            cookieHider = sp.getBoolean("cookieHider", true);
            darkReader = sp.getBoolean("darkReader", false);
            restoreTabs = sp.getBoolean("restoreTabs", true);
            liveSuggestions = sp.getBoolean("liveSuggestions", true);
            String sys = Locale.getDefault().getLanguage();
            String defLang = Arrays.asList(LANG_CODES).contains(sys) ? sys : "ru";
            lang = sp.getString("lang", defLang);

            space = sp.getString("activeSpace", "Основное");
            loadStrings(sp.getString("spaces", "[]"), spaces);
            if (!spaces.contains(space)) spaces.add(space);
            loadList(sp.getString("pins", null), pins);
            if (!sp.contains("pins") || uiVersion < 2) {
                if (looksLikeOldDefaultPins(pins) || pins.isEmpty()) {
                    pins.clear();
                    seedDefaultPins();
                }
            }
            loadList(sp.getString("bookmarks", "[]"), bookmarks);
            loadList(sp.getString("history", "[]"), history);
            loadList(sp.getString("downloads", "[]"), downloads);
            loadStrings(sp.getString("savedTabs", "[]"), savedTabs);

            if (uiVersion < 2) {
                sp.edit().putInt("uiVersion", 2).putBoolean("barBottom", barBottom).putString("pins", toJson(pins)).apply();
            }
        }

        private boolean looksLikeOldDefaultPins(List<LinkItem> list) {
            if (list.size() != 6) return false;
            return "https://www.google.com/".equals(list.get(0).url)
                    && "https://m.youtube.com/".equals(list.get(1).url);
        }

        private void seedDefaultPins() {
            pins.add(new LinkItem("YouTube", "https://www.youtube.com/", 0));
            pins.add(new LinkItem("Яндекс", "https://ya.ru/", 0));
            pins.add(new LinkItem("VK", "https://vk.com/", 0));
            pins.add(new LinkItem("Telegram", "https://web.telegram.org/", 0));
            pins.add(new LinkItem("GitHub", "https://github.com/", 0));
        }

        public void save() {
            sp.edit()
                    .putInt("uiVersion", 2)
                    .putString("activeSpace", space)
                    .putString("spaces", stringsToJson(spaces))
                    .putString(key("pins"), toJson(pins))
                    .putString(key("tabs"), stringsToJson(savedTabs))
                    .putInt(key("engine"), engineIndex)
                    .putInt(key("wallpaper"), wallpaperMode)
                    .putInt(key("theme"), themeMode)
                    .putInt(key("accent"), accentIndex)
                    .putInt("themeMode", themeMode)
                    .putInt("accentIndex", accentIndex)
                    .putInt("engineIndex", engineIndex)
                    .putInt("wallpaperMode", wallpaperMode)
                    .putInt("wallpaperDim", wallpaperDim)
                    .putBoolean("barBottom", barBottom)
                    .putBoolean("adBlock", adBlock)
                    .putBoolean("cookieHider", cookieHider)
                    .putBoolean("darkReader", darkReader)
                    .putBoolean("restoreTabs", restoreTabs)
                    .putBoolean("liveSuggestions", liveSuggestions)
                    .putString("lang", lang)
                    .putString("pins", toJson(pins))
                    .putString("bookmarks", toJson(bookmarks))
                    .putString("history", toJson(history))
                    .putString("downloads", toJson(downloads))
                    .putString("savedTabs", stringsToJson(savedTabs))
                    .apply();
        }

        public int accent() {
            return ACCENT_COLORS[clamp(accentIndex, 0, ACCENT_COLORS.length - 1)];
        }

        public boolean isDark(Context ctx) {
            if (themeMode == 2) return true;
            if (themeMode == 1) return false;
            int ui = ctx.getResources().getConfiguration().uiMode & Configuration.UI_MODE_NIGHT_MASK;
            return ui == Configuration.UI_MODE_NIGHT_YES;
        }

        public void addHistory(String title, String url) {
            if (url == null || url.isEmpty() || url.startsWith("stenbrowser://") || url.startsWith("about:") || url.startsWith("data:")) return;
            history.removeIf(h -> url.equals(h.url));
            history.add(0, new LinkItem(title == null || title.isEmpty() ? hostOf(url) : title, url, System.currentTimeMillis()));
            while (history.size() > 500) history.remove(history.size() - 1);
            save();
        }

        public boolean isBookmarked(String url) {
            for (LinkItem b : bookmarks) if (b.url.equals(url)) return true;
            return false;
        }

        public boolean toggleBookmark(String title, String url) {
            if (url == null || url.isEmpty() || url.startsWith("stenbrowser://")) return false;
            for (int i = 0; i < bookmarks.size(); i++) {
                if (bookmarks.get(i).url.equals(url)) {
                    bookmarks.remove(i);
                    save();
                    return false;
                }
            }
            bookmarks.add(0, new LinkItem(title == null || title.isEmpty() ? hostOf(url) : title, url, System.currentTimeMillis()));
            save();
            return true;
        }

        public void addDownload(String name, String url) {
            downloads.add(0, new LinkItem(name, url, System.currentTimeMillis()));
            while (downloads.size() > 100) downloads.remove(downloads.size() - 1);
            save();
        }

        private static void loadList(String json, List<LinkItem> target) {
            if (json == null || json.isEmpty()) return;
            try {
                JSONArray arr = new JSONArray(json);
                for (int i = 0; i < arr.length(); i++) {
                    JSONObject o = arr.getJSONObject(i);
                    target.add(new LinkItem(o.optString("t"), o.optString("u"), o.optLong("d", 0)));
                }
            } catch (Exception ignored) {}
        }

        private static String toJson(List<LinkItem> list) {
            JSONArray arr = new JSONArray();
            try {
                for (LinkItem i : list) {
                    JSONObject o = new JSONObject();
                    o.put("t", i.title);
                    o.put("u", i.url);
                    o.put("d", i.time);
                    arr.put(o);
                }
            } catch (Exception ignored) {}
            return arr.toString();
        }

        private static void loadStrings(String json, List<String> target) {
            if (json == null || json.isEmpty()) return;
            try {
                JSONArray arr = new JSONArray(json);
                for (int i = 0; i < arr.length(); i++) target.add(arr.getString(i));
            } catch (Exception ignored) {}
        }

        private static String stringsToJson(List<String> list) {
            JSONArray arr = new JSONArray();
            for (String s : list) arr.put(s);
            return arr.toString();
        }
    }

    public static int clamp(int v, int min, int max) {
        return Math.max(min, Math.min(max, v));
    }

    public static boolean isAdUrl(String url) {
        if (url == null || url.isEmpty()) return false;
        try {
            String host = Uri.parse(url).getHost();
            if (host == null) return false;
            host = host.toLowerCase(Locale.ROOT);
            if (AD_HOSTS.contains(host)) return true;
            int dot = host.indexOf('.');
            while (dot != -1) {
                String parent = host.substring(dot + 1);
                if (AD_HOSTS.contains(parent)) return true;
                dot = host.indexOf('.', dot + 1);
            }
        } catch (Exception ignored) {}
        return false;
    }

    public static String hostOf(String url) {
        if (url == null || url.isEmpty() || HOME_URL.equals(url)) return "StenBrowser";
        try {
            String h = Uri.parse(url).getHost();
            if (h != null && !h.isEmpty()) {
                h = h.toLowerCase(Locale.ROOT);
                for (String pfx : new String[]{"www.", "m.", "web.", "ru.", "en."}) {
                    if (h.startsWith(pfx) && h.length() > pfx.length() + 3) {
                        h = h.substring(pfx.length());
                        break;
                    }
                }
                return h;
            }
        } catch (Exception ignored) {}
        return url;
    }

    public static String siteKindFor(String url) {
        if (url == null) return "custom";
        String h = hostOf(url).toLowerCase(Locale.ROOT);
        if (h.contains("youtube.") || h.equals("youtu.be")) return "youtube";
        if (h.equals("ya.ru") || h.contains("yandex.")) return "ya";
        if (h.equals("vk.com") || h.equals("vk.ru") || h.contains(".vk.")) return "vk";
        if (h.contains("telegram.org") || h.equals("t.me")) return "tg";
        if (h.contains("github.com")) return "github";
        if (h.contains("google.")) return "google";
        if (h.contains("duckduckgo.")) return "duck";
        if (h.contains("bing.com")) return "bing";
        if (h.contains("brave.com")) return "brave";
        return "custom";
    }

    public static String resolveInput(String raw, int engineIndex) {
        if (raw == null) return HOME_URL;
        String s = raw.trim();
        if (s.isEmpty() || HOME_URL.equals(s)) return HOME_URL;
        if (SCHEME_PATTERN.matcher(s).find()) {
            String low = s.toLowerCase(Locale.ROOT);
            if (low.startsWith("javascript:") || low.startsWith("file:")) return null;
            return s;
        }
        if (!s.contains(" ") && (DOMAIN_PATTERN.matcher(s).matches() || s.startsWith("localhost"))) {
            return "https://" + s;
        }
        String tpl = ENGINE_URLS[clamp(engineIndex, 0, ENGINE_URLS.length - 1)];
        return tpl.replace("%s", Uri.encode(s));
    }

    public static String suggestUrl(int engineIndex, String query) {
        String q = Uri.encode(query == null ? "" : query);
        switch (clamp(engineIndex, 0, ENGINE_NAMES.length - 1)) {
            case 1: return "https://suggest.yandex.ru/suggest-ff.cgi?part=" + q;
            case 2: return "https://ac.duckduckgo.com/ac/?q=" + q + "&type=list";
            case 3: return "https://api.bing.com/osjson.aspx?query=" + q;
            case 4: return "https://search.brave.com/api/suggest?q=" + q;
            default: return "https://suggestqueries.google.com/complete/search?client=firefox&q=" + q;
        }
    }

    public static int contrastOn(int bg) {
        double lum = (0.299 * Color.red(bg) + 0.587 * Color.green(bg) + 0.114 * Color.blue(bg)) / 255.0;
        return lum > 0.6 ? 0xFF1A1B17 : 0xFFF4F2E8;
    }

    /* ================= 5-LANGUAGE LOCALIZATION ================= */
    public static final class Loc {
        private static final Map<String, String[]> T = new HashMap<>();
        static {
            // key -> [ru, en, uk, kk, de]
            p("search_hint", "Поиск или адрес сайта", "Search or enter address", "Пошук або адреса сайту", "Іздеу немесе сайт мекенжайы", "Suchen oder Adresse eingeben");
            p("new_tab", "Новая вкладка", "New tab", "Нова вкладка", "Жаңа қойынды", "Neuer Tab");
            p("private_tab", "Приватная вкладка", "Private tab", "Приватна вкладка", "Жеке қойынды", "Privater Tab");
            p("tabs", "Вкладки", "Tabs", "Вкладки", "Қойындылар", "Tabs");
            p("close_all", "Закрыть все", "Close all", "Закрити всі", "Барлығын жабу", "Alle schließen");
            p("bookmarks", "Закладки", "Bookmarks", "Закладки", "Бетбелгілер", "Lesezeichen");
            p("bookmark_add", "В закладки", "Add bookmark", "У закладки", "Бетбелгіге қосу", "Lesezeichen");
            p("bookmark_saved", "Добавлено в закладки", "Saved to bookmarks", "Додано в закладки", "Бетбелгіге қосылды", "Gespeichert");
            p("bookmark_removed", "Удалено из закладок", "Removed from bookmarks", "Видалено із закладок", "Бетбелгіден жойылды", "Entfernt");
            p("history", "История", "History", "Історія", "Тарих", "Verlauf");
            p("downloads", "Загрузки", "Downloads", "Завантаження", "Жүктеулер", "Downloads");
            p("find", "Поиск на странице", "Find in page", "Пошук на сторінці", "Беттен іздеу", "Auf Seite suchen");
            p("translate", "Перевести страницу", "Translate page", "Перекласти сторінку", "Бетті аудару", "Seite übersetzen");
            p("desktop_site", "Версия для ПК", "Desktop site", "Версія для ПК", "Компьютерлік нұсқа", "Desktop-Website");
            p("share", "Поделиться", "Share", "Поділитися", "Бөлісу", "Teilen");
            p("console", "DevTools Консоль", "DevTools Console", "DevTools Консоль", "DevTools Консолі", "DevTools Konsole");
            p("settings", "Настройки", "Settings", "Налаштування", "Баптаулар", "Einstellungen");
            p("theme", "Тема", "Theme", "Тема", "Тақырып", "Design");
            p("theme_sys", "Системная", "System", "Системна", "Жүйелік", "System");
            p("theme_light", "Светлая", "Light", "Світла", "Ашық", "Hell");
            p("theme_dark", "Тёмная", "Dark", "Темна", "Қараңғы", "Dunkel");
            p("accent", "Акцент", "Accent", "Акцент", "Акцент", "Akzent");
            p("bar_pos", "Адресная строка", "Address bar", "Адресний рядок", "Мекенжай жолағы", "Adressleiste");
            p("bar_bottom", "Снизу", "Bottom", "Знизу", "Төменде", "Unten");
            p("bar_top", "Сверху", "Top", "Зверху", "Жоғарыда", "Oben");
            p("engine", "Поисковая система", "Search engine", "Пошукова система", "Іздеу жүйесі", "Suchmaschine");
            p("language", "Язык интерфейса", "Language", "Мова інтерфейсу", "Интерфейс тілі", "Sprache");
            p("adblock", "AdBlock Lite", "AdBlock Lite", "AdBlock Lite", "AdBlock Lite", "AdBlock Lite");
            p("cookie_hider", "Скрывать cookie-баннеры", "Hide cookie banners", "Ховати cookie-банери", "Cookie-баннерлерді жасыру", "Cookie-Banner ausblenden");
            p("dark_reader", "Dark Reader (тёмные сайты)", "Dark Reader (dark sites)", "Dark Reader (темні сайти)", "Dark Reader (қараңғы сайттар)", "Dark Reader (dunkle Seiten)");
            p("restore_tabs", "Восстанавливать вкладки", "Restore tabs on start", "Відновлювати вкладки", "Қойындыларды қалпына келтіру", "Tabs wiederherstellen");
            p("clear_data", "Очистить cookie и кеш", "Clear cookies & cache", "Очистити cookie і кеш", "Cookie мен кэшті тазалау", "Cookies & Cache löschen");
            p("cleared", "Данные очищены", "Data cleared", "Дані очищено", "Деректер тазаланды", "Daten gelöscht");
            p("empty", "Пока пусто", "Nothing here yet", "Поки порожньо", "Әзірше бос", "Noch leer");
            p("clear_hist", "Очистить историю", "Clear history", "Очистити історію", "Тарихты тазалау", "Verlauf löschen");
            p("add_pin", "Добавить ярлык", "Add shortcut", "Додати ярлик", "Таңбаша қосу", "Verknüpfung hinzufügen");
            p("add_short", "Добавить", "Add", "Додати", "Қосу", "Hinzufügen");
            p("customize", "Настроить", "Customize", "Налаштувати", "Баптау", "Anpassen");
            p("open_file", "Открыть файл", "Open file", "Відкрити файл", "Файлды ашу", "Datei öffnen");
            p("home_search_hint", "Введите запрос, адрес сайта или путь к файлу", "Enter search, website address or file", "Введіть запит або адресу сайту", "Іздеу немесе сайт мекенжайы", "Suche oder Adresse eingeben");
            p("private_hint", "История, cookie и временные файлы не сохраняются", "History, cookies and cache are not saved", "Історія та cookie не зберігаються", "Тарих пен cookie сақталмайды", "Verlauf und Cookies werden nicht gespeichert");
            p("wallpaper", "Фон стартовой страницы", "Start page wallpaper", "Фон стартової сторінки", "Бастапқы бет фоны", "Startseiten-Hintergrund");
            p("wall_valley", "Долина (как на ПК)", "Valley (PC default)", "Долина (як на ПК)", "Аңғар (ДК сияқты)", "Tal (PC-Standard)");
            p("wall_yellow", "Жёлтый градиент", "Yellow gradient", "Жовтий градієнт", "Сары градиент", "Gelber Verlauf");
            p("wall_dark", "Тёмный градиент", "Dark gradient", "Темний градієнт", "Қараңғы градиент", "Dunkler Verlauf");
            p("wall_custom", "Своё фото из галереи", "Custom image", "Своє фото", "Өз суретіңіз", "Eigenes Bild");
            p("wall_dim", "Затемнение фона", "Wallpaper dim", "Затемнення фону", "Фонды қараңғылау", "Abdunklung");
            p("suggestions_live", "Живые подсказки", "Live suggestions", "Живі підказки", "Тікелей ұсыныстар", "Live-Vorschläge");
            p("to_tab", "Вкладка", "Tab", "Вкладка", "Қойынды", "Tab");
            p("bookmark_item", "Закладка", "Bookmark", "Закладка", "Бетбелгі", "Lesezeichen");
            p("shortcut_item", "Ярлык", "Shortcut", "Ярлик", "Таңбаша", "Verknüpfung");
            p("history_item", "История", "History", "Історія", "Тарих", "Verlauf");
            p("update_avail", "Доступна новая версия", "Update available", "Доступна нова версія", "Жаңа нұсқа қолжетімді", "Update verfügbar");
            p("open", "Открыть", "Open", "Відкрити", "Ашу", "Öffnen");
            p("download_started", "Загрузка начата", "Download started", "Завантаження почато", "Жүктеу басталды", "Download gestartet");
            p("about", "О браузере", "About", "Про браузер", "Браузер туралы", "Über");
            p("check_update", "Проверить обновления", "Check for updates", "Перевірити оновлення", "Жаңартуларды тексеру", "Nach Updates suchen");
            p("up_to_date", "У вас актуальная версия", "You're up to date", "У вас актуальна версія", "Сізде соңғы нұсқа", "Aktuelle Version");
            p("private_badge", "Приватно", "Private", "Приватно", "Жеке", "Privat");
            p("cancel", "Отмена", "Cancel", "Скасувати", "Бас тарту", "Abbrechen");
            p("ok", "ОК", "OK", "ОК", "ОК", "OK");
            p("save", "Сохранить", "Save", "Зберегти", "Сақтау", "Speichern");
            p("run_js", "Выполнить JS", "Run JS", "Виконати JS", "JS орындау", "JS ausführen");
            p("on", "Вкл", "On", "Увімк", "Қос", "An");
            p("off", "Выкл", "Off", "Вимк", "Өшір", "Aus");
        }
        private static void p(String k, String ru, String en, String uk, String kk, String de) {
            T.put(k, new String[]{ ru, en, uk, kk, de });
        }
        public static String t(String lang, String key) {
            String[] a = T.get(key);
            if (a == null) return key;
            int idx = 0;
            for (int i = 0; i < LANG_CODES.length; i++) if (LANG_CODES[i].equals(lang)) idx = i;
            return a[idx];
        }
    }
}
