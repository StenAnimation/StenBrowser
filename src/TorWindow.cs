using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using static StenBrowser.UI;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;
using Vis=System.Windows.Visibility;

namespace StenBrowser {
 sealed class TorWindow : Window {
    readonly Browser owner;
    readonly Preferences prefs;
    readonly Grid root=new Grid(), contentHost=new Grid();
    readonly DispatcherTimer flashTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};
    TextBox address;
    Button back,forward,reload,identity,connect,max;
    TextBlock statusText;
    Border dot;
    string failure;
    readonly ScaleTransform progress=new ScaleTransform(0,1);
    string profileDir;
    int webProcessId;
    sealed class Tab {
        internal readonly Grid Host=new Grid();
        internal TextBox Query;
        internal Grid Home;
        internal WebView2 View;
        internal Border Header;
        internal TextBlock Label;
        internal string Url="",Draft="",Title="";
        internal Task Loading;
        internal int Request;
        internal string Pending;
    }
    readonly System.Collections.Generic.List<Tab> tabs=new System.Collections.Generic.List<Tab>();
    Tab active;
    StackPanel strip;
    CoreWebView2Environment environment;
    TextBox query=>active.Query;
    Grid home=>active.Home;
    WebView2 web=>active?.View;
    TorLauncher launcher;
    bool closed,ready;
    string status="";
    bool CanBrowse => ready && launcher?.Running==true && environment!=null;

