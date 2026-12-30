package ru.stenanimation.stenbrowser;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.*;
import android.graphics.Color;
import android.graphics.drawable.GradientDrawable;
import android.net.Uri;
import android.os.*;
import android.view.*;
import android.view.inputmethod.EditorInfo;
import android.webkit.*;
import android.widget.*;
import androidx.webkit.ProxyConfig;
import androidx.webkit.ProxyController;
import androidx.webkit.WebViewFeature;
import org.torproject.jni.TorService;
import java.util.ArrayList;
import java.util.Locale;
import java.util.concurrent.Executors;
import java.util.concurrent.ScheduledExecutorService;
import java.util.concurrent.TimeUnit;

/** Dedicated :tor process. No normal WebView, history, suggestion or JavaScript bridge here. */
public final class TorActivity extends Activity implements ServiceConnection {
    private static final int GOLD=0xffffcf36, BG=0xff17171e, PANEL=0xff302d40;
    private static boolean directorySet;
    private final ScheduledExecutorService worker=Executors.newSingleThreadScheduledExecutor();
    private final ArrayList<Page> pages=new ArrayList<>();
    private volatile TorService service;
    private volatile boolean closed;
    private boolean bound,ready,installing;
    private int engine,port;
    private IPtProxy.Controller transport;
    private int waiting;
    private volatile boolean usingBridges;
    private volatile boolean bridgeFailed;
    private volatile boolean retryWithBridges;
    private boolean scripts;
    private SharedPreferences prefs;
    private LinearLayout strip;
    private HorizontalScrollView scroll;
    private FrameLayout content;
    private EditText address;
    private TextView status;
    private Page current;

    private static final class Page {
        WebView view;
        LinearLayout chip;
        TextView label;
        String draft="",pending, title="StenBrowser Tor";
    }

    private int dp(int n){return UiKit.dp(this,n);}
    private LinearLayout row(){return new LinearLayout(this);}
    private LinearLayout.LayoutParams flex(){return new LinearLayout.LayoutParams(0,-1,1);}
    private TextView button(String name, Runnable action){
        TextView v=new TextView(this);
        v.setText(name);v.setTextColor(Color.WHITE);v.setTextSize(16);
        v.setGravity(Gravity.CENTER);v.setPadding(dp(10),0,dp(10),0);
        v.setOnClickListener(x->action.run());
        v.setBackgroundResource(android.R.drawable.list_selector_background);
        return v;
    }

