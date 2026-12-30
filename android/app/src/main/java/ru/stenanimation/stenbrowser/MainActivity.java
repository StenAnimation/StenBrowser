package ru.stenanimation.stenbrowser;

import android.annotation.SuppressLint;
import android.app.Activity;
import android.app.AlertDialog;
import android.app.DownloadManager;
import android.content.ClipData;
import android.content.ClipboardManager;
import android.content.Context;
import android.content.Intent;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Environment;
import android.os.Handler;
import android.os.Looper;
import android.text.Editable;
import android.text.InputType;
import android.text.TextUtils;
import android.text.TextWatcher;
import android.util.Base64;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.KeyEvent;
import android.view.View;
import android.view.ViewGroup;
import android.view.Window;
import android.view.animation.DecelerateInterpolator;
import android.view.inputmethod.EditorInfo;
import android.view.inputmethod.InputMethodManager;
import android.webkit.ConsoleMessage;
import android.webkit.CookieManager;
import android.webkit.JavascriptInterface;
import android.webkit.URLUtil;
import android.webkit.ValueCallback;
import android.webkit.WebChromeClient;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebStorage;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Button;
import android.widget.EditText;
import android.widget.FrameLayout;
import android.widget.HorizontalScrollView;
import android.widget.ImageButton;
import android.widget.LinearLayout;
import android.widget.ProgressBar;
import android.widget.ScrollView;
import android.widget.Switch;
import android.widget.TextView;
import android.widget.Toast;

import org.json.JSONArray;

import java.io.BufferedReader;
import java.io.ByteArrayInputStream;
import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.io.InputStreamReader;
import java.net.HttpURLConnection;
import java.net.URL;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.Set;

public class MainActivity extends Activity {
    private static final int REQ_FILE_CHOOSER = 1001;
    private static final int REQ_PICK_WALLPAPER = 1002;

    private static final class Tab {
        final WebView web;
        final boolean isPrivate;
        boolean desktop;
        String url = AppData.HOME_URL;
        String title = "StenBrowser";
        int progress = 0;
        final List<String> logs = new ArrayList<>();

        Tab(WebView web, boolean isPrivate) {
            this.web = web;
            this.isPrivate = isPrivate;
        }
    }

    private AppData.Prefs prefs;
    private final List<Tab> tabs = new ArrayList<>();
    private int currentIdx = -1;
    private final Handler main = new Handler(Looper.getMainLooper());

    // Views
    private LinearLayout rootLayout;
    private LinearLayout updateBar;
    private TextView updateText;
    private LinearLayout findBar;
    private EditText findInput;
    private TextView findCount;
    private ImageButton btnFindPrev, btnFindNext, btnFindClose;
    private FrameLayout webContainer;
    private ProgressBar progressBar;
    private LinearLayout tabStripBar;
    private HorizontalScrollView tabScroll;
    private LinearLayout tabStrip;
    private View dividerLine;
    private LinearLayout toolbar;
    private ImageButton btnBrand, btnBack, btnFwd, btnHome, btnReload, btnNewTab, btnMenu;
    private ImageButton btnStar, btnTranslate, btnBookmarks, btnHistory, btnDownloads;
    private LinearLayout omnibox;
    private ImageButton btnLock;
    private EditText urlInput;
    private TextView tabCountBtn;
    private LinearLayout suggestPanel;
    private FrameLayout webHostStack;
    private int sugVersion = 0;
    private Runnable sugRunnable;
    private int prevTabIdx = -1;
    private int animateNewTabIdx = -1;
    private String customWallCache = null;
    private boolean customWallLoaded = false;

    // Fullscreen video & file chooser
    private FrameLayout fullscreenContainer;
    private View customView;
    private WebChromeClient.CustomViewCallback customViewCallback;
    private ValueCallback<Uri[]> fileCallback;

    // Palette (matching PC src/Design.cs)
    private int cBg, cStrip, cBar, cBarInk, cPaper, cBox, cInk, cMuted, cBorder, cAccent;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        prefs = new AppData.Prefs(this);
        buildUi();
        applyTheme();

        // Restore session or open intent URL or start page
        Intent intent = getIntent();
        String incoming = (intent != null && Intent.ACTION_VIEW.equals(intent.getAction()) && intent.getData() != null)
                ? intent.getData().toString() : null;

        if (prefs.restoreTabs && !prefs.savedTabs.isEmpty() && incoming == null) {
            for (String u : prefs.savedTabs) {
                createTab(u, false, false);
            }
            if (!tabs.isEmpty()) selectTab(tabs.size() - 1);
        } else {
            createTab(incoming != null ? incoming : AppData.HOME_URL, false, true);
        }