    public TorWindow(Browser owner,Preferences prefs) {
        this.owner=owner;
        this.prefs=prefs;
        Title=Loc.T("tor_home_title");
        Owner=owner;FontFamily=UI.Font;Background=Paper;
        MinWidth=760;MinHeight=490;
        Width=Math.Min(1100,SystemParameters.WorkArea.Width);
        Height=Math.Min(730,SystemParameters.WorkArea.Height);
        WindowStartupLocation=WindowStartupLocation.CenterOwner;
        UseLayoutRounding=true;
        // Like the main window, keep the native WebView2 host on an opaque HWND.
        WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=44,ResizeBorderThickness=new Thickness(6),
            GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false});
        root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(44)});
        root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(55)});
        root.RowDefinitions.Add(new RowDefinition());

        BuildChrome();
        StateChanged+=(s,e)=>UpdateFrame();
        Place(root,contentHost,0,2);
        Content=root;
        AddTab();
        flashTimer.Tick+=(s,e)=>{flashTimer.Stop();statusText.Text=status;};
        PreviewKeyDown+=Shortcut;
        Closed+=(s,e)=>{closed=true;flashTimer.Stop();EndSession();};
        Loaded+=(s,e)=>{query.Focus();ConnectIfAutomatic();};
    }

    void UpdateFrame() {
        bool zoom=WindowState==WindowState.Maximized;
        max.Content=Ico(zoom?"restore":"max",16,BarInk,1.5);
        root.Margin=new Thickness(zoom?Math.Max(7,SystemParameters.WindowNonClientFrameThickness.Left):0);
    }

    internal void BuildChrome() {
        if(closed)return;
        Icon=UI.AccentIcon();
        string input=address?.Text??"";
        for(int i=root.Children.Count-1;i>=0;i--)
            if(root.Children[i]!=contentHost)root.Children.RemoveAt(i);
        FontFamily=UI.Font;Background=Paper;
        statusText=Txt("",12.5,Ink,600);
        dot=Box(null,HintInk,8);
        var caption=Place(root,Columns(0,-1,0,0));
        caption.Background=BarBg;
        var brand=Place(caption,Row());
        brand.Margin=new Thickness(14,0,12,0);
        brand.Children.Add(Brand(24,true,!IsDark));
        var area=Place(caption,Columns(-1,40),1);
        area.Margin=new Thickness(0,0,32,0);
        area.HorizontalAlignment=H.Left;
        WindowChrome.SetIsHitTestVisibleInChrome(area,true);
        strip=Row();
        var scroll=Place(area,new ScrollViewer{Content=strip,HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,Focusable=false});
        scroll.PreviewMouseWheel+=(s,e)=>{scroll.ScrollToHorizontalOffset(scroll.HorizontalOffset-e.Delta);e.Handled=true;};
        Place(area,Btn(Ico("plus",19,BarInk,2),Loc.T("new_tab")+" · Ctrl+T",AddTab,32,32,16),1);
        foreach(var tab in tabs)BuildHeader(tab);
        if(active!=null)Reveal(active);
        var state=Place(caption,Columns(-1,0),2);
        state.VerticalAlignment=V.Center;
        WindowChrome.SetIsHitTestVisibleInChrome(state,true);
        dot.Width=dot.Height=8;dot.Margin=new Thickness(11,0,8,0);
        var info=Columns(0,-1);
        Place(info,dot);Place(info,statusText,1);
        statusText.Margin=new Thickness(0,0,12,0);
        statusText.MaxWidth=204;
        statusText.TextTrimming=TextTrimming.CharacterEllipsis;
        var badge=Place(state,Box(info,Surface,15));
        badge.Height=29;
        connect=Place(state,Pill(Loc.T("tor_connect"),()=>{if(failure=="tor_missing")Settings();else Connect();},true),1);
        connect.Height=29;connect.Margin=new Thickness(7,0,0,0);
        var sys=Place(caption,Row(),3);
        WindowChrome.SetIsHitTestVisibleInChrome(sys,true);
        sys.Children.Add(Btn(Ico("min",17,BarInk,1.5),Loc.T("minimize_win"),()=>WindowState=WindowState.Minimized,46,44,0));
        max=Btn(Ico("max",16,BarInk,1.5),Loc.T("maximize_win"),
            ()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized,46,44,0);
        sys.Children.Add(max);
        sys.Children.Add(Btn(Ico("close",19,BarInk,1.55),Loc.T("close_app"),Close,46,44,0,Clear,ColorOf("#F56F55")));
        var tools=Columns(36,36,36,36,-1,36,36);
        tools.Margin=new Thickness(8,0,10,0);
        back=Place(tools,Tool("left",Loc.T("back")+" · Alt+←",Back));
        forward=Place(tools,Tool("right",Loc.T("forward")+" · Alt+→",Forward),1);
        reload=Place(tools,Tool("reload",Loc.T("reload")+" · Ctrl+R",Reload),2);
        Place(tools,Tool("home",Loc.T("home")+" · Alt+Home",GoHome),3);
        var slot=Columns(40,-1,12);
        Place(slot,Ico("onion",20,Gray));
        address=Field(Loc.T("tor_search_hint"),out var host,14.5);
        Place(slot,host,1);
        var location=Place(tools,Box(slot,Surface,22),4);
        location.Margin=new Thickness(8,7,8,7);location.BorderThickness=new Thickness(1.2);location.BorderBrush=Quiet;
        identity=Place(tools,Tool("shield",Loc.T("tor_new_identity"),NewIdentity),5);
        Place(tools,Tool("tune",Loc.T("tor_configure"),Settings),6);
        address.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;NavigateRaw(address.Text);}};
        address.GotKeyboardFocus+=(s,e)=>{location.BorderBrush=Gold;address.SelectAll();};
        address.LostKeyboardFocus+=(s,e)=>location.BorderBrush=Quiet;
        address.PreviewMouseLeftButtonDown+=(s,e)=>{if(!address.IsKeyboardFocusWithin){e.Handled=true;address.Focus();}};
        Place(root,new Border{Background=Paper,BorderBrush=Quiet,BorderThickness=new Thickness(0,0,0,1),Child=tools},0,1);
        Place(root,new Border{Height=3,VerticalAlignment=V.Bottom,Background=Gold,RenderTransform=progress},0,1);
        address.Text=input;
        UpdateFrame();
        if(CanBrowse)SetStatus(Loc.T("tor_status_ready"),ColorOf("#2FA968"),Loc.T("tor_disclaimer"));
        else if(launcher!=null)SetStatus(string.Format(Loc.T("tor_status_connecting"),launcher.Percent),Gold);
        else UpdateConnectButton();
    }

    void Settings() {
        WindowState=WindowState.Minimized;
        owner.ShowTorSettings();
    }

    void BuildHeader(Tab tab) {
        var row=Columns(30,-1,30);
        Place(row,Ico("onion",16,BarInk));
        tab.Label=Place(row,Txt("",12.5,BarInk,600),1);
        tab.Label.TextTrimming=TextTrimming.CharacterEllipsis;
        Place(row,Btn(Ico("close",14,BarInk,2),Loc.T("close_tab")+" · Ctrl+W",()=>CloseTab(tab),23,23,12),2);
        var header=tab.Header=Box(row,Clear,11);
        header.Width=174;header.Height=33;header.Margin=new Thickness(0,1,4,0);
        header.BorderThickness=new Thickness(1);
        header.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;SelectTab(tab);};
        header.MouseDown+=(s,e)=>{if(e.ChangedButton==MouseButton.Middle){e.Handled=true;CloseTab(tab);}};
        header.MouseEnter+=(s,e)=>Paint(tab);
        header.MouseLeave+=(s,e)=>Paint(tab);
        strip.Children.Add(header);
        Paint(tab);
    }
    void Paint(Tab tab) {
        tab.Header.Background=tab==active?Quiet:tab.Header.IsMouseOver?new SolidColorBrush(Color.FromArgb(32,140,140,140)):Clear;
        tab.Header.BorderBrush=tab==active?Gold:Clear;
        tab.Label.Text=!string.IsNullOrWhiteSpace(tab.Title)?tab.Title:tab.Url.Length>0?tab.Url:Loc.T("tor_home_title");
        tab.Header.ToolTip=tab.Label.Text;
    }
    void Reveal(Tab tab) {
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{
            if(!closed && active==tab)tab.Header.BringIntoView();
        }));
    }
    void AddTab() {
        var tab=new Tab();
        tabs.Add(tab);contentHost.Children.Add(tab.Host);
        BuildHeader(tab);BuildHome(tab);SelectTab(tab);
        // Paint the tab before starting the native controller.
        Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>Warm(tab)));
    }
    async void Warm(Tab tab) {
        if(!CanBrowse || !tabs.Contains(tab) || tab.Loading!=null)return;
        try {await EnsureView(tab);}
        catch {if(tab.Loading?.IsFaulted==true)DisposeView(tab);}
    }
    void SelectTab(Tab tab) {
        if(active!=tab) {
            var old=active;
            active=tab;
            if(old!=null) {
                old.Draft=address.Text;
                old.Host.Visibility=Vis.Collapsed;
                Paint(old);
            }
            tab.Host.Visibility=Vis.Visible;
            address.Text=tab.Draft;
            Paint(tab);Reveal(tab);HistoryChanged();
        }
        if(home.Visibility==Vis.Visible)query.Focus();else web?.Focus();
    }
    void CloseTab(Tab tab) {
        int i=tabs.IndexOf(tab);
        if(i<0)return;
        if(tabs.Count==1){Close();return;}
        if(active==tab)SelectTab(tabs[i+1<tabs.Count?i+1:i-1]);
        tabs.Remove(tab);strip.Children.Remove(tab.Header);
        DisposeView(tab);contentHost.Children.Remove(tab.Host);
        Reveal(active);
    }
    void DisposeView(Tab tab) {
        tab.Request++;tab.Pending=null;
        var view=tab.View;
        tab.View=null;tab.Loading=null;
        if(view!=null){tab.Host.Children.Remove(view);view.Dispose();}
    }
    internal void RefreshHome() {
        if(!closed)foreach(var tab in tabs)BuildHome(tab);
    }
    void BuildHome(Tab tab) {
        string text=tab.Query?.Text??"";
        bool focus=tab.Query?.IsKeyboardFocusWithin==true;
        if(tab.Home!=null)tab.Host.Children.Remove(tab.Home);
        tab.Home=owner.BuildTorHome(raw=>{if(active==tab)NavigateRaw(raw);},out tab.Query);
        tab.Query.Text=text;
        tab.Home.Visibility=tab.View?.Visibility==Vis.Visible?Vis.Collapsed:Vis.Visible;
        tab.Host.Children.Insert(0,tab.Home);
        if(focus || (tab==active && IsActive && home.IsVisible && !address.IsKeyboardFocusWithin)){query.Focus();query.CaretIndex=text.Length;}
        if(tab.View?.CoreWebView2 is CoreWebView2 core) {
            core.Settings.IsScriptEnabled=prefs.TorScripts;
            core.Profile.PreferredColorScheme=IsDark?CoreWebView2PreferredColorScheme.Dark:CoreWebView2PreferredColorScheme.Light;
        }
    }

    void SetStatus(string text,Brush color,string details=null) {
        flashTimer.Stop();
        statusText.Text=status=text;
        statusText.ToolTip=details??text;
        dot.Background=color;
        connect.Visibility=launcher==null?Vis.Visible:Vis.Collapsed;
        identity.IsEnabled=CanBrowse;
        HistoryChanged();
    }

    void Flash(string text) {
        statusText.Text=text;
        flashTimer.Stop();flashTimer.Start();
        FadeIn(statusText,155,3);
    }

    void SetProgress(double value) {
        double previous=progress.ScaleX;
        progress.BeginAnimation(ScaleTransform.ScaleXProperty,null);
        progress.ScaleX=value;
        if(AnimationsEnabled && value>0)
            progress.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(previous,value,
                TimeSpan.FromMilliseconds(260)){EasingFunction=EaseOut,FillBehavior=FillBehavior.Stop});
    }

    internal void ConnectIfAutomatic() {
        if(launcher!=null)return;
        if(prefs.TorAutoStart)Connect();
        else if(failure=="tor_missing" && (string.IsNullOrWhiteSpace(prefs.TorExePath) || File.Exists(prefs.TorExePath)))ResetConnectionError();
    }
    async void Connect() {
        if(closed || launcher!=null)return;
        failure=null;
        var attempt=launcher=new TorLauncher();
        SetStatus(Loc.T("tor_status_starting"),Gold);
        SetProgress(.02);
        attempt.Progress+=pct=>Dispatcher.BeginInvoke(new Action(()=>{
            if(launcher!=attempt || ready || !attempt.Running)return;
            SetStatus(string.Format(Loc.T("tor_status_connecting"),pct),Gold);
            SetProgress(pct/100.0);
            if(pct>=100 && profileDir==null) _=InitWeb(attempt);
        }));
        attempt.Exited+=message=>Dispatcher.BeginInvoke(new Action(()=>{
            if(launcher==attempt)Fail(message);
        }));
        string dataDir=Path.Combine(Boot.Root,"Tor-"+Guid.NewGuid().ToString("N"));
        string configured=prefs.TorExePath,exe;
        try {exe=await Task.Run(()=>TorLauncher.FindTorExe(configured));}
        catch(Exception ex){if(launcher==attempt)Fail(ex.Message);return;}
        if(launcher!=attempt)return;
        var bridges=prefs.TorBridges;
        if(prefs.TorLocalBridges && string.IsNullOrWhiteSpace(bridges))bridges=TorLauncher.LocalBridges();
        if(!attempt.TryStart(exe,bridges,prefs.TorSocksPort,prefs.TorControlPort,dataDir,out var error))
            Fail(error);
    }
    void Fail(string error) {
        EndSession();
        if(closed)return;
        home.Visibility=Vis.Visible;
        address.Clear();
        failure=error==Loc.T("tor_not_found")?"tor_missing":"tor_failed";
        UpdateConnectButton(error);
        SetProgress(0);
    }

    internal void ResetConnectionError() {
        if(launcher!=null || closed)return;
        failure=null;
        UpdateConnectButton();
    }

    void UpdateConnectButton(string details=null) {
        var label=Loc.T(failure==null?"tor_connect":failure=="tor_missing"?"tor_configure":"retry");
        connect.Content=Txt(label,13,AccentInk,600);
        connect.ToolTip=label;
        System.Windows.Automation.AutomationProperties.SetName(connect,label);
        SetStatus(Loc.T(failure??"tor_status_idle"),failure==null?HintInk:Danger,details);
    }

    void EndSession() {
        ready=false;
        var old=launcher;launcher=null;
        string profile=profileDir;profileDir=null;
        environment=null;
        foreach(var tab in tabs) {
            DisposeView(tab);
            tab.Title=tab.Url=tab.Draft="";
            tab.Home.Visibility=Vis.Visible;
            Paint(tab);
        }
        old?.Stop();
        RemoveSessionFolder(old?.DataDir);
        if(profile!=null) {
            int pid=webProcessId;webProcessId=0;
            // Keep the cleanup worker alive on application exit, without waiting
            // for the WebView2 child process on the WPF dispatcher.
            new System.Threading.Thread(()=>{
                if(pid!=0) {
                    try {using(var process=System.Diagnostics.Process.GetProcessById(pid))process.WaitForExit(15000);}
                    catch(ArgumentException) {} catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception) {}
                }
                for(int i=0;i<6 && Directory.Exists(profile);i++) {
                    RemoveSessionFolder(profile);
                    if(Directory.Exists(profile))System.Threading.Thread.Sleep(250);
                }
            }).Start();
        }
    }

    static void RemoveSessionFolder(string folder) {
        if(string.IsNullOrEmpty(folder))return;
        try {if(Directory.Exists(folder))Directory.Delete(folder,true);}
        catch(IOException) {} catch(UnauthorizedAccessException) {}
    }

    async Task InitWeb(TorLauncher attempt) {
        try {
            var options=new CoreWebView2EnvironmentOptions {
                Language=Loc.CultureFor(prefs.Language),
                AdditionalBrowserArguments="--proxy-server=socks5://127.0.0.1:"+attempt.Socks+
                    " --proxy-bypass-list=<-loopback> --force-webrtc-ip-handling-policy=disable_non_proxied_udp --disable-background-networking"
            };
            var folder=profileDir=Path.Combine(Boot.Root,"TorProfile-"+Guid.NewGuid().ToString("N"));
            var env=await CoreWebView2Environment.CreateAsync(null,folder,options);
            // Each attempt has its own folder, even when restarting immediately.
            if(launcher!=attempt){RemoveSessionFolder(folder);return;}
            environment=env;
            await EnsureView(active);
            if(launcher!=attempt || !attempt.Running)return;
            ready=true;
            SetProgress(0);
            SetStatus(Loc.T("tor_status_ready"),ColorOf("#2FA968"),Loc.T("tor_disclaimer"));
            FadeIn(statusText,210,4);
            foreach(var tab in tabs.ToArray()) {
                if(tab.Pending!=null)StartNavigation(tab);
                else if(tab==active)Warm(tab);
            }
        } catch(Exception ex) {
            if(launcher==attempt)Fail(ex.GetBaseException().Message);
        }
    }

    Task EnsureView(Tab tab)=>tab.Loading??(tab.Loading=CreateView(tab,launcher,environment));
    async Task CreateView(Tab tab,TorLauncher attempt,CoreWebView2Environment env) {
        var view=tab.View=new WebView2{Visibility=Vis.Hidden,DefaultBackgroundColor=IsDark?
            System.Drawing.Color.FromArgb(23,24,21):System.Drawing.Color.White};
        tab.Host.Children.Add(view);
        var ctrl=env.CreateCoreWebView2ControllerOptions();
        ctrl.IsInPrivateModeEnabled=true;ctrl.ProfileName="Tor";
        try {await view.EnsureCoreWebView2Async(env,ctrl);}
        catch when(tab.View!=view){return;}
        if(launcher!=attempt || !attempt.Running || tab.View!=view)return;
        var core=view.CoreWebView2;
        webProcessId=(int)core.BrowserProcessId;
        core.ProcessFailed+=(s,e)=>{
            if(e.ProcessFailedKind==CoreWebView2ProcessFailedKind.BrowserProcessExited)
                Dispatcher.BeginInvoke(new Action(()=>{if(launcher==attempt)Fail(Loc.T("tor_failed"));}));
        };
        core.Settings.IsWebMessageEnabled=false;
        core.Settings.AreHostObjectsAllowed=false;
        core.Settings.IsScriptEnabled=prefs.TorScripts;
        core.Profile.PreferredColorScheme=IsDark?CoreWebView2PreferredColorScheme.Dark:CoreWebView2PreferredColorScheme.Light;
        core.Settings.IsGeneralAutofillEnabled=false;
        core.Settings.IsPasswordAutosaveEnabled=false;
        core.Settings.AreDevToolsEnabled=false;
        core.NavigationStarting+=(s,e)=>{
            if(view!=tab.View || !CanBrowse || (e.Uri!="about:blank" && Addresses.Web(e.Uri)==null))e.Cancel=true;
        };
        core.SourceChanged+=(s,e)=>{
            if(view!=tab.View)return;
            bool blank=core.Source=="about:blank";
            tab.Url=tab.Draft=blank?"":core.Source;
            tab.Title="";
            view.Visibility=blank?Vis.Hidden:Vis.Visible;
            tab.Home.Visibility=blank?Vis.Visible:Vis.Collapsed;
            tab.Query.Clear();Paint(tab);
            if(tab!=active)return;
            address.Text=tab.Url;
            if(blank)query.Focus();else view.Focus();
            HistoryChanged();
        };
        core.DocumentTitleChanged+=(s,e)=>{
            if(tab.View==view && tab.Url.Length>0){tab.Title=core.DocumentTitle;Paint(tab);}
        };
        core.HistoryChanged+=(s,e)=>{if(view==web)HistoryChanged();};
        core.NewWindowRequested+=(s,e)=>{
            e.Handled=true;
            var url=e.Uri;
            if((prefs.TorBlockPopups && !e.IsUserInitiated) || Addresses.Web(url)==null)return;
            Dispatcher.BeginInvoke(new Action(()=>{
                if(tab.View==view && CanBrowse){AddTab();NavigateRaw(url);}
            }));
        };
        core.DownloadStarting+=(s,e)=>{
            if(view!=tab.View || !CanBrowse || prefs.TorBlockDownloads) {
                e.Cancel=true;e.Handled=true;
                if(view==tab.View)Flash(Loc.T("tor_blocked"));
            }
        };
    }

    void NavigateRaw(string raw) {
        if(!CanBrowse && launcher==null) {Flash(Loc.T("tor_connect_first"));return;}
        string url=Addresses.ResolveTor(raw,prefs.TorEngine);
        if(url==null){Flash(Loc.T("pin_url_err"));return;}
        var tab=active;
        tab.Request++;
        tab.Pending=tab.Draft=address.Text=url;
        tab.Title="… "+new Uri(url).Host;
        Paint(tab);
        if(CanBrowse)StartNavigation(tab);
    }
    async void StartNavigation(Tab tab) {
        int request=tab.Request;
        var url=tab.Pending;tab.Pending=null;
        try {
            await EnsureView(tab);
            if(request==tab.Request && CanBrowse)tab.View.CoreWebView2.Navigate(url);
        } catch(Exception ex){
            if(request!=tab.Request)return;
            if(tab.Loading?.IsFaulted==true)DisposeView(tab);
            Flash(ex.GetBaseException().Message);
        }
    }
    void HistoryChanged() {
        back.IsEnabled=CanBrowse && web?.CoreWebView2?.CanGoBack==true;
        forward.IsEnabled=CanBrowse && web?.CoreWebView2?.CanGoForward==true;
        reload.IsEnabled=CanBrowse && web?.Visibility==Vis.Visible;
    }
    void Back() {if(CanBrowse && back.IsEnabled)web.CoreWebView2.GoBack();}
    void Forward() {if(CanBrowse && forward.IsEnabled)web.CoreWebView2.GoForward();}
    void Reload() {if(CanBrowse && reload.IsEnabled)web.CoreWebView2.Reload();}
    void GoHome() {
        active.Request++;active.Pending=null;
        active.Title="";Paint(active);
        web?.CoreWebView2?.Stop();
        if(CanBrowse && web?.Visibility==Vis.Visible)web.CoreWebView2.Navigate("about:blank");
        else {address.Clear();query.Focus();}
    }
    async void NewIdentity() {
        if(!CanBrowse)return;
        var session=launcher;
        identity.IsEnabled=false;
        try {
            bool ok=await Task.Run(session.NewIdentity);
            if(!CanBrowse || launcher!=session)return;
            if(!ok){Flash(Loc.T("tor_identity_fail"));return;}
            var kinds=CoreWebView2BrowsingDataKinds.Cookies|CoreWebView2BrowsingDataKinds.DiskCache|CoreWebView2BrowsingDataKinds.AllDomStorage;
            // All controllers in this window use the same InPrivate profile.
            var source=tabs.Find(tab=>tab.View?.CoreWebView2!=null);
            if(source!=null)await source.View.CoreWebView2.Profile.ClearBrowsingDataAsync(kinds);
            if(!CanBrowse || launcher!=session)return;
            Flash(Loc.T("tor_identity_done"));
            foreach(var tab in tabs)if(tab.View?.Visibility==Vis.Visible)tab.View.CoreWebView2.Reload();
        } catch(Exception) {
            if(launcher==session)Flash(Loc.T("tor_identity_fail"));
        } finally {if(launcher==session)identity.IsEnabled=CanBrowse;}
    }
    void Shortcut(object sender,KeyEventArgs e) {
        var mod=Keyboard.Modifiers;Key key=e.Key==Key.System?e.SystemKey:e.Key;
        Action action=null;
        if(mod==ModifierKeys.Control) {
            if(key==Key.L || key==Key.K)action=()=>{address.Focus();address.SelectAll();};
            if(key==Key.T)action=AddTab;
            if(key==Key.W)action=()=>CloseTab(active);
            if(key==Key.Tab)action=()=>SelectTab(tabs[(tabs.IndexOf(active)+1)%tabs.Count]);
            if(key>=Key.D1 && key<=Key.D9 && (key==Key.D9 || key-Key.D1<tabs.Count))
                action=()=>SelectTab(tabs[key==Key.D9?tabs.Count-1:key-Key.D1]);
            if(key==Key.R)action=Reload;
            if(key==Key.OemComma)action=Settings;
        } else if(mod==(ModifierKeys.Control|ModifierKeys.Shift) && key==Key.Tab) {
            action=()=>SelectTab(tabs[(tabs.IndexOf(active)+tabs.Count-1)%tabs.Count]);
        } else if(mod==ModifierKeys.Alt) {
            if(key==Key.Left)action=Back;
            if(key==Key.Right)action=Forward;
            if(key==Key.Home)action=GoHome;
        } else if(mod==ModifierKeys.None) {
            if(key==Key.F5)action=Reload;
            if(key==Key.Escape)action=()=>{
                if(address.IsKeyboardFocusWithin) {
                    if(home.IsVisible)query.Focus();else web?.Focus();
                } else {active.Request++;active.Pending=null;active.Title=web?.CoreWebView2?.DocumentTitle??"";Paint(active);web?.CoreWebView2?.Stop();}
            };
        }
        if(action!=null){e.Handled=true;action();}
    }
 }
}