    @Override protected void onCreate(Bundle state){
        super.onCreate(state);
        if(Build.VERSION.SDK_INT<29){unavailable("Для режима Tor нужен Android 10 или новее.");return;}
        if(!directorySet){WebView.setDataDirectorySuffix("sten_tor");directorySet=true;}
        if(!WebViewFeature.isFeatureSupported(WebViewFeature.PROXY_OVERRIDE)){
            unavailable("Обновите Android System WebView для подключения к Tor.");return;
        }
        prefs=getSharedPreferences("tor_options",MODE_PRIVATE);
        scripts=prefs.getBoolean("js",false);engine=prefs.getInt("engine",-1);
        getWindow().setStatusBarColor(BG);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);
        LinearLayout root=row();root.setOrientation(LinearLayout.VERTICAL);root.setBackgroundColor(BG);
        LinearLayout bar=row();strip=row();scroll=new HorizontalScrollView(this);
        scroll.addView(strip);bar.addView(scroll,flex());
        bar.addView(button("＋",this::add),dp(48),-1);
        bar.addView(button("⋮",this::options),dp(44),-1);
        root.addView(bar,-1,dp(50));
        LinearLayout controls=row();
        controls.addView(button("‹",this::back),dp(38),-1);
        controls.addView(button("⌂",()->home(current)),dp(42),-1);
        address=new EditText(this);address.setSingleLine();address.setTextSize(15);
        address.setTextColor(Color.WHITE);address.setHintTextColor(0xffbcb6cc);
        address.setHint("Поиск, сайт или .onion");
        address.setInputType(android.text.InputType.TYPE_CLASS_TEXT|android.text.InputType.TYPE_TEXT_VARIATION_URI|android.text.InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS);
        address.setImeOptions(EditorInfo.IME_ACTION_GO|EditorInfo.IME_FLAG_NO_PERSONALIZED_LEARNING);
        address.setSelectAllOnFocus(true);
        address.setOnEditorActionListener((v,id,e)->{if(id==EditorInfo.IME_ACTION_GO || (e!=null && e.getKeyCode()==KeyEvent.KEYCODE_ENTER && e.getAction()==KeyEvent.ACTION_DOWN)){submit();return true;}return false;});
        controls.addView(address,flex());controls.addView(button("➜",this::submit),dp(46),-1);
        root.addView(controls,-1,dp(50));
        status=button("Подключение к Tor…",this::options);status.setTextSize(13);status.setTextColor(GOLD);
        root.addView(status,-1,dp(34));
        content=new FrameLayout(this);root.addView(content,new LinearLayout.LayoutParams(-1,0,1));
        setContentView(root);add();
        clearData(()->{
            if(closed)return;
            bound=bindService(new Intent(this,TorService.class),this,BIND_AUTO_CREATE);
            if(!bound)unavailable("Не удалось запустить Tor.");
        });
    }

    private void unavailable(String message){
        if(closed || isFinishing())return;
        ready=false;
        new AlertDialog.Builder(this).setTitle("StenBrowser Tor").setMessage(message)
            .setCancelable(false).setPositiveButton("Закрыть",(d,i)->finish()).show();
    }

    // Public defaults from guardianproject/orbot-android, app/src/main/assets/builtin-bridges.json.
    // Run the transport only after a stalled direct connection or an explicit request.
    private void enableBridges(TorService tor) {
        retryWithBridges=false;
        try(java.io.BufferedReader input=new java.io.BufferedReader(new java.io.InputStreamReader(
                getAssets().open("bridges-obfs4.txt"),java.nio.charset.StandardCharsets.UTF_8))){
            IPtProxy.Controller pt=new IPtProxy.Controller(getDir("obfs4",MODE_PRIVATE).getAbsolutePath(),false,false,"ERROR",null);
            transport=pt;
            pt.start("obfs4","");
            ArrayList<String> conf=new ArrayList<>();
            conf.add("ClientTransportPlugin obfs4 socks5 127.0.0.1:"+pt.port("obfs4"));
            for(String line;(line=input.readLine())!=null;)if(line.startsWith("obfs4 "))conf.add("Bridge "+line);
            conf.add("UseBridges 1");
            tor.getTorControlConnection().setConf(conf);
            usingBridges=true;
            bridgeFailed=false;
        } catch(Exception ex) {
            bridgeFailed=true;
            if(transport!=null)transport.stop("obfs4");
        }
    }
    @Override public void onServiceConnected(ComponentName name, IBinder binder){
        service=((TorService.LocalBinder)binder).getService();
        worker.scheduleWithFixedDelay(()->{
            TorService tor=service;
            if(closed || tor==null || tor.getTorControlConnection()==null)return;
            String phase=tor.getInfo("status/bootstrap-phase");
            if(!usingBridges && phase!=null && !phase.contains("PROGRESS=100") &&
                (retryWithBridges || (!bridgeFailed && ++waiting==20 && prefs.getBoolean("autoBridge",true))))enableBridges(tor);
            int socks=tor.getSocksPort();
            runOnUiThread(()->{
                if(closed || isFinishing() || service!=tor)return;
                if(phase==null || socks<1 || (port!=0 && port!=socks)){
                    if(ready)unavailable("Связь с Tor прервана.");
                    return;
                }
                if(ready || installing)return;
                java.util.regex.Matcher match=java.util.regex.Pattern.compile("PROGRESS=(\\d+)").matcher(phase);
                if(!match.find())return;
                status.setText((usingBridges?"Tor · obfs4":bridgeFailed?"Ошибка мостов":"Подключение к Tor")+" · "+match.group(1)+"%");
                if(!"100".equals(match.group(1)))return;
                installing=true;port=socks;
                try {
                    ProxyConfig proxy=new ProxyConfig.Builder().addProxyRule("socks://127.0.0.1:"+socks)
                        .removeImplicitRules().build();
                    ProxyController.getInstance().setProxyOverride(proxy,getMainExecutor(),()->{
                        if(closed || isFinishing() || service!=tor)return;
                        ready=true;status.setText(usingBridges?"●  Tor подключён · obfs4":"●  Tor подключён");status.setTextColor(0xff83dab1);
                        for(Page p:pages)if(p.pending!=null)load(p);
                    });
                }catch(RuntimeException ex){unavailable("Не удалось настроить прокси Tor.");}
            });
        },0,1,TimeUnit.SECONDS);
    }
    @Override public void onServiceDisconnected(ComponentName name){service=null;unavailable("Служба Tor остановлена.");}

    private void add(){
        Page page=new Page();page.chip=row();
        page.label=button(page.title,()->select(page));page.label.setTextSize(13);
        page.label.setSingleLine();page.label.setEllipsize(android.text.TextUtils.TruncateAt.END);
        page.chip.addView(page.label,flex());page.chip.addView(button("×",()->close(page)),dp(40),-1);
        strip.addView(page.chip,dp(172),dp(46));pages.add(page);select(page);
    }
    private void select(Page page){
        if(current!=null){current.draft=address.getText().toString();current.chip.setBackgroundColor(BG);}
        current=page;page.chip.setBackgroundColor(PANEL);page.label.setTextColor(GOLD);
        scroll.post(()->scroll.smoothScrollTo(page.chip.getLeft(),0));
        address.setText(page.draft);content.removeAllViews();
        if(page.view!=null){content.addView(page.view);return;}
        LinearLayout start=row();start.setOrientation(LinearLayout.VERTICAL);start.setGravity(Gravity.CENTER);
        start.setBackground(new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{0xff151735,0xff543867,0xff272633}));
        TextView title=button("StenBrowser Tor",()->address.requestFocus());
        title.setTextSize(30);title.setTextColor(GOLD);start.addView(title);
        TextView search=button("Поиск или адрес .onion",()->{
            address.requestFocus();
            getSystemService(android.view.inputmethod.InputMethodManager.class).showSoftInput(address,0);
        });
        search.setBackgroundColor(PANEL);
        LinearLayout.LayoutParams box=new LinearLayout.LayoutParams(-1,dp(54));box.setMargins(dp(24),dp(26),dp(24),dp(20));
        start.addView(search,box);
        TextView hint=button("Полная анонимность",this::options);start.addView(hint);
        TextView warning=button("Tor не гарантирует анонимность",this::options);
        warning.setTextSize(12);warning.setTextColor(0xffd4cce9);start.addView(warning);
        content.addView(start);
    }
    private void destroy(Page p){
        if(p.view!=null){
            content.removeView(p.view);p.view.stopLoading();p.view.clearHistory();
            p.view.clearCache(true);p.view.destroy();p.view=null;
        }
    }
    private void home(Page p){
        destroy(p);p.pending=null;p.draft="";p.label.setText("StenBrowser Tor");
        current=null;select(p);
    }
    private void close(Page p){
        int at=pages.indexOf(p);
        pages.remove(p);strip.removeView(p.chip);destroy(p);
        if(pages.isEmpty()){finish();return;}
        if(p==current){current=null;select(pages.get(Math.min(at,pages.size()-1)));}
    }
    private void back(){if(current.view!=null && current.view.canGoBack())current.view.goBack();else if(current.view!=null)home(current);}
    @Override public void onBackPressed(){if(current==null || current.view==null)finish();else back();}

    private static boolean web(Uri u){
        return u!=null && ("http".equalsIgnoreCase(u.getScheme()) || "https".equalsIgnoreCase(u.getScheme())) && u.getHost()!=null;
    }
    private void submit(){
        String raw=address.getText().toString().trim();
        if(raw.isEmpty())return;
        String url=AppData.resolveInput(raw,Math.max(0,engine));
        if(raw.toLowerCase(Locale.ROOT).matches("[a-z0-9.-]+\\.onion([/?#]\\S*)?"))url="http://"+raw;
        else if(engine<0 && url!=null && url.startsWith(AppData.ENGINE_URLS[0].split("%s")[0]) && !raw.contains("://"))
            url="https://duckduckgogg42xjoc72x3sjasowoarfbgcmvfimaftt6twagswzczad.onion/?q="+Uri.encode(raw);
        if(url==null || !web(Uri.parse(url))){address.setError("Нужен адрес HTTP или HTTPS");return;}
        current.pending=url;current.draft=url;address.setText(url);
        current.label.setText("… "+Uri.parse(url).getHost());
        getSystemService(android.view.inputmethod.InputMethodManager.class).hideSoftInputFromWindow(address.getWindowToken(),0);
        if(ready)load(current);
    }
    private void load(Page page){
        if(!ready || page.pending==null)return;
        if(page.view==null){
            WebView v=page.view=new WebView(this);
            WebSettings settings=v.getSettings();
            settings.setAllowFileAccess(false);settings.setAllowContentAccess(false);
            settings.setCacheMode(WebSettings.LOAD_NO_CACHE);settings.setSaveFormData(false);
            settings.setJavaScriptEnabled(scripts);settings.setGeolocationEnabled(false);
            v.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO_EXCLUDE_DESCENDANTS);
            v.setDownloadListener((u,a,c,m,l)->Toast.makeText(this,"Загрузки Tor заблокированы",Toast.LENGTH_SHORT).show());
            v.setWebViewClient(new WebViewClient(){
                @Override public boolean shouldOverrideUrlLoading(WebView view,WebResourceRequest r){return !ready || !web(r.getUrl());}
                @Override public void onPageStarted(WebView view,String url,android.graphics.Bitmap icon){
                    if(page.view!=view)return;
                    page.draft=url;
                    if(page==current)address.setText(url);
                }
            });
            v.setWebChromeClient(new WebChromeClient(){
                @Override public void onReceivedTitle(WebView view,String title){
                    if(view==page.view)page.label.setText(title);
                }
            });
            if(page==current){content.removeAllViews();content.addView(v);}
        }
        page.view.loadUrl(page.pending);page.pending=null;
    }
    private void clearData(Runnable after){
        WebStorage.getInstance().deleteAllData();
        CookieManager.getInstance().removeAllCookies(ok->after.run());
    }
    @Override public boolean dispatchKeyShortcutEvent(KeyEvent e){
        if(current!=null && e.isCtrlPressed() && e.getAction()==KeyEvent.ACTION_DOWN){
            switch(e.getKeyCode()){
                case KeyEvent.KEYCODE_T:add();return true;
                case KeyEvent.KEYCODE_W:close(current);return true;
                case KeyEvent.KEYCODE_L:address.requestFocus();address.selectAll();return true;
                case KeyEvent.KEYCODE_TAB:select(pages.get((pages.indexOf(current)+pages.size()+(e.isShiftPressed()?-1:1))%pages.size()));return true;
            }
        }
        return super.dispatchKeyShortcutEvent(e);
    }
    private void options(){
        new AlertDialog.Builder(this).setTitle("StenBrowser Tor").setItems(new String[]{
            "Новая вкладка","Назад","Вперёд","Обновить","Поисковая система","JavaScript · "+(scripts?"вкл":"выкл"),
            "Новая цепочка и очистка cookie","Завершить сеанс",
            "Автоподбор мостов · "+(prefs.getBoolean("autoBridge",true)?"вкл":"выкл"),"Попробовать obfs4"},(d,i)->{
                WebView v=current.view;
                switch(i){
                    case 0:add();break;
                    case 1:back();break;
                    case 2:if(v!=null && v.canGoForward())v.goForward();break;
                    case 3:if(v!=null && ready)v.reload();break;
                    case 4:new AlertDialog.Builder(this).setSingleChoiceItems(new String[]{"DuckDuckGo .onion","Google","Яндекс","DuckDuckGo","Bing","Brave"},engine+1,(dlg,k)->{
                        engine=k-1;prefs.edit().putInt("engine",engine).apply();dlg.dismiss();
                    }).show();break;
                    case 5:scripts=!scripts;prefs.edit().putBoolean("js",scripts).apply();
                        for(Page p:pages)if(p.view!=null)p.view.getSettings().setJavaScriptEnabled(scripts);break;
                    case 6:if(ready)worker.execute(()->{
                        try{
                            service.getTorControlConnection().signal("NEWNYM");
                            runOnUiThread(()->{if(!closed)clearData(()->{if(ready)for(Page p:pages)if(p.view!=null)p.view.reload();});});
                        }catch(Exception ex){runOnUiThread(()->status.setText("Не удалось сменить цепочку"));}
                    });break;
                    case 7:finish();break;
                    case 8:prefs.edit().putBoolean("autoBridge",!prefs.getBoolean("autoBridge",true)).apply();
                        Toast.makeText(this,"Настройка для следующего подключения",Toast.LENGTH_SHORT).show();break;
                    case 9:if(!ready && !usingBridges)retryWithBridges=true;break;
                }
            }).show();
    }
    @Override protected void onDestroy(){
        closed=true;ready=false;
        worker.execute(()->{if(transport!=null)transport.stop("obfs4");});
        worker.shutdown();
        for(Page page:pages)destroy(page);
        if(prefs!=null)clearData(()->{});
        if(bound)unbindService(this);
        super.onDestroy();
    }
}