        checkForUpdates(false);
    }

    @Override
    protected void onNewIntent(Intent intent) {
        super.onNewIntent(intent);
        if (intent != null && Intent.ACTION_VIEW.equals(intent.getAction()) && intent.getData() != null) {
            createTab(intent.getData().toString(), false, true);
        }
    }

    @Override
    protected void onPause() {
        super.onPause();
        saveSession();
        Tab t = activeTab();
        if (t != null) t.web.onPause();
    }

    @Override
    protected void onResume() {
        super.onResume();
        Tab t = activeTab();
        if (t != null) t.web.onResume();
    }

    @Override
    protected void onDestroy() {
        saveSession();
        for (Tab t : tabs) {
            try { t.web.destroy(); } catch (Exception ignored) {}
        }
        tabs.clear();
        super.onDestroy();
    }

    private void saveSession() {
        prefs.savedTabs.clear();
        if (prefs.restoreTabs) {
            for (Tab t : tabs) {
                if (!t.isPrivate && t.url != null && !t.url.isEmpty()) {
                    prefs.savedTabs.add(t.url);
                }
            }
        }
        prefs.save();
    }

    private Tab activeTab() {
        if (currentIdx >= 0 && currentIdx < tabs.size()) return tabs.get(currentIdx);
        return null;
    }

    private String tr(String key) {
        return AppData.Loc.t(prefs.lang, key);
    }

    private void toast(String msg) {
        Toast.makeText(this, msg, Toast.LENGTH_SHORT).show();
    }

    /* ================= BUILD UI ================= */
    private void buildUi() {
        FrameLayout outer = new FrameLayout(this);

        rootLayout = new LinearLayout(this);
        rootLayout.setOrientation(LinearLayout.VERTICAL);
        outer.addView(rootLayout, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));

        // Update banner (hidden until newer version detected)
        updateBar = new LinearLayout(this);
        updateBar.setOrientation(LinearLayout.HORIZONTAL);
        updateBar.setGravity(Gravity.CENTER_VERTICAL);
        int up = UiKit.dp(this, 10);
        updateBar.setPadding(up * 2, up, up, up);
        updateBar.setVisibility(View.GONE);
        updateText = new TextView(this);
        updateText.setTextSize(TypedValue.COMPLEX_UNIT_SP, 13);
        updateText.setTypeface(UiKit.fontBold(this));
        updateBar.addView(updateText, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f));
        Button updateOpen = new Button(this);
        updateOpen.setText(tr("open"));
        updateOpen.setAllCaps(false);
        updateOpen.setTextSize(TypedValue.COMPLEX_UNIT_SP, 12);
        updateOpen.setOnClickListener(v -> {
            updateBar.setVisibility(View.GONE);
            createTab(AppData.SITE_URL, false, true);
        });
        updateBar.addView(updateOpen);
        ImageButton updateClose = new ImageButton(this);
        updateClose.setImageDrawable(new UiKit.IconDrawable(UiKit.IconDrawable.CLOSE, 0xFF1A1B17, 2f, this));
        updateClose.setBackgroundColor(Color.TRANSPARENT);
        updateClose.setOnClickListener(v -> updateBar.setVisibility(View.GONE));
        updateBar.addView(updateClose, new LinearLayout.LayoutParams(UiKit.dp(this, 34), UiKit.dp(this, 34)));

        // Find-in-page bar
        findBar = new LinearLayout(this);
        findBar.setOrientation(LinearLayout.HORIZONTAL);
        findBar.setGravity(Gravity.CENTER_VERTICAL);
        findBar.setPadding(UiKit.dp(this, 10), UiKit.dp(this, 6), UiKit.dp(this, 6), UiKit.dp(this, 6));
        findBar.setVisibility(View.GONE);
        findInput = new EditText(this);
        findInput.setHint(tr("find"));
        findInput.setSingleLine(true);
        findInput.setBackgroundColor(Color.TRANSPARENT);
        findInput.setTextSize(TypedValue.COMPLEX_UNIT_SP, 14);
        findInput.setTypeface(UiKit.fontRegular(this));
        findInput.setImeOptions(EditorInfo.IME_ACTION_SEARCH);
        findInput.setOnEditorActionListener((v, act, ev) -> {
            Tab t = activeTab();
            if (t != null) t.web.findAllAsync(findInput.getText().toString());
            return true;
        });
        findBar.addView(findInput, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f));
        findCount = new TextView(this);
        findCount.setTextSize(TypedValue.COMPLEX_UNIT_SP, 12);
        findCount.setTypeface(UiKit.fontMedium(this));
        findCount.setPadding(UiKit.dp(this, 8), 0, UiKit.dp(this, 8), 0);
        findBar.addView(findCount);
        btnFindPrev = iconBtn(UiKit.IconDrawable.BACK, v -> { Tab t = activeTab(); if (t != null) t.web.findNext(false); });
        btnFindNext = iconBtn(UiKit.IconDrawable.FWD, v -> { Tab t = activeTab(); if (t != null) t.web.findNext(true); });
        btnFindClose = iconBtn(UiKit.IconDrawable.CLOSE, v -> closeFind());
        findBar.addView(btnFindPrev, new LinearLayout.LayoutParams(UiKit.dp(this, 36), UiKit.dp(this, 36)));
        findBar.addView(btnFindNext, new LinearLayout.LayoutParams(UiKit.dp(this, 36), UiKit.dp(this, 36)));
        findBar.addView(btnFindClose, new LinearLayout.LayoutParams(UiKit.dp(this, 36), UiKit.dp(this, 36)));

        // Progress bar
        progressBar = new ProgressBar(this, null, android.R.attr.progressBarStyleHorizontal);
        progressBar.setMax(100);
        progressBar.setVisibility(View.INVISIBLE);

        // WebView host + Live suggestions overlay stack
        webContainer = new FrameLayout(this);
        suggestPanel = new LinearLayout(this);
        suggestPanel.setOrientation(LinearLayout.VERTICAL);
        suggestPanel.setVisibility(View.GONE);
        int spPad = UiKit.dp(this, 6);
        suggestPanel.setPadding(spPad, spPad, spPad, spPad);
        webHostStack = new FrameLayout(this);
        webHostStack.addView(webContainer, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));
        FrameLayout.LayoutParams sugLp = new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT, Gravity.TOP);
        int sugM = UiKit.dp(this, 10);
        sugLp.setMargins(sugM, UiKit.dp(this, 6), sugM, UiKit.dp(this, 6));
        webHostStack.addView(suggestPanel, sugLp);

        // PC-style horizontal Tab Strip bar: [S logo] [tab 1] [+] ... [count]
        tabStripBar = new LinearLayout(this);
        tabStripBar.setOrientation(LinearLayout.HORIZONTAL);
        tabStripBar.setGravity(Gravity.CENTER_VERTICAL);
        tabStripBar.setPadding(UiKit.dp(this, 8), UiKit.dp(this, 5), UiKit.dp(this, 8), 0);

        btnBrand = new ImageButton(this);
        btnBrand.setBackgroundColor(Color.TRANSPARENT);
        btnBrand.setScaleType(ImageButton.ScaleType.FIT_CENTER);
        int bp = UiKit.dp(this, 2);
        btnBrand.setPadding(bp, bp, bp, bp);
        btnBrand.setOnClickListener(v -> showMenuDialog());
        LinearLayout.LayoutParams brLp = new LinearLayout.LayoutParams(UiKit.dp(this, 30), UiKit.dp(this, 30));
        brLp.setMargins(0, 0, UiKit.dp(this, 8), UiKit.dp(this, 3));
        tabStripBar.addView(btnBrand, brLp);

        tabScroll = new HorizontalScrollView(this);
        tabScroll.setHorizontalScrollBarEnabled(false);
        tabStrip = new LinearLayout(this);
        tabStrip.setOrientation(LinearLayout.HORIZONTAL);
        tabStrip.setGravity(Gravity.BOTTOM);
        tabScroll.addView(tabStrip, new ViewGroup.LayoutParams(
                ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.MATCH_PARENT));
        tabStripBar.addView(tabScroll, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.MATCH_PARENT, 1f));

        btnNewTab = iconBtn(UiKit.IconDrawable.PLUS, v -> createTab(AppData.HOME_URL, false, true));

        tabCountBtn = new TextView(this);
        tabCountBtn.setGravity(Gravity.CENTER);
        tabCountBtn.setTextSize(TypedValue.COMPLEX_UNIT_SP, 12);
        tabCountBtn.setTypeface(UiKit.fontBold(this));
        tabCountBtn.setText("1");
        tabCountBtn.setOnClickListener(v -> showTabsDialog());
        LinearLayout.LayoutParams tcLp = new LinearLayout.LayoutParams(UiKit.dp(this, 28), UiKit.dp(this, 26));
        tcLp.setMargins(UiKit.dp(this, 6), 0, UiKit.dp(this, 2), UiKit.dp(this, 5));
        tabStripBar.addView(tabCountBtn, tcLp);

        // PC-style Navigation + Address Toolbar (comfortable touch sizes)
        toolbar = new LinearLayout(this);
        toolbar.setOrientation(LinearLayout.HORIZONTAL);
        toolbar.setGravity(Gravity.CENTER_VERTICAL);
        toolbar.setPadding(UiKit.dp(this, 6), UiKit.dp(this, 6), UiKit.dp(this, 6), UiKit.dp(this, 6));

        btnBack = iconBtn(UiKit.IconDrawable.BACK, v -> {
            Tab t = activeTab();
            if (t != null && t.web.canGoBack()) t.web.goBack();
        });
        toolbar.addView(btnBack, new LinearLayout.LayoutParams(UiKit.dp(this, 36), UiKit.dp(this, 36)));

        btnFwd = iconBtn(UiKit.IconDrawable.FWD, v -> {
            Tab t = activeTab();
            if (t != null && t.web.canGoForward()) t.web.goForward();
        });
        toolbar.addView(btnFwd, new LinearLayout.LayoutParams(UiKit.dp(this, 36), UiKit.dp(this, 36)));

        btnReload = iconBtn(UiKit.IconDrawable.RELOAD, v -> {
            Tab t = activeTab();
            if (t == null) return;
            if (AppData.HOME_URL.equals(t.url)) loadStartPage(t);
            else t.web.reload();
        });
        toolbar.addView(btnReload, new LinearLayout.LayoutParams(UiKit.dp(this, 36), UiKit.dp(this, 36)));

        btnHome = iconBtn(UiKit.IconDrawable.HOME, v -> navigateActive(AppData.HOME_URL));
        toolbar.addView(btnHome, new LinearLayout.LayoutParams(UiKit.dp(this, 36), UiKit.dp(this, 36)));

        // Pill omnibox with crisp gold accent border (just like PC StenBrowser!)
        omnibox = new LinearLayout(this);
        omnibox.setOrientation(LinearLayout.HORIZONTAL);
        omnibox.setGravity(Gravity.CENTER_VERTICAL);
        omnibox.setPadding(UiKit.dp(this, 12), 0, UiKit.dp(this, 6), 0);

        btnLock = new ImageButton(this);
        btnLock.setBackgroundColor(Color.TRANSPARENT);
        int lp = UiKit.dp(this, 3);
        btnLock.setPadding(lp, lp, lp, lp);
        btnLock.setOnClickListener(v -> showSiteInfo());
        omnibox.addView(btnLock, new LinearLayout.LayoutParams(UiKit.dp(this, 24), UiKit.dp(this, 24)));

        urlInput = new EditText(this);
        urlInput.setSingleLine(true);
        urlInput.setBackgroundColor(Color.TRANSPARENT);
        urlInput.setTextSize(TypedValue.COMPLEX_UNIT_SP, 15.5f);
        urlInput.setTypeface(UiKit.fontRegular(this));
        urlInput.setImeOptions(EditorInfo.IME_ACTION_GO);
        urlInput.setInputType(InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_VARIATION_URI);
        urlInput.setSelectAllOnFocus(true);
        urlInput.setHint(tr("home_search_hint"));
        urlInput.setPadding(UiKit.dp(this, 8), 0, UiKit.dp(this, 4), 0);
        urlInput.setOnEditorActionListener((v, actionId, event) -> {
            if (actionId == EditorInfo.IME_ACTION_GO || actionId == EditorInfo.IME_ACTION_DONE
                    || (event != null && event.getKeyCode() == KeyEvent.KEYCODE_ENTER)) {
                String raw = urlInput.getText().toString();
                hideSuggestions();
                urlInput.clearFocus();
                hideKeyboard(urlInput);
                navigateActive(raw);
                return true;
            }
            return false;
        });
        urlInput.setOnFocusChangeListener((v, hasFocus) -> {
            if (!hasFocus) hideSuggestions();
            else if (urlInput.getText().length() > 0) updateSuggestions(urlInput.getText().toString());
        });
        urlInput.addTextChangedListener(new TextWatcher() {
            @Override public void beforeTextChanged(CharSequence s, int start, int count, int after) {}
            @Override public void onTextChanged(CharSequence s, int start, int before, int count) {}
            @Override public void afterTextChanged(Editable s) {
                if (urlInput.hasFocus()) updateSuggestions(s == null ? "" : s.toString());
            }
        });
        omnibox.addView(urlInput, new LinearLayout.LayoutParams(0, UiKit.dp(this, 40), 1f));

        btnStar = iconBtn(UiKit.IconDrawable.STAR, v -> {
            Tab t = activeTab();
            if (t == null || AppData.HOME_URL.equals(t.url)) return;
            boolean added = prefs.toggleBookmark(t.title, t.url);
            toast(tr(added ? "bookmark_saved" : "bookmark_removed"));
            updateUrlBar();
        });
        omnibox.addView(btnStar, new LinearLayout.LayoutParams(UiKit.dp(this, 34), UiKit.dp(this, 34)));

        LinearLayout.LayoutParams omniLp = new LinearLayout.LayoutParams(0, UiKit.dp(this, 40), 1f);
        omniLp.setMargins(UiKit.dp(this, 6), 0, UiKit.dp(this, 6), 0);
        toolbar.addView(omnibox, omniLp);

        // PC desktop right toolbar icons (shown only on wide landscape/tablet screens >= 680dp)
        btnTranslate = iconBtn(UiKit.IconDrawable.TRANSLATE, v -> showTranslateDialog());
        btnBookmarks = iconBtn(UiKit.IconDrawable.BOOKMARK, v -> showLinkListDialog(tr("bookmarks"), prefs.bookmarks, true));
        btnHistory = iconBtn(UiKit.IconDrawable.HISTORY, v -> showLinkListDialog(tr("history"), prefs.history, false));
        btnDownloads = iconBtn(UiKit.IconDrawable.DOWNLOAD, v -> showLinkListDialog(tr("downloads"), prefs.downloads, false));
        boolean wide = getResources().getConfiguration().screenWidthDp >= 680;
        int dVis = wide ? View.VISIBLE : View.GONE;
        btnTranslate.setVisibility(dVis);
        btnBookmarks.setVisibility(dVis);
        btnHistory.setVisibility(dVis);
        btnDownloads.setVisibility(dVis);
        toolbar.addView(btnTranslate, new LinearLayout.LayoutParams(UiKit.dp(this, 36), UiKit.dp(this, 36)));
        toolbar.addView(btnBookmarks, new LinearLayout.LayoutParams(UiKit.dp(this, 36), UiKit.dp(this, 36)));
        toolbar.addView(btnHistory, new LinearLayout.LayoutParams(UiKit.dp(this, 36), UiKit.dp(this, 36)));
        toolbar.addView(btnDownloads, new LinearLayout.LayoutParams(UiKit.dp(this, 36), UiKit.dp(this, 36)));

        btnMenu = iconBtn(UiKit.IconDrawable.MENU, v -> showMenuDialog());
        toolbar.addView(btnMenu, new LinearLayout.LayoutParams(UiKit.dp(this, 36), UiKit.dp(this, 36)));

        dividerLine = new View(this);

        // Fullscreen video overlay container
        fullscreenContainer = new FrameLayout(this);
        fullscreenContainer.setBackgroundColor(Color.BLACK);
        fullscreenContainer.setVisibility(View.GONE);
        outer.addView(fullscreenContainer, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));

        layoutChrome();
        setContentView(outer);
    }

    private void layoutChrome() {
        rootLayout.removeAllViews();
        rootLayout.addView(updateBar, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));
        rootLayout.addView(findBar, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));

        FrameLayout.LayoutParams sugLp = (FrameLayout.LayoutParams) suggestPanel.getLayoutParams();
        if (sugLp != null) {
            sugLp.gravity = prefs.barBottom ? Gravity.BOTTOM : Gravity.TOP;
            suggestPanel.setLayoutParams(sugLp);
        }

        if (!prefs.barBottom) {
            rootLayout.addView(tabStripBar, new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT, UiKit.dp(this, 44)));
            rootLayout.addView(toolbar, new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT, UiKit.dp(this, 52)));
            rootLayout.addView(dividerLine, new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT, UiKit.dp(this, 1)));
            rootLayout.addView(progressBar, new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT, UiKit.dp(this, 2)));
            rootLayout.addView(webHostStack, new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT, 0, 1f));
        } else {
            rootLayout.addView(webHostStack, new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT, 0, 1f));
            rootLayout.addView(progressBar, new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT, UiKit.dp(this, 2)));
            rootLayout.addView(dividerLine, new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT, UiKit.dp(this, 1)));
            rootLayout.addView(toolbar, new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT, UiKit.dp(this, 52)));
            rootLayout.addView(tabStripBar, new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT, UiKit.dp(this, 44)));
        }
    }

    private ImageButton iconBtn(int kind, View.OnClickListener listener) {
        ImageButton b = new ImageButton(this);
        b.setImageDrawable(new UiKit.IconDrawable(kind, 0xFFF3F1E8, 1.8f, this));
        b.setBackground(UiKit.ripple(Color.TRANSPARENT, UiKit.dp(this, 4), 0x26FFCF36));
        b.setPadding(UiKit.dp(this, 6), UiKit.dp(this, 6), UiKit.dp(this, 6), UiKit.dp(this, 6));
        b.setScaleType(ImageButton.ScaleType.FIT_CENTER);
        b.setOnClickListener(listener);
        return b;
    }

    /* ================= THEME ================= */
    private void applyTheme() {
        Tab t = activeTab();
        boolean priv = t != null && t.isPrivate;
        boolean dark = prefs.isDark(this);
        cAccent = priv ? 0xFFB89EFF : prefs.accent();
        cBg = priv ? 0xFF171815 : (dark ? 0xFF171815 : 0xFFFCF9EE);
        // Exact PC palette from src/Design.cs
        cStrip = priv ? 0xFF141512 : (dark ? 0xFF141512 : cAccent);
        cBar = priv ? 0xFF141512 : (dark ? 0xFF141512 : cAccent);
        cPaper = priv ? 0xFF232520 : (dark ? 0xFF1D1E1B : 0xFFFFFFFF);
        cBarInk = (priv || dark) ? 0xFFF3F1E8 : AppData.contrastOn(cAccent);
        cBox = priv ? 0xFF282A25 : (dark ? 0xFF282A25 : 0xFFFFFFFF);
        cInk = (priv || dark) ? 0xFFF3F1E8 : 0xFF20201D;
        cMuted = (priv || dark) ? 0xFFA7A69D : 0xFF686862;
        cBorder = priv ? 0x33FFFFFF : (dark ? 0x20FFFFFF : 0x1C554917);

        rootLayout.setBackgroundColor(cBg);
        tabStripBar.setBackgroundColor(cStrip);
        toolbar.setBackgroundColor(cBar);
        dividerLine.setBackgroundColor(cBorder);
        findBar.setBackgroundColor(cBar);
        if (suggestPanel != null) {
            suggestPanel.setBackground(UiKit.roundRect(cBox, UiKit.dp(this, 14), cBorder, UiKit.dp(this, 1)));
            suggestPanel.setElevation(UiKit.dp(this, 8));
        }
        updateBar.setBackgroundColor(cAccent);
        updateText.setTextColor(AppData.contrastOn(cAccent));
        findInput.setTextColor(cBarInk);
        findInput.setHintTextColor(dark || priv ? cMuted : 0x9920201D);
        findCount.setTextColor(cBarInk);
        setBtnColor(btnFindPrev, cBarInk);
        setBtnColor(btnFindNext, cBarInk);
        setBtnColor(btnFindClose, cBarInk);

        btnBrand.setImageDrawable(new UiKit.BrandMarkDrawable(cAccent, true));

        // Pill omnibox with crisp thin gold accent border (matching PC image-6.png!)
        int omniBorder = (priv || dark) ? cAccent : 0x4420201D;
        omnibox.setBackground(UiKit.roundRect(cBox, UiKit.dp(this, 20), omniBorder, UiKit.dp(this, 1)));
        urlInput.setTextColor(cInk);
        urlInput.setHintTextColor(cMuted);
        urlInput.setHint(tr("home_search_hint"));

        tabCountBtn.setTextColor(cBarInk);
        tabCountBtn.setBackground(UiKit.roundRect(Color.TRANSPARENT, UiKit.dp(this, 5), cBarInk, UiKit.dp(this, 1)));

        setBtnColor(btnBack, cBarInk);
        setBtnColor(btnFwd, cBarInk);
        setBtnColor(btnHome, cBarInk);
        setBtnColor(btnReload, cBarInk);
        setBtnColor(btnNewTab, cBarInk);
        setBtnColor(btnTranslate, cBarInk);
        setBtnColor(btnBookmarks, cBarInk);
        setBtnColor(btnHistory, cBarInk);
        setBtnColor(btnDownloads, cBarInk);
        setBtnColor(btnMenu, cBarInk);
        setBtnColor(btnStar, cMuted);
        btnLock.setImageDrawable(new UiKit.IconDrawable(priv ? UiKit.IconDrawable.SHIELD : UiKit.IconDrawable.SEARCH,
                priv ? cAccent : cMuted, 1.9f, this));

        if (progressBar.getProgressDrawable() != null) {
            progressBar.getProgressDrawable().setTint(dark || priv ? cAccent : 0xFF20201D);
        }

        // System status & navigation bars
        Window w = getWindow();
        w.setStatusBarColor(cStrip);
        w.setNavigationBarColor(cBg);
        if (Build.VERSION.SDK_INT >= 23) {
            int flags = w.getDecorView().getSystemUiVisibility();
            if (!dark && !priv) flags |= View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR;
            else flags &= ~View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR;
            if (Build.VERSION.SDK_INT >= 26) {
                if (!dark && !priv) flags |= View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR;
                else flags &= ~View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR;
            }
            w.getDecorView().setSystemUiVisibility(flags);
        }

        rebuildTabStrip();

        // Refresh open start pages with new theme
        refreshStartPages();
    }

    private void rebuildTabStrip() {
        if (tabStrip == null) return;
        tabStrip.removeAllViews();
        float r = UiKit.dp(this, 7);
        boolean dark = prefs.isDark(this);
        for (int i = 0; i < tabs.size(); i++) {
            final int idx = i;
            Tab tb = tabs.get(i);
            boolean active = (i == currentIdx);
            boolean isHome = AppData.HOME_URL.equals(tb.url);

            LinearLayout item = new LinearLayout(this);
            item.setOrientation(LinearLayout.HORIZONTAL);
            item.setGravity(Gravity.CENTER_VERTICAL);
            item.setPadding(UiKit.dp(this, 9), 0, UiKit.dp(this, 4), 0);

            GradientDrawable bg = new GradientDrawable();
            bg.setColor(active ? cPaper : Color.TRANSPARENT);
            bg.setCornerRadii(prefs.barBottom
                    ? new float[]{0, 0, 0, 0, r, r, r, r}
                    : new float[]{r, r, r, r, 0, 0, 0, 0});
            item.setBackground(bg);

            // Mini yellow S icon for Start Page / private shield for incognito (like PC!)
            View fav = new View(this);
            if (tb.isPrivate) {
                fav.setBackground(new UiKit.IconDrawable(UiKit.IconDrawable.SHIELD, cAccent, 1.8f, this));
            } else if (isHome) {
                fav.setBackground(new UiKit.BrandMarkDrawable(cAccent, true));
            } else {
                fav.setBackground(new UiKit.IconDrawable(UiKit.IconDrawable.LOCK, active ? cAccent : cMuted, 1.8f, this));
            }
            LinearLayout.LayoutParams fLp = new LinearLayout.LayoutParams(UiKit.dp(this, 16), UiKit.dp(this, 16));
            fLp.setMargins(0, 0, UiKit.dp(this, 8), 0);
            item.addView(fav, fLp);

            TextView title = new TextView(this);
            String label;
            if (isHome || tb.title == null || tb.title.isEmpty()
                    || tb.title.equalsIgnoreCase("about:blank")
                    || tb.title.startsWith("file:///")) {
                label = isHome ? tr("new_tab") : AppData.hostOf(tb.url);
            } else {
                label = tb.title;
            }
            title.setText(label);
            title.setTextSize(TypedValue.COMPLEX_UNIT_SP, 13.5f);
            title.setTypeface(active ? UiKit.fontBold(this) : UiKit.fontMedium(this));
            title.setTextColor(active ? cInk : (dark || tb.isPrivate ? cMuted : cBarInk));
            title.setSingleLine(true);
            title.setEllipsize(TextUtils.TruncateAt.END);
            LinearLayout.LayoutParams tLp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f);
            item.addView(title, tLp);

            ImageButton xBtn = new ImageButton(this);
            xBtn.setImageDrawable(new UiKit.IconDrawable(UiKit.IconDrawable.CLOSE,
                    active ? cInk : (dark || tb.isPrivate ? cMuted : cBarInk), 1.9f, this));
            xBtn.setBackgroundColor(Color.TRANSPARENT);
            int xp = UiKit.dp(this, 6);
            xBtn.setPadding(xp, xp, xp, xp);
            xBtn.setOnClickListener(v -> closeTab(idx));
            item.addView(xBtn, new LinearLayout.LayoutParams(UiKit.dp(this, 26), UiKit.dp(this, 26)));

            item.setOnClickListener(v -> selectTab(idx));

            LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(UiKit.dp(this, 188), UiKit.dp(this, 36));
            lp.setMargins(0, 0, UiKit.dp(this, 3), 0);
            tabStrip.addView(item, lp);
            if (i == animateNewTabIdx) {
                animateNewTabIdx = -1;
                item.setAlpha(0f);
                item.setScaleX(0.86f);
                item.setScaleY(0.86f);
                item.setTranslationY(UiKit.dp(this, prefs.barBottom ? -8 : 8));
                item.animate().alpha(1f).scaleX(1f).scaleY(1f).translationY(0f)
                        .setDuration(200).setInterpolator(new DecelerateInterpolator()).start();
            }
            if (active && tabScroll != null) {
                tabScroll.post(() -> tabScroll.smoothScrollTo(item.getLeft(), 0));
            }
        }
        // Place '+' right next to the tabs just like PC StenBrowser!
        if (btnNewTab != null) {
            ViewGroup parent = (ViewGroup) btnNewTab.getParent();
            if (parent != null) parent.removeView(btnNewTab);
            LinearLayout.LayoutParams ntLp = new LinearLayout.LayoutParams(UiKit.dp(this, 34), UiKit.dp(this, 34));
            ntLp.setMargins(UiKit.dp(this, 4), 0, UiKit.dp(this, 4), UiKit.dp(this, 2));
            tabStrip.addView(btnNewTab, ntLp);
        }
    }

    private void setBtnColor(ImageButton b, int color) {
        if (b.getDrawable() instanceof UiKit.IconDrawable) {
            ((UiKit.IconDrawable) b.getDrawable()).setColor(color);
        }
    }

    /* ================= TABS & WEBVIEW ================= */
    @SuppressLint({"SetJavaScriptEnabled", "AddJavascriptInterface"})
    private Tab createTab(String url, boolean isPrivate, boolean switchTo) {
        WebView wv = new WebView(this);
        wv.setBackgroundColor(isPrivate ? 0xFF14121C : (prefs.isDark(this) ? 0xFF161714 : 0xFFF7F5EC));

        WebSettings s = wv.getSettings();
        s.setJavaScriptEnabled(true);
        s.setDomStorageEnabled(!isPrivate);
        s.setDatabaseEnabled(!isPrivate);
        s.setLoadWithOverviewMode(true);
        s.setUseWideViewPort(true);
        s.setBuiltInZoomControls(true);
        s.setDisplayZoomControls(false);
        s.setAllowFileAccess(true);
        s.setMediaPlaybackRequiresUserGesture(false);
        s.setMixedContentMode(WebSettings.MIXED_CONTENT_COMPATIBILITY_MODE);
        s.setCacheMode(isPrivate ? WebSettings.LOAD_NO_CACHE : WebSettings.LOAD_DEFAULT);
        s.setSaveFormData(!isPrivate);

        CookieManager.getInstance().setAcceptCookie(true);
        CookieManager.getInstance().setAcceptThirdPartyCookies(wv, !isPrivate);

        final Tab tab = new Tab(wv, isPrivate);

        wv.addJavascriptInterface(new Object() {
            @JavascriptInterface
            public void navigate(final String input) {
                main.post(() -> navigateActive(input));
            }
            @JavascriptInterface
            public void addPin() {
                main.post(() -> showAddPinDialog());
            }
            @JavascriptInterface
            public void pickEngine() {
                main.post(() -> pickEngineDialog());
            }
            @JavascriptInterface
            public void openSettings() {
                main.post(() -> showSettingsDialog());
            }
            @JavascriptInterface
            public void openFile() {
                main.post(() -> openLocalFile());
            }
        }, "StenBridge");

        wv.setWebViewClient(new WebViewClient() {
            @Override
            public WebResourceResponse shouldInterceptRequest(WebView view, WebResourceRequest req) {
                if (prefs.adBlock && req != null && req.getUrl() != null && !req.isForMainFrame()) {
                    String u = req.getUrl().toString();
                    if (AppData.isAdUrl(u)) {
                        return new WebResourceResponse("text/plain", "utf-8", new ByteArrayInputStream(new byte[0]));
                    }
                }
                return super.shouldInterceptRequest(view, req);
            }

            @Override
            public boolean shouldOverrideUrlLoading(WebView view, WebResourceRequest req) {
                String u = req.getUrl().toString();
                if (u.startsWith("http://") || u.startsWith("https://")) return false;
                try {
                    Intent i = u.startsWith("intent://")
                            ? Intent.parseUri(u, Intent.URI_INTENT_SCHEME)
                            : new Intent(Intent.ACTION_VIEW, Uri.parse(u));
                    startActivity(i);
                } catch (Exception ignored) {
                    toast(u);
                }
                return true;
            }

            @Override
            public void onPageStarted(WebView view, String url, Bitmap favicon) {
                if (url != null && !url.startsWith("data:") && !url.startsWith("file:///android_asset") && !"about:blank".equals(url)) {
                    tab.url = url;
                }
                if (tab == activeTab()) updateUrlBar();
            }

            @Override
            public void onPageFinished(WebView view, String url) {
                boolean isLocalStart = url == null || url.startsWith("data:") || url.startsWith("file:///android_asset") || "about:blank".equals(url);
                if (!isLocalStart) {
                    tab.url = url;
                    String t = view.getTitle();
                    if (t != null && !t.isEmpty() && !t.equalsIgnoreCase("about:blank") && !t.startsWith("file:///")) {
                        tab.title = t;
                    }
                    if (!tab.isPrivate) prefs.addHistory(tab.title, url);
                } else if (AppData.HOME_URL.equals(tab.url)) {
                    tab.title = tr("new_tab");
                }
                injectScripts(tab);
                rebuildTabStrip();
                if (tab == activeTab()) updateUrlBar();
            }
        });

        wv.setWebChromeClient(new WebChromeClient() {
            @Override
            public void onProgressChanged(WebView view, int newProgress) {
                tab.progress = newProgress;
                if (tab == activeTab()) {
                    progressBar.setProgress(newProgress);
                    progressBar.setVisibility(newProgress < 100 ? View.VISIBLE : View.INVISIBLE);
                }
            }

            @Override
            public void onReceivedTitle(WebView view, String title) {
                if (AppData.HOME_URL.equals(tab.url)) {
                    tab.title = tr("new_tab");
                    rebuildTabStrip();
                    return;
                }
                if (title != null && !title.isEmpty()
                        && !title.equalsIgnoreCase("about:blank")
                        && !title.startsWith("file:///")) {
                    tab.title = title;
                    rebuildTabStrip();
                }
            }

            @Override
            public boolean onConsoleMessage(ConsoleMessage cm) {
                String line = "[" + cm.messageLevel() + "] " + cm.message();
                tab.logs.add(line);
                if (tab.logs.size() > 150) tab.logs.remove(0);
                return super.onConsoleMessage(cm);
            }

            @Override
            public void onShowCustomView(View view, CustomViewCallback callback) {
                if (customView != null) {
                    callback.onCustomViewHidden();
                    return;
                }
                customView = view;
                customViewCallback = callback;
                fullscreenContainer.addView(view, new FrameLayout.LayoutParams(
                        ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));
                fullscreenContainer.setVisibility(View.VISIBLE);
                rootLayout.setVisibility(View.GONE);
                getWindow().getDecorView().setSystemUiVisibility(
                        View.SYSTEM_UI_FLAG_FULLSCREEN | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION | View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY);
            }

            @Override
            public void onHideCustomView() {
                exitFullscreen();
            }

            @Override
            public boolean onShowFileChooser(WebView webView, ValueCallback<Uri[]> cb, FileChooserParams params) {
                if (fileCallback != null) fileCallback.onReceiveValue(null);
                fileCallback = cb;
                try {
                    startActivityForResult(params.createIntent(), REQ_FILE_CHOOSER);
                } catch (Exception e) {
                    fileCallback = null;
                    return false;
                }
                return true;
            }
        });

        wv.setFindListener((active, count, done) -> {
            if (findBar.getVisibility() == View.VISIBLE) {
                findCount.setText(count == 0 ? "0/0" : ((active + 1) + "/" + count));
            }
        });

        wv.setDownloadListener((dlUrl, ua, cd, mime, len) -> {
            try {
                if (!dlUrl.startsWith("http://") && !dlUrl.startsWith("https://")) return;
                String name = URLUtil.guessFileName(dlUrl, cd, mime);
                DownloadManager.Request req = new DownloadManager.Request(Uri.parse(dlUrl));
                req.setMimeType(mime);
                req.addRequestHeader("User-Agent", ua);
                req.setTitle(name);
                req.setNotificationVisibility(DownloadManager.Request.VISIBILITY_VISIBLE_NOTIFY_COMPLETED);
                req.setDestinationInExternalPublicDir(Environment.DIRECTORY_DOWNLOADS, name);
                DownloadManager dm = (DownloadManager) getSystemService(DOWNLOAD_SERVICE);
                if (dm != null) dm.enqueue(req);
                if (!tab.isPrivate) prefs.addDownload(name, dlUrl);
                toast(tr("download_started") + ": " + name);
            } catch (Exception e) {
                toast("Download error: " + e.getMessage());
            }
        });

        tabs.add(tab);
        animateNewTabIdx = tabs.size() - 1;
        updateTabBadge();
        navigateTab(tab, url);
        if (switchTo) selectTab(tabs.size() - 1);
        return tab;
    }

    private void selectTab(int idx) {
        if (idx < 0 || idx >= tabs.size()) return;
        hideSuggestions();
        int oldIdx = prevTabIdx;
        prevTabIdx = idx;
        currentIdx = idx;
        detachSplit();
        webContainer.removeAllViews();
        Tab t = tabs.get(idx);
        webContainer.addView(t.web, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));
        // Smooth tab switch animation (fade + slight horizontal slide)
        if (oldIdx >= 0 && oldIdx != idx) {
            float dir = idx > oldIdx ? 1f : -1f;
            t.web.setAlpha(0f);
            t.web.setTranslationX(dir * UiKit.dp(this, 24));
            t.web.animate().alpha(1f).translationX(0f)
                    .setDuration(190).setInterpolator(new DecelerateInterpolator()).start();
        } else {
            t.web.setAlpha(1f);
            t.web.setTranslationX(0f);
        }
        applyTheme();
        updateUrlBar();
        updateTabBadge();
    }

    private void closeTab(int idx) {
        if (idx < 0 || idx >= tabs.size()) return;
        hideSuggestions();
        detachSplit();
        Tab removed = tabs.remove(idx);
        if (savable(removed)) {
            closedUrls.add(0, removed.url);
            if (closedUrls.size() > 30) closedUrls.remove(30);
        }
        webContainer.removeView(removed.web);
        try {
            if (removed.isPrivate) removed.web.clearCache(true);
            removed.web.animate().cancel();
            removed.web.destroy();
        } catch (Exception ignored) {}

        if (tabs.isEmpty()) {
            prevTabIdx = -1;
            createTab(AppData.HOME_URL, false, true);
        } else {
            int next = Math.min(idx, tabs.size() - 1);
            prevTabIdx = (idx == currentIdx) ? idx + 1 : -1;
            selectTab(next);
        }
    }

    private void navigateActive(String raw) {
        hideSuggestions();
        Tab t = activeTab();
        if (t == null) t = createTab(AppData.HOME_URL, false, true);
        navigateTab(t, raw);
    }

    private void navigateTab(Tab t, String raw) {
        String resolved = AppData.resolveInput(raw, prefs.engineIndex);
        if (resolved == null) return;
        if (AppData.HOME_URL.equals(resolved)) {
            loadStartPage(t);
        } else {
            t.url = resolved;
            t.web.loadUrl(resolved);
        }
        if (t == activeTab()) updateUrlBar();
    }

    private void loadStartPage(Tab t) {
        t.url = AppData.HOME_URL;
        t.title = tr("new_tab");
        String customUrl = (prefs.wallpaperMode == 3) ? getCustomWallpaperDataUrl() : null;
        String html = StartPage.build(prefs.isDark(this), t.isPrivate, prefs.accent(), prefs.lang,
                prefs.engineIndex, prefs.wallpaperMode, prefs.wallpaperDim, customUrl, prefs.pins);
        t.web.loadDataWithBaseURL("file:///android_asset/", html, "text/html", "utf-8", null);
        if (t == activeTab()) updateUrlBar();
    }

    private void refreshStartPages() {
        for (Tab tab : tabs) {
            if (AppData.HOME_URL.equals(tab.url)) loadStartPage(tab);
        }
    }

    private File customWallpaperFile() {
        return new File(getFilesDir(), "wallpaper.jpg");
    }

    private String getCustomWallpaperDataUrl() {
        if (customWallLoaded) return customWallCache;
        customWallLoaded = true;
        File f = customWallpaperFile();
        if (!f.exists() || f.length() == 0 || f.length() > 1_500_000) return null;
        try (FileInputStream fis = new FileInputStream(f)) {
            byte[] buf = new byte[(int) f.length()];
            int off = 0;
            while (off < buf.length) {
                int r = fis.read(buf, off, buf.length - off);
                if (r <= 0) break;
                off += r;
            }
            customWallCache = "data:image/jpeg;base64," + Base64.encodeToString(buf, 0, off, Base64.NO_WRAP);
        } catch (Exception ignored) {
            customWallCache = null;
        }
        return customWallCache;
    }

    private void saveCustomWallpaper(Uri uri) {
        try {
            InputStream is = getContentResolver().openInputStream(uri);
            if (is == null) return;
            Bitmap raw = BitmapFactory.decodeStream(is);
            is.close();
            if (raw == null) return;
            int maxDim = 1440;
            int w = raw.getWidth(), h = raw.getHeight();
            Bitmap scaled = raw;
            if (w > maxDim || h > maxDim) {
                float sc = Math.min((float) maxDim / w, (float) maxDim / h);
                scaled = Bitmap.createScaledBitmap(raw, Math.max(1, Math.round(w * sc)), Math.max(1, Math.round(h * sc)), true);
            }
            ByteArrayOutputStream bos = new ByteArrayOutputStream();
            scaled.compress(Bitmap.CompressFormat.JPEG, 82, bos);
            byte[] bytes = bos.toByteArray();
            try (FileOutputStream fos = new FileOutputStream(customWallpaperFile())) {
                fos.write(bytes);
            }
            if (scaled != raw) scaled.recycle();
            raw.recycle();
            customWallCache = "data:image/jpeg;base64," + Base64.encodeToString(bytes, Base64.NO_WRAP);
            customWallLoaded = true;
            prefs.wallpaperMode = 3;
            prefs.save();
            refreshStartPages();
        } catch (Exception e) {
            toast(e.getMessage());
        }
    }

    private void pickWallpaperImage() {
        try {
            Intent i = new Intent(Intent.ACTION_OPEN_DOCUMENT);
            i.addCategory(Intent.CATEGORY_OPENABLE);
            i.setType("image/*");
            startActivityForResult(i, REQ_PICK_WALLPAPER);
        } catch (Exception e) {
            toast(e.getMessage());
        }
    }

    /* ================= LIVE SUGGESTIONS ================= */
    private void hideSuggestions() {
        sugVersion++;
        if (sugRunnable != null) {
            main.removeCallbacks(sugRunnable);
            sugRunnable = null;
        }
        if (suggestPanel != null) {
            suggestPanel.setVisibility(View.GONE);
            suggestPanel.removeAllViews();
        }
    }

    private void updateSuggestions(String rawQuery) {
        if (suggestPanel == null) return;
        final String q = rawQuery == null ? "" : rawQuery.trim();
        if (q.isEmpty() || q.length() > 200) {
            hideSuggestions();
            return;
        }
        final int ver = ++sugVersion;
        if (sugRunnable != null) main.removeCallbacks(sugRunnable);
        suggestPanel.removeAllViews();

        final Tab owner = activeTab();
        final boolean isPriv = owner != null && owner.isPrivate;
        final Set<String> seenUrls = new HashSet<>();
        final Set<String> seenTexts = new HashSet<>();
        final String ql = q.toLowerCase(Locale.ROOT);
        int localCount = 0;

        // 1. Open tabs
        for (int i = 0; i < tabs.size() && localCount < 5; i++) {
            Tab tb = tabs.get(i);
            if (tb == owner || tb.isPrivate != isPriv || AppData.HOME_URL.equals(tb.url)) continue;
            if ((tb.title != null && tb.title.toLowerCase(Locale.ROOT).contains(ql))
                    || tb.url.toLowerCase(Locale.ROOT).contains(ql)) {
                final int targetIdx = i;
                addSuggestionRow(UiKit.IconDrawable.PLUS, tb.title, AppData.hostOf(tb.url), tr("to_tab"),
                        () -> { hideSuggestions(); urlInput.clearFocus(); hideKeyboard(urlInput); selectTab(targetIdx); });
                seenUrls.add(tb.url);
                localCount++;
            }
        }
        // 2. Bookmarks
        for (AppData.LinkItem b : prefs.bookmarks) {
            if (localCount >= 5) break;
            if ((b.title.toLowerCase(Locale.ROOT).contains(ql) || b.url.toLowerCase(Locale.ROOT).contains(ql)) && seenUrls.add(b.url)) {
                addSuggestionRow(UiKit.IconDrawable.STAR_FILLED, b.title.isEmpty() ? AppData.hostOf(b.url) : b.title, b.url, tr("bookmark_item"),
                        () -> { hideSuggestions(); urlInput.clearFocus(); hideKeyboard(urlInput); navigateActive(b.url); });
                seenTexts.add(b.title.toLowerCase(Locale.ROOT));
                localCount++;
            }
        }
        // 3. Shortcuts
        for (AppData.LinkItem p : prefs.pins) {
            if (localCount >= 5) break;
            if ((p.title.toLowerCase(Locale.ROOT).contains(ql) || p.url.toLowerCase(Locale.ROOT).contains(ql)) && seenUrls.add(p.url)) {
                addSuggestionRow(UiKit.IconDrawable.HOME, p.title, p.url, tr("shortcut_item"),
                        () -> { hideSuggestions(); urlInput.clearFocus(); hideKeyboard(urlInput); navigateActive(p.url); });
                seenTexts.add(p.title.toLowerCase(Locale.ROOT));
                localCount++;
            }
        }
        // 4. History (skipped in Private mode)
        if (!isPriv) {
            for (AppData.LinkItem h : prefs.history) {
                if (localCount >= 6) break;
                if ((h.title.toLowerCase(Locale.ROOT).contains(ql) || h.url.toLowerCase(Locale.ROOT).contains(ql)) && seenUrls.add(h.url)) {
                    addSuggestionRow(UiKit.IconDrawable.HISTORY, h.title.isEmpty() ? AppData.hostOf(h.url) : h.title, h.url, tr("history_item"),
                            () -> { hideSuggestions(); urlInput.clearFocus(); hideKeyboard(urlInput); navigateActive(h.url); });
                    seenTexts.add(h.title.toLowerCase(Locale.ROOT));
                    localCount++;
                }
            }
        }

        if (localCount > 0) showSuggestPanel();
        else suggestPanel.setVisibility(View.GONE);

        // 5. Debounced live online autocomplete
        if (prefs.liveSuggestions && !isPriv && q.length() >= 2 && !q.startsWith("http://") && !q.startsWith("https://")) {
            final int engine = prefs.engineIndex;
            final String engName = AppData.ENGINE_NAMES[engine];
            sugRunnable = () -> new Thread(() -> {
                List<String> online = fetchSuggestions(q, engine);
                if (online.isEmpty()) return;
                main.post(() -> {
                    if (ver != sugVersion || !urlInput.hasFocus()) return;
                    int added = 0;
                    boolean hadLocal = suggestPanel.getChildCount() > 0;
                    for (String s : online) {
                        if (added >= 4) break;
                        String sl = s.toLowerCase(Locale.ROOT);
                        if (sl.equals(ql) || !seenTexts.add(sl)) continue;
                        if (added == 0 && hadLocal) {
                            View sep = new View(MainActivity.this);
                            sep.setBackgroundColor(cBorder);
                            LinearLayout.LayoutParams sLp = new LinearLayout.LayoutParams(
                                    ViewGroup.LayoutParams.MATCH_PARENT, UiKit.dp(MainActivity.this, 1));
                            sLp.setMargins(UiKit.dp(MainActivity.this, 10), UiKit.dp(MainActivity.this, 4),
                                    UiKit.dp(MainActivity.this, 10), UiKit.dp(MainActivity.this, 4));
                            suggestPanel.addView(sep, sLp);
                        }
                        final String target = s;
                        addSuggestionRow(UiKit.IconDrawable.SEARCH, target, null, engName,
                                () -> { hideSuggestions(); urlInput.clearFocus(); hideKeyboard(urlInput); navigateActive(target); });
                        added++;
                    }
                    if (added > 0) showSuggestPanel();
                });
            }).start();
            main.postDelayed(sugRunnable, 180);
        }
    }

    private void showSuggestPanel() {
        if (suggestPanel.getVisibility() != View.VISIBLE) {
            suggestPanel.setVisibility(View.VISIBLE);
            suggestPanel.setAlpha(0f);
            suggestPanel.setTranslationY(UiKit.dp(this, prefs.barBottom ? 6 : -6));
            suggestPanel.animate().alpha(1f).translationY(0f)
                    .setDuration(140).setInterpolator(new DecelerateInterpolator()).start();
        }
    }

    private void addSuggestionRow(int iconKind, String title, String subtitle, String badge, Runnable action) {
        LinearLayout row = new LinearLayout(this);
        row.setOrientation(LinearLayout.HORIZONTAL);
        row.setGravity(Gravity.CENTER_VERTICAL);
        row.setPadding(UiKit.dp(this, 10), UiKit.dp(this, 9), UiKit.dp(this, 10), UiKit.dp(this, 9));
        row.setBackground(UiKit.ripple(Color.TRANSPARENT, UiKit.dp(this, 9), 0x22FFCF36));

        View ico = new View(this);
        ico.setBackground(new UiKit.IconDrawable(iconKind,
                iconKind == UiKit.IconDrawable.STAR_FILLED ? cAccent : cMuted, 1.8f, this));
        LinearLayout.LayoutParams iLp = new LinearLayout.LayoutParams(UiKit.dp(this, 18), UiKit.dp(this, 18));
        iLp.setMargins(0, 0, UiKit.dp(this, 12), 0);
        row.addView(ico, iLp);

        LinearLayout info = new LinearLayout(this);
        info.setOrientation(LinearLayout.VERTICAL);
        TextView tv = new TextView(this);
        tv.setText(title);
        tv.setTextSize(TypedValue.COMPLEX_UNIT_SP, 14.5f);
        tv.setTypeface(UiKit.fontMedium(this));
        tv.setTextColor(cInk);
        tv.setSingleLine(true);
        tv.setEllipsize(TextUtils.TruncateAt.END);
        info.addView(tv);
        if (subtitle != null && !subtitle.isEmpty()) {
            TextView sub = new TextView(this);
            sub.setText(subtitle);
            sub.setTextSize(TypedValue.COMPLEX_UNIT_SP, 12);
            sub.setTypeface(UiKit.fontRegular(this));
            sub.setTextColor(cMuted);
            sub.setSingleLine(true);
            sub.setEllipsize(TextUtils.TruncateAt.MIDDLE);
            info.addView(sub);
        }
        row.addView(info, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f));

        if (badge != null && !badge.isEmpty()) {
            TextView b = new TextView(this);
            b.setText(badge);
            b.setTextSize(TypedValue.COMPLEX_UNIT_SP, 11);
            b.setTypeface(UiKit.fontRegular(this));
            b.setTextColor(cMuted);
            b.setPadding(UiKit.dp(this, 8), 0, 0, 0);
            row.addView(b);
        }

        row.setOnClickListener(v -> action.run());
        suggestPanel.addView(row, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));
    }

    private List<String> fetchSuggestions(String query, int engine) {
        List<String> out = new ArrayList<>();
        HttpURLConnection conn = null;
        try {
            conn = (HttpURLConnection) new URL(AppData.suggestUrl(engine, query)).openConnection();
            conn.setConnectTimeout(2500);
            conn.setReadTimeout(2500);
            conn.setRequestProperty("User-Agent", "StenBrowser/" + AppData.APP_VERSION);
            if (conn.getResponseCode() != 200) return out;
            BufferedReader br = new BufferedReader(new InputStreamReader(conn.getInputStream(), "UTF-8"));
            StringBuilder sb = new StringBuilder();
            String line;
            while ((line = br.readLine()) != null) sb.append(line);
            br.close();
            JSONArray root = new JSONArray(sb.toString());
            if (root.length() < 2) return out;
            JSONArray items = root.getJSONArray(1);
            for (int i = 0; i < items.length() && out.size() < 6; i++) {
                String s = items.optString(i, "").trim();
                if (!s.isEmpty() && s.length() <= 120) out.add(s);
            }
        } catch (Exception ignored) {
        } finally {
            if (conn != null) conn.disconnect();
        }
        return out;
    }

    private void pickEngineDialog() {
        new AlertDialog.Builder(this)
                .setTitle(tr("engine"))
                .setSingleChoiceItems(AppData.ENGINE_NAMES, prefs.engineIndex, (d, i) -> {
                    prefs.engineIndex = i;
                    prefs.save();
                    for (Tab tab : tabs) {
                        if (AppData.HOME_URL.equals(tab.url)) loadStartPage(tab);
                    }
                    d.dismiss();
                })
                .setNegativeButton(tr("cancel"), null)
                .show();
    }

    private void openLocalFile() {
        try {
            Intent i = new Intent(Intent.ACTION_OPEN_DOCUMENT);
            i.addCategory(Intent.CATEGORY_OPENABLE);
            i.setType("*/*");
            startActivityForResult(i, REQ_FILE_CHOOSER);
        } catch (Exception e) {
            toast(e.getMessage());
        }
    }

    private void injectScripts(Tab t) {
        if (AppData.HOME_URL.equals(t.url)) return;
        if (prefs.cookieHider) t.web.evaluateJavascript(AppData.COOKIE_HIDER_JS, null);
        if (prefs.darkReader) t.web.evaluateJavascript(AppData.DARK_READER_JS, null);
    }

    private void updateUrlBar() {
        Tab t = activeTab();
        if (t == null) return;
        boolean isHome = AppData.HOME_URL.equals(t.url);
        if (!urlInput.hasFocus()) {
            urlInput.setText(isHome ? "" : t.url);
        }
        boolean canBack = t.web.canGoBack();
        boolean canFwd = t.web.canGoForward();
        btnBack.setEnabled(canBack);
        btnBack.setAlpha(canBack ? 1f : 0.35f);
        btnFwd.setEnabled(canFwd);
        btnFwd.setAlpha(canFwd ? 1f : 0.35f);
        if (btnStar != null) {
            boolean saved = !isHome && prefs.isBookmarked(t.url);
            btnStar.setImageDrawable(new UiKit.IconDrawable(
                    saved ? UiKit.IconDrawable.STAR_FILLED : UiKit.IconDrawable.STAR,
                    saved ? cAccent : cMuted, 1.8f, this));
            btnStar.setVisibility(isHome ? View.GONE : View.VISIBLE);
        }
        if (btnLock != null) {
            btnLock.setImageDrawable(new UiKit.IconDrawable(
                    t.isPrivate ? UiKit.IconDrawable.SHIELD : (isHome ? UiKit.IconDrawable.SEARCH : UiKit.IconDrawable.LOCK),
                    t.isPrivate ? cAccent : (isHome ? cMuted : (prefs.isDark(this) ? 0xFF5BD98A : 0xFF22864A)),
                    1.9f, this));
        }
    }

    private void updateTabBadge() {
        tabCountBtn.setText(tabs.size() > 99 ? "∞" : String.valueOf(tabs.size()));
        rebuildTabStrip();
    }

    private void closeFind() {
        findBar.setVisibility(View.GONE);
        Tab t = activeTab();
        if (t != null) t.web.clearMatches();
        hideKeyboard(findInput);
    }

    private void hideKeyboard(View v) {
        InputMethodManager imm = (InputMethodManager) getSystemService(Context.INPUT_METHOD_SERVICE);
        if (imm != null) imm.hideSoftInputFromWindow(v.getWindowToken(), 0);
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        if (requestCode == REQ_PICK_WALLPAPER && resultCode == RESULT_OK && data != null && data.getData() != null) {
            saveCustomWallpaper(data.getData());
        } else if (requestCode == REQ_FILE_CHOOSER) {
            if (fileCallback != null) {
                Uri[] result = WebChromeClient.FileChooserParams.parseResult(resultCode, data);
                fileCallback.onReceiveValue(result);
                fileCallback = null;
            } else if (resultCode == RESULT_OK && data != null && data.getData() != null) {
                String u = data.getData().toString();
                Tab t = activeTab();
                if (t != null) {
                    t.url = u;
                    t.web.loadUrl(u);
                    updateUrlBar();
                }
            }
        }
        super.onActivityResult(requestCode, resultCode, data);
    }

    private void exitFullscreen() {
        if (customView == null) return;
        fullscreenContainer.removeView(customView);
        fullscreenContainer.setVisibility(View.GONE);
        rootLayout.setVisibility(View.VISIBLE);
        customView = null;
        if (customViewCallback != null) {
            customViewCallback.onCustomViewHidden();
            customViewCallback = null;
        }
        applyTheme();
    }

    @Override
    public void onBackPressed() {
        if (customView != null) {
            exitFullscreen();
            return;
        }
        if (findBar.getVisibility() == View.VISIBLE) {
            closeFind();
            return;
        }
        Tab t = activeTab();
        if (t != null && !AppData.HOME_URL.equals(t.url) && t.web.canGoBack()) {
            t.web.goBack();
            return;
        }
        super.onBackPressed();
    }

    /* ================= DIALOGS & SHEETS ================= */
    private void showSiteInfo() {
        Tab t = activeTab();
        if (t == null) return;
        boolean https = t.url.startsWith("https://");
        new AlertDialog.Builder(this)
                .setTitle(t.isPrivate ? "🕵 " + tr("private_badge") : AppData.hostOf(t.url))
                .setMessage(t.url + "\n\n" + (https ? "🔒 HTTPS" : "ℹ Local / HTTP")
                        + "\nAdBlock Lite: " + (prefs.adBlock ? tr("on") : tr("off"))
                        + "\nDark Reader: " + (prefs.darkReader ? tr("on") : tr("off")))
                .setPositiveButton(tr("ok"), null)
                .setNeutralButton("Copy", (d, w) -> {
                    ClipboardManager cm = (ClipboardManager) getSystemService(CLIPBOARD_SERVICE);
                    if (cm != null) cm.setPrimaryClip(ClipData.newPlainText("url", t.url));
                    toast("URL copied");
                })
                .show();
    }

    private void showTabsDialog() {
        LinearLayout list = new LinearLayout(this);
        list.setOrientation(LinearLayout.VERTICAL);
        int p = UiKit.dp(this, 12);
        list.setPadding(p, p, p, p);

        final AlertDialog dlg = new AlertDialog.Builder(this)
                .setTitle(tr("tabs") + " (" + tabs.size() + ")")
                .setView(wrapScroll(list))
                .setPositiveButton("+ " + tr("new_tab"), (d, w) -> createTab(AppData.HOME_URL, false, true))
                .setNeutralButton("🕵 " + tr("private_tab"), (d, w) -> createTab(AppData.HOME_URL, true, true))
                .setNegativeButton(tr("close_all"), (d, w) -> {
                    for (Tab tb : tabs) { try { tb.web.destroy(); } catch (Exception ignored) {} }
                    tabs.clear();
                    createTab(AppData.HOME_URL, false, true);
                })
                .create();

        for (int i = 0; i < tabs.size(); i++) {
            final int idx = i;
            Tab tb = tabs.get(i);
            LinearLayout row = new LinearLayout(this);
            row.setOrientation(LinearLayout.HORIZONTAL);
            row.setGravity(Gravity.CENTER_VERTICAL);
            row.setPadding(UiKit.dp(this, 12), UiKit.dp(this, 10), UiKit.dp(this, 6), UiKit.dp(this, 10));
            row.setBackground(UiKit.roundRect(idx == currentIdx ? 0x26FFCF36 : 0x10FFFFFF, UiKit.dp(this, 5),
                    idx == currentIdx ? cAccent : 0x22FFFFFF, UiKit.dp(this, 1)));

            LinearLayout info = new LinearLayout(this);
            info.setOrientation(LinearLayout.VERTICAL);
            TextView tt = new TextView(this);
            tt.setText((tb.isPrivate ? "🕵 " : "") + (tb.title.isEmpty() ? AppData.hostOf(tb.url) : tb.title));
            tt.setTextSize(TypedValue.COMPLEX_UNIT_SP, 14);
            tt.setTypeface(null, Typeface.BOLD);
            tt.setSingleLine(true);
            tt.setEllipsize(TextUtils.TruncateAt.END);
            TextView tu = new TextView(this);
            tu.setText(AppData.hostOf(tb.url));
            tu.setTextSize(TypedValue.COMPLEX_UNIT_SP, 11.5f);
            tu.setAlpha(0.7f);
            tu.setSingleLine(true);
            info.addView(tt);
            info.addView(tu);
            row.addView(info, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f));

            ImageButton close = iconBtn(UiKit.IconDrawable.CLOSE, v -> {
                dlg.dismiss();
                closeTab(idx);
            });
            setBtnColor(close, 0xFFCCCCCC);
            row.addView(close, new LinearLayout.LayoutParams(UiKit.dp(this, 36), UiKit.dp(this, 36)));
            row.setOnClickListener(v -> { selectTab(idx); dlg.dismiss(); });

            LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
            lp.setMargins(0, 0, 0, UiKit.dp(this, 8));
            list.addView(row, lp);
        }
        dlg.show();
    }

    private final List<String> closedUrls = new ArrayList<>();
    private LinearLayout split;

    private static boolean savable(Tab t) {
        return t != null && !t.isPrivate && t.url != null &&
                (t.url.startsWith("https://") || t.url.startsWith("http://")) && !AppData.HOME_URL.equals(t.url);
    }

    private void detachSplit() {
        if (split == null) return;
        split.removeAllViews();
        webContainer.removeView(split);
        split = null;
    }

    private void toggleSplit() {
        if (split != null) { selectTab(currentIdx); return; }
        Tab left = activeTab();
        List<Tab> others = new ArrayList<>(tabs);
        others.remove(left);
        if (others.isEmpty()) { toast("Откройте вторую вкладку"); return; }
        String[] names = new String[others.size()];
        for (int i=0;i<names.length;i++) names[i] = others.get(i).title;
        new AlertDialog.Builder(this).setTitle("Вторая страница").setItems(names,(dialog,i)-> {
            if (left != activeTab() || !tabs.contains(others.get(i))) return;
            webContainer.removeAllViews();
            split = new LinearLayout(this);
            split.setBackgroundColor(prefs.accent());
            WebView right = others.get(i).web;
            split.addView(left.web,new LinearLayout.LayoutParams(0,-1,1));
            View divider = new View(this);
            split.addView(divider,new LinearLayout.LayoutParams(UiKit.dp(this,8),-1));
            split.addView(right,new LinearLayout.LayoutParams(0,-1,1));
            divider.setOnTouchListener((v,e)->{
                if (e.getActionMasked()==android.view.MotionEvent.ACTION_MOVE && split.getWidth()>0) {
                    float fraction=Math.max(.2f,Math.min(.8f,(v.getLeft()+e.getX())/split.getWidth()));
                    ((LinearLayout.LayoutParams)left.web.getLayoutParams()).weight=fraction;
                    ((LinearLayout.LayoutParams)right.getLayoutParams()).weight=1-fraction;
                    split.requestLayout();
                }
                return true;
            });
            webContainer.addView(split,new FrameLayout.LayoutParams(-1,-1));
        }).show();
    }

    private void askName(String title, java.util.function.Consumer<String> action) {
        EditText input = new EditText(this);
        input.setSingleLine();
        input.setFilters(new android.text.InputFilter[]{new android.text.InputFilter.LengthFilter(50)});
        new AlertDialog.Builder(this).setTitle(title).setView(input).setNegativeButton(android.R.string.cancel,null)
            .setPositiveButton(android.R.string.ok,(d,w)->{
                String name=input.getText().toString().trim();
                if (!name.isEmpty()) action.accept(name);
            }).show();
    }

    private void spacesDialog() {
        List<String> items = new ArrayList<>(prefs.spaces);
        items.add("＋ Создать пространство");
        new AlertDialog.Builder(this).setTitle("Пространства · "+prefs.space)
            .setItems(items.toArray(new String[0]),(d,i)->{
                if(i==prefs.spaces.size()) askName("Новое пространство",this::switchSpace);
                else switchSpace(items.get(i));
            }).show();
    }

    private void switchSpace(String name) {
        if(name.equals(prefs.space))return;
        if(tabs.stream().anyMatch(t->t.isPrivate)) {
            new AlertDialog.Builder(this).setMessage("При переходе приватные вкладки закроются. Продолжить?")
                .setNegativeButton(android.R.string.cancel,null)
                .setPositiveButton(android.R.string.ok,(d,w)->activateSpace(name)).show();
        } else activateSpace(name);
    }

    private void activateSpace(String name) {
        hideSuggestions();closeFind();detachSplit();saveSession();
        webContainer.removeAllViews();
        for(Tab tab:tabs) {tab.web.stopLoading();tab.web.setWebViewClient(new WebViewClient());tab.web.setWebChromeClient(null);tab.web.destroy();}
        tabs.clear();closedUrls.clear();currentIdx=prevTabIdx=-1;
        prefs.activate(name);
        if(prefs.restoreTabs)for(String url:new ArrayList<>(prefs.savedTabs))createTab(url,false,false);
        if(tabs.isEmpty())createTab(AppData.HOME_URL,false,true);
        else selectTab(tabs.size()-1);
    }

    private void foldersDialog() {
        List<String> names=prefs.folders();
        names.add("＋ Сохранить открытые сайты");
        new AlertDialog.Builder(this).setTitle("Папки · "+prefs.space)
            .setItems(names.toArray(new String[0]),(d,i)->{
                if(i==names.size()-1) {
                    List<String> urls=new ArrayList<>();
                    for(Tab t:tabs)if(savable(t) && !urls.contains(t.url))urls.add(t.url);
                    if(urls.isEmpty()){toast("Нет обычных сайтов для сохранения");return;}
                    askName("Название папки",name->{
                        List<String> all=prefs.folder(name);
                        for(String url:urls)if(!all.contains(url))all.add(url);
                        prefs.putFolder(name,all);
                    });
                    return;
                }
                String name=names.get(i);
                List<String> urls=prefs.folder(name);
                new AlertDialog.Builder(this).setTitle(name+" · "+urls.size())
                    .setItems(new String[]{"Открыть все","Добавить текущую страницу","Удалить папку"},(a,k)->{
                        if(k==0){for(String url:urls)createTab(url,false,false);selectTab(tabs.size()-1);}
                        if(k==1 && savable(activeTab()) && !urls.contains(activeTab().url)){
                            urls.add(activeTab().url);prefs.putFolder(name,urls);
                        }
                        if(k==2)new AlertDialog.Builder(this).setMessage("Удалить папку «"+name+"»?")
                            .setPositiveButton(android.R.string.ok,(b,c)->prefs.putFolder(name,new ArrayList<>()))
                            .setNegativeButton(android.R.string.cancel,null).show();
                    }).show();
            }).show();
    }

    @Override public boolean dispatchKeyShortcutEvent(KeyEvent event) {
        if (event.isCtrlPressed() && event.getAction()==KeyEvent.ACTION_DOWN) {
            switch(event.getKeyCode()) {
                case KeyEvent.KEYCODE_T:
                    if(event.isAltPressed())startActivity(new Intent(this,TorActivity.class));
                    else if(event.isShiftPressed()){if(!closedUrls.isEmpty())createTab(closedUrls.remove(0),false,true);}
                    else createTab(AppData.HOME_URL,false,true);
                    return true;
                case KeyEvent.KEYCODE_W: closeTab(currentIdx);return true;
                case KeyEvent.KEYCODE_TAB: if(!tabs.isEmpty())selectTab((currentIdx+tabs.size()+(event.isShiftPressed()?-1:1))%tabs.size());return true;
                case KeyEvent.KEYCODE_SPACE: spacesDialog();return true;
                case KeyEvent.KEYCODE_S: if(event.isShiftPressed()){toggleSplit();return true;}break;
            }
        }
        return super.dispatchKeyShortcutEvent(event);
    }

    private void showMenuDialog() {
        Tab t = activeTab();
        boolean bookmarked = t != null && prefs.isBookmarked(t.url);
        boolean desktop = t != null && t.desktop;

        String[] items = {
                "＋  " + tr("new_tab"),
                "🕵  " + tr("private_tab"),
                "◉  StenBrowser Tor",
                (bookmarked ? "★  " : "☆  ") + tr("bookmark_add"),
                "📑  " + tr("bookmarks"),
                "🕘  " + tr("history"),
                "⬇  " + tr("downloads"),
                "🔍  " + tr("find"),
                "🌐  " + tr("translate"),
                "🖥  " + tr("desktop_site") + "  [" + (desktop ? tr("on") : tr("off")) + "]",
                "🛡  " + tr("adblock") + "  [" + (prefs.adBlock ? tr("on") : tr("off")) + "]",
                "🌙  " + tr("dark_reader") + "  [" + (prefs.darkReader ? tr("on") : tr("off")) + "]",
                "🍪  " + tr("cookie_hider") + "  [" + (prefs.cookieHider ? tr("on") : tr("off")) + "]",
                "⌘  " + tr("console"),
                "↗  " + tr("share"),
                "⚙  " + tr("settings"),
                "◈  Пространства · " + prefs.space,
                "▤  Папки вкладок",
                split == null ? "◫  Два сайта рядом" : "◫  Завершить разделение",
                "↶  Вернуть закрытую вкладку",
        };

        new AlertDialog.Builder(this)
                .setTitle("StenBrowser v" + AppData.APP_VERSION)
                .setItems(items, (d, which) -> {
                    int action = which==2 ? 15 : (which>2 && which<=15 ? which-1 : which);
                    switch (action) {
                        case 0: createTab(AppData.HOME_URL, false, true); break;
                        case 1: createTab(AppData.HOME_URL, true, true); break;
                        case 2:
                            if (t != null) {
                                boolean added = prefs.toggleBookmark(t.title, t.url);
                                toast(tr(added ? "bookmark_saved" : "bookmark_removed"));
                            }
                            break;
                        case 3: showLinkListDialog(tr("bookmarks"), prefs.bookmarks, true); break;
                        case 4: showLinkListDialog(tr("history"), prefs.history, false); break;
                        case 5: showLinkListDialog(tr("downloads"), prefs.downloads, false); break;
                        case 6:
                            findBar.setVisibility(View.VISIBLE);
                            findInput.requestFocus();
                            break;
                        case 7: showTranslateDialog(); break;
                        case 8:
                            if (t != null) {
                                t.desktop = !t.desktop;
                                String ua = t.desktop
                                        ? "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36"
                                        : null;
                                t.web.getSettings().setUserAgentString(ua);
                                t.web.reload();
                            }
                            break;
                        case 9:
                            prefs.adBlock = !prefs.adBlock; prefs.save();
                            toast(tr("adblock") + ": " + tr(prefs.adBlock ? "on" : "off"));
                            break;
                        case 10:
                            prefs.darkReader = !prefs.darkReader; prefs.save();
                            if (t != null) t.web.evaluateJavascript(prefs.darkReader ? AppData.DARK_READER_JS : AppData.DARK_READER_OFF_JS, null);
                            break;
                        case 11:
                            prefs.cookieHider = !prefs.cookieHider; prefs.save();
                            if (t != null) t.web.evaluateJavascript(prefs.cookieHider ? AppData.COOKIE_HIDER_JS : AppData.COOKIE_HIDER_OFF_JS, null);
                            break;
                        case 12: showConsoleDialog(); break;
                        case 13:
                            if (t != null && !AppData.HOME_URL.equals(t.url)) {
                                Intent share = new Intent(Intent.ACTION_SEND);
                                share.setType("text/plain");
                                share.putExtra(Intent.EXTRA_TEXT, t.url);
                                startActivity(Intent.createChooser(share, tr("share")));
                            }
                            break;
                        case 14: showSettingsDialog(); break;
                        case 15: startActivity(new Intent(this, TorActivity.class)); break;
                        case 16: spacesDialog(); break;
                        case 17: foldersDialog(); break;
                        case 18: toggleSplit(); break;
                        case 19: if (!closedUrls.isEmpty()) createTab(closedUrls.remove(0), false, true);
                                 else toast("Нет закрытых вкладок"); break;
                    }
                })
                .show();
    }

    private void showLinkListDialog(String title, final List<AppData.LinkItem> items, final boolean isBookmarks) {
        if (items.isEmpty()) {
            new AlertDialog.Builder(this).setTitle(title).setMessage(tr("empty")).setPositiveButton(tr("ok"), null).show();
            return;
        }
        String[] labels = new String[items.size()];
        for (int i = 0; i < items.size(); i++) {
            AppData.LinkItem it = items.get(i);
            labels[i] = (it.title.isEmpty() ? AppData.hostOf(it.url) : it.title) + "\n" + AppData.hostOf(it.url);
        }
        AlertDialog.Builder b = new AlertDialog.Builder(this)
                .setTitle(title)
                .setItems(labels, (d, i) -> {
                    String u = items.get(i).url;
                    if (u.startsWith("http://") || u.startsWith("https://")) navigateActive(u);
                });
        if (!isBookmarks) {
            b.setNeutralButton(tr("clear_hist"), (d, w) -> { items.clear(); prefs.save(); toast(tr("cleared")); });
        }
        b.setPositiveButton(tr("cancel"), null).show();
    }

    private void showTranslateDialog() {
        final Tab t = activeTab();
        if (t == null || AppData.HOME_URL.equals(t.url) || !t.url.startsWith("http")) return;
        String[] names = new String[AppData.TRANSLATE_LANGS.length];
        for (int i = 0; i < names.length; i++) names[i] = AppData.TRANSLATE_LANGS[i][1];
        new AlertDialog.Builder(this)
                .setTitle(tr("translate"))
                .setItems(names, (d, i) -> {
                    String code = AppData.TRANSLATE_LANGS[i][0];
                    String tu = "https://translate.google.com/translate?sl=auto&tl=" + code + "&u=" + Uri.encode(t.url);
                    navigateActive(tu);
                })
                .show();
    }

    private void showConsoleDialog() {
        final Tab t = activeTab();
        if (t == null) return;
        LinearLayout box = new LinearLayout(this);
        box.setOrientation(LinearLayout.VERTICAL);
        int p = UiKit.dp(this, 12);
        box.setPadding(p, p, p, p);

        TextView out = new TextView(this);
        out.setTypeface(Typeface.MONOSPACE);
        out.setTextSize(TypedValue.COMPLEX_UNIT_SP, 11.5f);
        StringBuilder sb = new StringBuilder();
        if (t.logs.isEmpty()) sb.append("// Console empty\n");
        else for (String l : t.logs) sb.append(l).append('\n');
        out.setText(sb.toString());
        ScrollView sv = new ScrollView(this);
        sv.addView(out);
        box.addView(sv, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, UiKit.dp(this, 220)));

        EditText jsIn = new EditText(this);
        jsIn.setHint("document.title");
        jsIn.setTypeface(Typeface.MONOSPACE);
        jsIn.setTextSize(TypedValue.COMPLEX_UNIT_SP, 13);
        box.addView(jsIn);

        new AlertDialog.Builder(this)
                .setTitle(tr("console"))
                .setView(box)
                .setPositiveButton(tr("run_js"), (d, w) -> {
                    String code = jsIn.getText().toString();
                    if (!code.isEmpty()) {
                        t.web.evaluateJavascript(code, res -> {
                            t.logs.add("> " + code + "\n< " + res);
                            toast(String.valueOf(res));
                        });
                    }
                })
                .setNegativeButton(tr("cancel"), null)
                .show();
    }

    private void showAddPinDialog() {
        LinearLayout box = new LinearLayout(this);
        box.setOrientation(LinearLayout.VERTICAL);
        int p = UiKit.dp(this, 16);
        box.setPadding(p, p, p, p);
        EditText titleIn = new EditText(this);
        titleIn.setHint("Название");
        EditText urlIn = new EditText(this);
        urlIn.setHint("https://example.com");
        urlIn.setInputType(InputType.TYPE_TEXT_VARIATION_URI);
        box.addView(titleIn);
        box.addView(urlIn);
        new AlertDialog.Builder(this)
                .setTitle(tr("add_pin"))
                .setView(box)
                .setPositiveButton(tr("save"), (d, w) -> {
                    String u = AppData.resolveInput(urlIn.getText().toString(), prefs.engineIndex);
                    if (u != null && !AppData.HOME_URL.equals(u)) {
                        String nm = titleIn.getText().toString().trim();
                        prefs.pins.add(new AppData.LinkItem(nm.isEmpty() ? AppData.hostOf(u) : nm, u, System.currentTimeMillis()));
                        prefs.save();
                        Tab t = activeTab();
                        if (t != null && AppData.HOME_URL.equals(t.url)) loadStartPage(t);
                    }
                })
                .setNegativeButton(tr("cancel"), null)
                .show();
    }

    private void showSettingsDialog() {
        LinearLayout box = new LinearLayout(this);
        box.setOrientation(LinearLayout.VERTICAL);
        int p = UiKit.dp(this, 16);
        box.setPadding(p, p, p, p);

        // Theme picker
        Button btnTheme = new Button(this);
        btnTheme.setAllCaps(false);
        String[] themeNames = { tr("theme_sys"), tr("theme_light"), tr("theme_dark") };
        btnTheme.setText(tr("theme") + ": " + themeNames[prefs.themeMode]);
        btnTheme.setOnClickListener(v -> new AlertDialog.Builder(this)
                .setTitle(tr("theme"))
                .setItems(themeNames, (d, i) -> {
                    prefs.themeMode = i; prefs.save(); applyTheme();
                    btnTheme.setText(tr("theme") + ": " + themeNames[i]);
                }).show());
        box.addView(btnTheme);

        // Accent picker
        Button btnAccent = new Button(this);
        btnAccent.setAllCaps(false);
        btnAccent.setText(tr("accent") + ": " + AppData.ACCENT_NAMES[prefs.accentIndex]);
        btnAccent.setOnClickListener(v -> new AlertDialog.Builder(this)
                .setTitle(tr("accent"))
                .setItems(AppData.ACCENT_NAMES, (d, i) -> {
                    prefs.accentIndex = i; prefs.save(); applyTheme();
                    btnAccent.setText(tr("accent") + ": " + AppData.ACCENT_NAMES[i]);
                }).show());
        box.addView(btnAccent);

        // Search engine picker
        Button btnEng = new Button(this);
        btnEng.setAllCaps(false);
        btnEng.setText(tr("engine") + ": " + AppData.ENGINE_NAMES[prefs.engineIndex]);
        btnEng.setOnClickListener(v -> new AlertDialog.Builder(this)
                .setTitle(tr("engine"))
                .setItems(AppData.ENGINE_NAMES, (d, i) -> {
                    prefs.engineIndex = i; prefs.save();
                    btnEng.setText(tr("engine") + ": " + AppData.ENGINE_NAMES[i]);
                }).show());
        box.addView(btnEng);

        // Language picker
        Button btnLang = new Button(this);
        btnLang.setAllCaps(false);
        btnLang.setText(tr("language") + ": " + prefs.lang.toUpperCase(Locale.ROOT));
        btnLang.setOnClickListener(v -> new AlertDialog.Builder(this)
                .setTitle(tr("language"))
                .setItems(AppData.LANG_NAMES, (d, i) -> {
                    prefs.lang = AppData.LANG_CODES[i]; prefs.save(); applyTheme();
                    btnLang.setText(tr("language") + ": " + prefs.lang.toUpperCase(Locale.ROOT));
                }).show());
        box.addView(btnLang);

        // Wallpaper picker
        Button btnWall = new Button(this);
        btnWall.setAllCaps(false);
        btnWall.setTypeface(UiKit.fontMedium(this));
        String[] wallNames = { tr("wall_valley"), tr("wall_yellow"), tr("wall_dark"), tr("wall_custom"), "Сумерки", "Север" };
        btnWall.setText(tr("wallpaper") + ": " + wallNames[prefs.wallpaperMode]);
        btnWall.setOnClickListener(v -> new AlertDialog.Builder(this)
                .setTitle(tr("wallpaper"))
                .setItems(wallNames, (d, i) -> {
                    if (i == 3) {
                        pickWallpaperImage();
                    } else {
                        prefs.wallpaperMode = i;
                        prefs.save();
                        refreshStartPages();
                        btnWall.setText(tr("wallpaper") + ": " + wallNames[i]);
                    }
                }).show());
        box.addView(btnWall);

        // Wallpaper dim level
        Button btnDim = new Button(this);
        btnDim.setAllCaps(false);
        btnDim.setTypeface(UiKit.fontMedium(this));
        int[] dims = { 0, 20, 34, 50, 65 };
        btnDim.setText(tr("wall_dim") + ": " + prefs.wallpaperDim + "%");
        btnDim.setOnClickListener(v -> {
            String[] labels = { "0%", "20%", "34%", "50%", "65%" };
            new AlertDialog.Builder(this)
                    .setTitle(tr("wall_dim"))
                    .setItems(labels, (d, i) -> {
                        prefs.wallpaperDim = dims[i];
                        prefs.save();
                        refreshStartPages();
                        btnDim.setText(tr("wall_dim") + ": " + prefs.wallpaperDim + "%");
                    }).show();
        });
        box.addView(btnDim);

        // Switches
        box.addView(makeSwitch(tr("suggestions_live"), prefs.liveSuggestions, ch -> {
            prefs.liveSuggestions = ch; prefs.save();
        }));
        box.addView(makeSwitch(tr("bar_pos") + " (" + tr("bar_bottom") + ")", prefs.barBottom, ch -> {
            prefs.barBottom = ch; prefs.save(); layoutChrome(); rebuildTabStrip();
        }));
        box.addView(makeSwitch(tr("restore_tabs"), prefs.restoreTabs, ch -> {
            prefs.restoreTabs = ch; prefs.save();
        }));
        box.addView(makeSwitch(tr("adblock"), prefs.adBlock, ch -> {
            prefs.adBlock = ch; prefs.save();
        }));
        box.addView(makeSwitch(tr("cookie_hider"), prefs.cookieHider, ch -> {
            prefs.cookieHider = ch; prefs.save();
        }));
        box.addView(makeSwitch(tr("dark_reader"), prefs.darkReader, ch -> {
            prefs.darkReader = ch; prefs.save();
        }));

        Button btnClear = new Button(this);
        btnClear.setAllCaps(false);
        btnClear.setText(tr("clear_data"));
        btnClear.setOnClickListener(v -> {
            CookieManager.getInstance().removeAllCookies(null);
            CookieManager.getInstance().flush();
            WebStorage.getInstance().deleteAllData();
            for (Tab tb : tabs) tb.web.clearCache(true);
            toast(tr("cleared"));
        });
        box.addView(btnClear);

        Button btnUpd = new Button(this);
        btnUpd.setAllCaps(false);
        btnUpd.setText(tr("check_update") + " (v" + AppData.APP_VERSION + ")");
        btnUpd.setOnClickListener(v -> checkForUpdates(true));
        box.addView(btnUpd);

        TextView about = new TextView(this);
        about.setPadding(0, UiKit.dp(this, 10), 0, 0);
        about.setTextSize(TypedValue.COMPLEX_UNIT_SP, 12);
        about.setAlpha(0.75f);
        about.setText("StenBrowser v" + AppData.APP_VERSION + " (Android)\n" + AppData.GITHUB_URL + "\n" + AppData.SUPPORT_EMAIL);
        about.setTypeface(UiKit.fontRegular(this));
        btnTheme.setTypeface(UiKit.fontMedium(this));
        btnAccent.setTypeface(UiKit.fontMedium(this));
        btnEng.setTypeface(UiKit.fontMedium(this));
        btnLang.setTypeface(UiKit.fontMedium(this));
        btnClear.setTypeface(UiKit.fontMedium(this));
        btnUpd.setTypeface(UiKit.fontMedium(this));
        box.addView(about);

        new AlertDialog.Builder(this)
                .setTitle(tr("settings"))
                .setView(wrapScroll(box))
                .setPositiveButton(tr("ok"), null)
                .show();
    }

    private Switch makeSwitch(String label, boolean value, OnCheck cb) {
        Switch sw = new Switch(this);
        sw.setText(label);
        sw.setTypeface(UiKit.fontRegular(this));
        sw.setChecked(value);
        sw.setPadding(0, UiKit.dp(this, 8), 0, UiKit.dp(this, 8));
        sw.setOnCheckedChangeListener((v, checked) -> cb.on(checked));
        return sw;
    }

    private interface OnCheck { void on(boolean checked); }

    private ScrollView wrapScroll(View child) {
        ScrollView sv = new ScrollView(this);
        sv.addView(child);
        return sv;
    }

    /* ================= UPDATE CHECK ================= */
    static boolean isNewerVersion(String remote) {
        if (!remote.matches("[0-9]{1,8}(\\.[0-9]{1,8}){1,3}")) return false;
        String[] installed=AppData.APP_VERSION.split("\\."), available=remote.split("\\.");
        for(int i=0;i<Math.max(installed.length,available.length);i++) {
            int a=i<installed.length?Integer.parseInt(installed[i]):0;
            int b=i<available.length?Integer.parseInt(available[i]):0;
            if(a!=b)return b>a;
        }
        return false;
    }

    private void checkForUpdates(final boolean manual) {
        new Thread(() -> {
            HttpURLConnection conn = null;
            try {
                conn = (HttpURLConnection) new URL(AppData.UPDATE_VERSION_URL).openConnection();
                conn.setConnectTimeout(4500);
                conn.setReadTimeout(4500);
                if (conn.getResponseCode() == 200) {
                    BufferedReader br = new BufferedReader(new InputStreamReader(conn.getInputStream()));
                    String remote = br.readLine();
                    br.close();
                    if (remote != null) {
                        remote = remote.trim().replaceFirst("^v", "");
                        if (isNewerVersion(remote)) {
                            final String ver = remote;
                            main.post(() -> {
                                updateText.setText(tr("update_avail") + ": v" + ver);
                                updateBar.setVisibility(View.VISIBLE);
                            });
                            return;
                        }
                    }
                }
                if (manual) main.post(() -> toast(tr("up_to_date") + " (v" + AppData.APP_VERSION + ")"));
            } catch (Exception ignored) {
                if (manual) main.post(() -> toast("Check failed"));
            } finally {
                if (conn != null) conn.disconnect();
            }
        }).start();
    }
}
