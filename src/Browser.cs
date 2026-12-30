using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Shell;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Data;
using System.Windows.Threading;
using Microsoft.Win32;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using static StenBrowser.UI;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;
using Vis=System.Windows.Visibility;

namespace StenBrowser {
 [StructLayout(LayoutKind.Sequential)]
 struct WIN32_RECT { public int Left,Top,Right,Bottom; }

 static class DevToolsWin32 {
    public delegate bool EnumWindowsProc(IntPtr hwnd,IntPtr lParam);
    public const int GWL_STYLE=-16, GWL_EXSTYLE=-20;
    public const long WS_POPUP=0x80000000L, WS_CHILD=0x40000000L, WS_VISIBLE=0x10000000L,
        WS_CLIPSIBLINGS=0x04000000L, WS_CLIPCHILDREN=0x02000000L,
        WS_CAPTION=0x00C00000L, WS_THICKFRAME=0x00040000L, WS_SYSMENU=0x00080000L,
        WS_MINIMIZEBOX=0x00020000L, WS_MAXIMIZEBOX=0x00010000L;
    public const long WS_EX_DLGMODALFRAME=0x00000001L, WS_EX_WINDOWEDGE=0x00000100L,
        WS_EX_CLIENTEDGE=0x00000200L, WS_EX_STATICEDGE=0x00020000L,
        WS_EX_APPWINDOW=0x00040000L, WS_EX_TOOLWINDOW=0x00000080L;
    public const uint SWP_NOZORDER=0x0004, SWP_NOACTIVATE=0x0010, SWP_FRAMECHANGED=0x0020, SWP_SHOWWINDOW=0x0040;
    public const int SW_HIDE=0, SW_SHOW=5;
    public const uint WM_CLOSE=0x0010;

    [DllImport("user32.dll",SetLastError=true,CharSet=CharSet.Unicode)]
    public static extern IntPtr CreateWindowExW(uint exStyle,string className,string windowName,uint style,
        int x,int y,int width,int height,IntPtr parent,IntPtr menu,IntPtr instance,IntPtr param);
    [DllImport("user32.dll",SetLastError=true)]
    public static extern bool DestroyWindow(IntPtr hwnd);
    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumWindowsProc callback,IntPtr lParam);
    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint processId);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    public static extern int GetClassNameW(IntPtr hwnd,StringBuilder className,int maxCount);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    public static extern int GetWindowTextW(IntPtr hwnd,StringBuilder text,int maxCount);
    [DllImport("user32.dll")]
    public static extern bool IsWindow(IntPtr hwnd);
    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")]
    public static extern IntPtr SetParent(IntPtr child,IntPtr newParent);
    [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")]
    public static extern IntPtr GetWindowLongPtr(IntPtr hwnd,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")]
    public static extern IntPtr SetWindowLongPtr(IntPtr hwnd,int index,IntPtr newLong);
    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hwnd,out WIN32_RECT rect);
    [DllImport("user32.dll")]
    public static extern bool GetClientRect(IntPtr hwnd,out WIN32_RECT rect);
    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int cx,int cy,uint flags);
    [DllImport("user32.dll")]
    public static extern bool MoveWindow(IntPtr hwnd,int x,int y,int width,int height,bool repaint);
    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hwnd,int cmdShow);
    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")]
    public static extern bool PostMessageW(IntPtr hwnd,uint msg,IntPtr wParam,IntPtr lParam);
    [DllImport("user32.dll")]
    public static extern bool UpdateWindow(IntPtr hwnd);

    public static HashSet<IntPtr> SnapshotChromiumWindows(uint browserPid) {
        var found=new HashSet<IntPtr>();
        if(browserPid==0) return found;
        var sb=new StringBuilder(64);
        EnumWindows((hwnd,lParam)=>{
            GetWindowThreadProcessId(hwnd,out uint pid);
            if(pid!=browserPid) return true;
            sb.Clear();
            if(GetClassNameW(hwnd,sb,sb.Capacity)>0 && sb.ToString()=="Chrome_WidgetWin_1")
                found.Add(hwnd);
            return true;
        },IntPtr.Zero);
        return found;
    }

    public static IntPtr FindNewDevToolsWindow(uint browserPid,HashSet<IntPtr> excluded) {
        if(browserPid==0) return IntPtr.Zero;
        IntPtr best=IntPtr.Zero, fallback=IntPtr.Zero;
        var cls=new StringBuilder(64);
        var title=new StringBuilder(256);
        EnumWindows((hwnd,lParam)=>{
            if(excluded!=null && excluded.Contains(hwnd)) return true;
            GetWindowThreadProcessId(hwnd,out uint pid);
            if(pid!=browserPid) return true;
            cls.Clear();
            if(GetClassNameW(hwnd,cls,cls.Capacity)==0 || cls.ToString()!="Chrome_WidgetWin_1") return true;
            bool visible=IsWindowVisible(hwnd);
            title.Clear();
            GetWindowTextW(hwnd,title,title.Capacity);
            string t=title.ToString();
            if(t.IndexOf("DevTools",StringComparison.OrdinalIgnoreCase)>=0) {
                best=hwnd;return false;
            }
            if(visible && fallback==IntPtr.Zero) fallback=hwnd;
            return true;
        },IntPtr.Zero);
        return best!=IntPtr.Zero?best:fallback;
    }

    public static void CloseHwnd(IntPtr hwnd) {
        try { if(hwnd!=IntPtr.Zero && IsWindow(hwnd)) PostMessageW(hwnd,WM_CLOSE,IntPtr.Zero,IntPtr.Zero); } catch {}
    }
 }

 sealed class DevToolsHost : HwndHost {
    IntPtr container=IntPtr.Zero;
    IntPtr currentChild=IntPtr.Zero;
    public IntPtr ContainerHandle => container;
    public IntPtr ActiveChild => currentChild;

    protected override HandleRef BuildWindowCore(HandleRef hwndParent) {
        uint style=(uint)(DevToolsWin32.WS_CHILD|DevToolsWin32.WS_VISIBLE|DevToolsWin32.WS_CLIPCHILDREN|DevToolsWin32.WS_CLIPSIBLINGS);
        container=DevToolsWin32.CreateWindowExW(0,"STATIC","",style,0,0,100,100,hwndParent.Handle,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
        if(currentChild!=IntPtr.Zero && DevToolsWin32.IsWindow(currentChild)) {
            EmbedWindow(currentChild);
        }
        return new HandleRef(this,container);
    }

    protected override void DestroyWindowCore(HandleRef hwnd) {
        if(hwnd.Handle!=IntPtr.Zero) DevToolsWin32.DestroyWindow(hwnd.Handle);
        container=IntPtr.Zero;
    }

    protected override void OnWindowPositionChanged(Rect rcBoundingBox) {
        base.OnWindowPositionChanged(rcBoundingBox);
        Fit();
    }

    public void EmbedWindow(IntPtr child) {
        if(child==IntPtr.Zero || !DevToolsWin32.IsWindow(child)) return;
        if(currentChild!=IntPtr.Zero && currentChild!=child && DevToolsWin32.IsWindow(currentChild)) {
            DevToolsWin32.ShowWindow(currentChild,DevToolsWin32.SW_HIDE);
        }
        currentChild=child;
        if(container==IntPtr.Zero || !DevToolsWin32.IsWindow(container)) return;
        long style=DevToolsWin32.GetWindowLongPtr(child,DevToolsWin32.GWL_STYLE).ToInt64();
        style&=~(DevToolsWin32.WS_CAPTION|DevToolsWin32.WS_THICKFRAME|DevToolsWin32.WS_MINIMIZEBOX|
                 DevToolsWin32.WS_MAXIMIZEBOX|DevToolsWin32.WS_SYSMENU|DevToolsWin32.WS_POPUP);
        style|=DevToolsWin32.WS_CHILD|DevToolsWin32.WS_VISIBLE|DevToolsWin32.WS_CLIPSIBLINGS|DevToolsWin32.WS_CLIPCHILDREN;
        DevToolsWin32.SetWindowLongPtr(child,DevToolsWin32.GWL_STYLE,new IntPtr(style));

        long exStyle=DevToolsWin32.GetWindowLongPtr(child,DevToolsWin32.GWL_EXSTYLE).ToInt64();
        exStyle&=~(DevToolsWin32.WS_EX_APPWINDOW|DevToolsWin32.WS_EX_WINDOWEDGE|DevToolsWin32.WS_EX_CLIENTEDGE|
                   DevToolsWin32.WS_EX_DLGMODALFRAME|DevToolsWin32.WS_EX_STATICEDGE);
        exStyle|=DevToolsWin32.WS_EX_TOOLWINDOW;
        DevToolsWin32.SetWindowLongPtr(child,DevToolsWin32.GWL_EXSTYLE,new IntPtr(exStyle));

        DevToolsWin32.SetParent(child,container);
        DevToolsWin32.GetClientRect(container,out WIN32_RECT rc);
        int w=Math.Max(1,rc.Right-rc.Left), h=Math.Max(1,rc.Bottom-rc.Top);
        DevToolsWin32.SetWindowPos(child,IntPtr.Zero,0,0,w,h,
            DevToolsWin32.SWP_FRAMECHANGED|DevToolsWin32.SWP_NOZORDER|DevToolsWin32.SWP_NOACTIVATE|DevToolsWin32.SWP_SHOWWINDOW);
        DevToolsWin32.ShowWindow(child,DevToolsWin32.SW_SHOW);
        DevToolsWin32.UpdateWindow(child);
    }

    public void ParkWindow(IntPtr child) {
        if(child!=IntPtr.Zero && DevToolsWin32.IsWindow(child)) {
            DevToolsWin32.ShowWindow(child,DevToolsWin32.SW_HIDE);
        }
        if(currentChild==child) currentChild=IntPtr.Zero;
    }

    public void ClearActive() {
        if(currentChild!=IntPtr.Zero && DevToolsWin32.IsWindow(currentChild)) {
            DevToolsWin32.ShowWindow(currentChild,DevToolsWin32.SW_HIDE);
        }
        currentChild=IntPtr.Zero;
    }

    public void Fit() {
        if(container==IntPtr.Zero || currentChild==IntPtr.Zero) return;
        if(!DevToolsWin32.IsWindow(container) || !DevToolsWin32.IsWindow(currentChild)) return;
        DevToolsWin32.GetClientRect(container,out WIN32_RECT rc);
        int w=Math.Max(1,rc.Right-rc.Left), h=Math.Max(1,rc.Bottom-rc.Top);
        DevToolsWin32.MoveWindow(currentChild,0,0,w,h,true);
    }
 }

 sealed class Tab {
    public Browser Owner;
    public Grid Host=new Grid{Background=PageBg,ClipToBounds=true};
    public Grid Home;
    public WebView2 Web;
    public TextBox Query;
    public TextBlock Time,Date,Greeting;
    public string Url="",Title="Новая вкладка",Pending,BackFromHome;
    public bool Private,Busy,Muted,Audio,Closed,Closing,Animating,IsHome=true,IsSettings,Pinned,AllowLocal,Sleeping,Translated;
    public int SpaceId=0,FolderId=0;
    public long LastActive=DateTime.UtcNow.Ticks;
    public ImageSource Icon;
    public CoreWebView2 Core => Web?.CoreWebView2;
    public Border Header;
    public ContentControl Badge;
    public TextBlock Caption;
    public Button Close,Sound;
    public double Zoom=1;
    public IntPtr DevToolsHwnd=IntPtr.Zero;
    public long DevToolsOrigStyle, DevToolsOrigExStyle;
    public WIN32_RECT DevToolsOrigRect;
    public bool DevToolsDocked, DevToolsOpening;
 }
 sealed class TabTransfer {
    public string Url="",Title="Новая вкладка";
    public bool Private,Pinned,Muted,AllowLocal,IsHome=true,IsSettings;
    public double Zoom=1;
 }
 sealed class ClosedTab {
    public string Title,Url;
    public bool AllowLocal;
    public long When;
 }
 sealed class TabDragPayload {
    public Browser Source;
    public Tab Tab;
    public bool Dropped;
    public bool LeftSource;
 }

 partial class Browser : Window {
    [DllImport("dwmapi.dll",PreserveSig=true)]
    static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int attrValue,int attrSize);

    static readonly List<Browser> OpenWindows=new List<Browser>();
    static TabDragPayload activeDrag;
    static bool applyingTheme;

    readonly Preferences prefs;
    readonly List<Tab> tabs=new List<Tab>();
    readonly Stack<string> closed=new Stack<string>();
    readonly List<ClosedTab> closedList=new List<ClosedTab>();
    readonly Grid frame=new Grid(),pages=Columns(-1,0,0),body=Columns(-1,0,0);
    readonly DockPanel layout=new DockPanel();
    readonly Grid stripHost=new Grid();
    readonly StackPanel strip=Row();
    readonly Border dropMarker=new Border{Width=3,Background=Gold,CornerRadius=new CornerRadius(2),HorizontalAlignment=H.Left,VerticalAlignment=V.Stretch,Margin=new Thickness(0,8,0,4),Visibility=Vis.Collapsed,IsHitTestVisible=false};
    readonly Border loadingTrack=new Border{Height=2.5,Background=Clear,ClipToBounds=true,VerticalAlignment=V.Bottom,IsHitTestVisible=false,Visibility=Vis.Collapsed};
    readonly Border loadingBar=new Border{Width=180,Height=2.5,HorizontalAlignment=H.Left,CornerRadius=new CornerRadius(1.5),Background=Gold};
    readonly Border translateBar=Box(null,Paper);
    readonly Border updateBar=Box(null,Paper);
    readonly Border orderBar=Box(null,Paper);
    OrderSpacesWindow spacesWindow;
    TorWindow torWindow;
    readonly HashSet<int> expandedFolders=new HashSet<int>();
    TextBlock orderText;
    Button orderCleanBtn,orderDomainBtn;
    int orderDismissedFor=-1;
    string orderModalSpaceName="",orderModalEmoji="✨",orderModalColor="#3B8FF5";
    WrapPanel emojiPicker,colorPicker;
    TextBlock updateText;
    ProgressBar updateProgress;
    Button updateBtn;
    static readonly HttpClient UpdateClient=new HttpClient{Timeout=TimeSpan.FromSeconds(120)};
    static readonly Regex VersionPattern=new Regex(@"^\d+(\.\d+){1,3}(-[A-Za-z0-9.\-]+)?$");
    static string updateAvailableVersion;
    static bool updateDismissed, updateInstalling;
#if !QA
    static bool updateCheckedOnce;
#endif
    static double updatePercent;
    static string updateStatusText;
    readonly Border sideSplitterHost=new Border{Width=5,Background=Clear,Cursor=Cursors.SizeWE};
    readonly GridSplitter sideSplitter=new GridSplitter{HorizontalAlignment=H.Stretch,VerticalAlignment=V.Stretch,ResizeDirection=GridResizeDirection.Columns,ResizeBehavior=GridResizeBehavior.PreviousAndNext,Background=Clear,ShowsPreview=false};
    readonly ScrollViewer scroll=new ScrollViewer{HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};
    readonly DispatcherTimer saver=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(700)};
    readonly DispatcherTimer ticker=new DispatcherTimer{Interval=TimeSpan.FromSeconds(10)};
    readonly DispatcherTimer sleeper=new DispatcherTimer{Interval=TimeSpan.FromSeconds(60)};
    readonly DispatcherTimer devToolsWatch=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(400)};
    DevToolsHost devToolsHost;
    Border devToolsStatus;
    TextBlock devToolsStatusText;
    StackPanel devToolsStatusActions;
    readonly WindowChrome chrome=new WindowChrome{CaptionHeight=42,ResizeBorderThickness=new Thickness(6),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false};
    readonly Border sidebar=Box(null,Paper);
    readonly Border bookmarksBar=Box(null,Paper);
    readonly GridSplitter divider=new GridSplitter {HorizontalAlignment=H.Stretch,VerticalAlignment=V.Stretch,ResizeDirection=GridResizeDirection.Columns,ResizeBehavior=GridResizeBehavior.PreviousAndNext,Background=Gold,ShowsPreview=false};
    Tab current,left,right;
    Button back,forward,reload,homeBtn,fileBtn,star,split,max,bookmark,history,downloads,translateBtn,pluginsBtn;
    Border dlDot;
    ContentControl indicator;
    Border location;
    TextBox address;
    FrameworkElement top,nav;
    Task<CoreWebView2Environment> environment;
    bool closing,fullscreen,mediaScreen,typing,loadingAnimRunning,translateBarOpen,translatingPage;
    WindowState priorState;
    string screen="";
    TabTransfer initialTransfer;
    string[] initialArgs;

    public Browser() : this(null,null) {}
    internal Browser(TabTransfer initial,string[] launchArgs=null) {
        initialTransfer=initial;
        initialArgs=launchArgs;
        prefs=OpenWindows.Count>0?OpenWindows[0].prefs:Preferences.Load();
        MigrateVestigialSeedSpaces();
        ApplyPaletteFromPrefs();
        OpenWindows.Add(this);

        Title="StenBrowser";
        ApplyChromePalette();
        MinWidth=730;MinHeight=545;
        Width=Math.Max(MinWidth,Math.Min(prefs.Width,SystemParameters.WorkArea.Width));
        Height=Math.Max(MinHeight,Math.Min(prefs.Height,SystemParameters.WorkArea.Height));
        WindowStartupLocation=OpenWindows.Count>1?WindowStartupLocation.Manual:WindowStartupLocation.CenterScreen;
        if(OpenWindows.Count>1) {
            var prev=OpenWindows[OpenWindows.Count-2];
            Left=Math.Max(0,Math.Min(SystemParameters.WorkArea.Width-Width,prev.Left+34));
            Top=Math.Max(0,Math.Min(SystemParameters.WorkArea.Height-Height,prev.Top+34));
        }
        WindowChrome.SetWindowChrome(this,chrome);
        UseLayoutRounding=true;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        AllowDrop=true;
        frame.AllowDrop=true;
        frame.DragOver+=WindowDragOver;
        frame.Drop+=WindowDrop;

        loadingTrack.Child=loadingBar;
        Content=frame;frame.Children.Add(layout);
        stripHost.Children.Add(strip);
        stripHost.Children.Add(dropMarker);

        top=TopBar();nav=NavigationBar();
        DockPanel.SetDock(top,Dock.Top);layout.Children.Add(top);
        DockPanel.SetDock(orderBar,Dock.Top);layout.Children.Add(orderBar);
        DockPanel.SetDock(nav,Dock.Top);layout.Children.Add(nav);
        DockPanel.SetDock(updateBar,Dock.Top);layout.Children.Add(updateBar);
        DockPanel.SetDock(bookmarksBar,Dock.Top);layout.Children.Add(bookmarksBar);
        DockPanel.SetDock(translateBar,Dock.Top);layout.Children.Add(translateBar);
        layout.Children.Add(body);Place(body,pages,0);Place(pages,divider,1);

        updateBar.BorderBrush=NavBorder;updateBar.BorderThickness=new Thickness(0,0,0,1);
        updateBar.Visibility=Vis.Collapsed;
        BuildUpdateBar();
        orderBar.BorderThickness=new Thickness(0,0,0,1);
        orderBar.Visibility=Vis.Collapsed;
        BuildOrderBar();

        bookmarksBar.BorderThickness=new Thickness(0,0,0,1);
        bookmarksBar.Visibility=Vis.Collapsed;
        bookmarksBar.AllowDrop=true;
        bookmarksBar.DragOver+=BookmarksBarDragOver;
        bookmarksBar.Drop+=BookmarksBarDrop;
        BuildBookmarksBar();

        translateBar.BorderThickness=new Thickness(0,0,0,1);
        translateBar.Visibility=Vis.Collapsed;

        sideSplitter.Visibility=Vis.Collapsed;
        Place(body,sideSplitter,1);
        sidebar.Width=346;sidebar.Visibility=Vis.Collapsed;sidebar.BorderThickness=new Thickness(1,0,0,0);
        Place(body,sidebar,2);

        StateChanged+=(s,e)=>FitFrame();
        SizeChanged+=(s,e)=>{HideMatches();FitTabs();ResizeSidebar();};
        Deactivated+=(s,e)=>HideMatches();
        LocationChanged+=(s,e)=>HideMatches();
        strip.SizeChanged+=(s,e)=>{current?.Header?.BringIntoView();};
        PreviewKeyDown+=Shortcut;
        PreviewMouseDown+=(s,e)=>{
            if(e.ChangedButton==MouseButton.XButton1){Back();e.Handled=true;}
            if(e.ChangedButton==MouseButton.XButton2){Forward();e.Handled=true;}
        };
        SourceInitialized+=(s,e)=>ApplyDwmDarkMode();
        saver.Tick+=(s,e)=>{saver.Stop();Save();};
        UpdateClockInterval();
        ticker.Tick+=(s,e)=>UpdateClocks();ticker.Start();
        sleeper.Tick+=(s,e)=>SleepInactiveTabs();sleeper.Start();
        devToolsWatch.Tick+=(s,e)=>DevToolsWatchTick();
        Closing+=OnWindowClosing;
        Loaded+=(s,e)=>{
            FitFrame();
            ApplyDwmDarkMode();
            Tab openedFromArgs=null;
            if(initialTransfer!=null) {
                var t=AddTransferredTab(initialTransfer,0);
                Select(t);
            } else {
                if(prefs.Restore || prefs.StartupMode==1) {
                    var order=(prefs.OrderSession??new List<OrderSessionItem>()).ToArray();
                    if(order.Length>0) {
                        foreach(var item in order.Take(120)) {
                            var target=Addresses.Web(item.Url);
                            if(target==null) continue;
                            var nt=NewTab(target,false,false,item.Pinned);
                            int sp=item.SpaceId;
                            if(sp<=0 || !prefs.Spaces.Any(s=>s.Id==sp)) sp=prefs.CurrentSpaceId;
                            nt.SpaceId=sp;
                            nt.FolderId=item.FolderId;
                            if(item.LastActive>0) nt.LastActive=item.LastActive;
                            if(!prefs.LazyRestore) LoadPending(nt);
                        }
                    } else {
                        var pinnedSet=new HashSet<string>(prefs.PinnedUrls??new List<string>());
                        foreach(var raw in (prefs.Session??new List<string>()).Take(60).ToArray()) {
                            var target=Addresses.Web(raw);
                            if(target==null) continue;
                            var nt=NewTab(target,false,false,pinnedSet.Contains(target));
                            if(!prefs.LazyRestore) LoadPending(nt);
                        }
                    }
                } else if(prefs.StartupMode==2) {
                    var start=Addresses.Web(prefs.StartupUrl);
                    if(start!=null) NewTab(start,false,true);
                }
                if(!prefs.ClearOnExit) {
                    foreach(var space in prefs.Spaces)foreach(var url in space.PinnedSites) {
                        if(Addresses.Web(url)==null || tabs.Any(t=>t.SpaceId==space.Id && t.Pinned && t.Url==url))continue;
                        NewTab(url,false,false,true).SpaceId=space.Id;
                    }
                }
                openedFromArgs=OpenStartupArgs(initialArgs);
            }
            if(tabs.Count==0)NewTab();
            else if(openedFromArgs!=null) Select(openedFromArgs);
            else {
                var visible=tabs.Where(t=>t.SpaceId==prefs.CurrentSpaceId).ToList();
                if(visible.Count==0) NewTab();
                else Select(visible[Math.Max(0,Math.Min(visible.Count-1,prefs.Last))]);
            }
            FitTabs();
#if QA
            if(OpenWindows.Count==1) BeginInvoke(Tests);
#else
            if(OpenWindows.Count==1 && !updateCheckedOnce) {
                updateCheckedOnce=true;
                _=Task.Run(async()=>{ await Task.Delay(1500); await CheckForUpdatesAsync(false); });
            } else if(!string.IsNullOrEmpty(updateAvailableVersion) && !updateDismissed) {
                BuildUpdateBar();
            }
#endif
        };
        if(initialTransfer==null && prefs.Maximized)WindowState=WindowState.Maximized;
    }

    void ApplyPaletteFromPrefs() {
        Loc.Current=prefs.Language;
        try { CultureInfo.CurrentUICulture=CultureInfo.GetCultureInfo(Loc.CultureFor(prefs.Language)); } catch {}
        UI.ApplyPalette(prefs.AppTheme,prefs.AccentIndex,prefs.CornerStyle,prefs.FontIndex,prefs.UiScale,prefs.Animations);
    }

    void UpdateClockInterval() {
        ticker.Interval=TimeSpan.FromSeconds(prefs.ShowSeconds?1:10);
    }

    void OnWindowClosing(object sender,System.ComponentModel.CancelEventArgs e) {
#if !QA
        if(prefs.ConfirmCloseMany && OpenWindows.Count==1 && tabs.Count(t=>!t.IsHome && !t.IsSettings)>=4) {
            if(MessageBox.Show(this,"Закрыть StenBrowser и все открытые вкладки ("+tabs.Count+")?","StenBrowser",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes) {
                e.Cancel=true;return;
            }
        }
#endif
        closing=true;saver.Stop();ticker.Stop();sleeper.Stop();devToolsWatch.Stop();
        if(OpenWindows.Count==1) {
            if(prefs.ClearOnExit) {
                prefs.History.Clear();
                prefs.Session.Clear();
                prefs.PinnedUrls.Clear();
                try {
                    var tab=tabs.FirstOrDefault(x=>!x.Private && x.Core!=null);
                    if(tab!=null) _=tab.Core.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.Cookies|CoreWebView2BrowsingDataKinds.DiskCache|CoreWebView2BrowsingDataKinds.AllDomStorage);
                } catch {}
            }
            Save();
        }
        OpenWindows.Remove(this);
        foreach(var t in tabs){t.Closed=true;CloseTabDevTools(t);t.Web?.Dispose();}
        try { devToolsHost?.Dispose(); } catch {}
    }

    void ApplyDwmDarkMode() {
        try {
            var hwnd=new System.Windows.Interop.WindowInteropHelper(this).Handle;
            if(hwnd==IntPtr.Zero)return;
            int val=UI.IsDark?1:0;
            DwmSetWindowAttribute(hwnd,20,ref val,sizeof(int));
        } catch {}
    }

    double lastDevToolsWidth;

    void ResizeSidebar() {
        bool resizable=screen=="devtools";
        if(resizable) {
            double currentCol=body.ColumnDefinitions[2].Width.IsAbsolute?body.ColumnDefinitions[2].Width.Value:0;
            if(currentCol>=280) lastDevToolsWidth=currentCol;
            double w=lastDevToolsWidth>=280?lastDevToolsWidth:Math.Min(640,Math.Max(420,ActualWidth*0.40));
            sidebar.Width=double.NaN;
            body.ColumnDefinitions[2].MinWidth=280;
            body.ColumnDefinitions[2].Width=new GridLength(w,GridUnitType.Pixel);
            body.ColumnDefinitions[1].Width=new GridLength(5,GridUnitType.Pixel);
            sideSplitter.Visibility=Vis.Visible;
            devToolsHost?.Fit();
        } else {
            if(body.ColumnDefinitions[2].Width.IsAbsolute && body.ColumnDefinitions[2].Width.Value>=280)
                lastDevToolsWidth=body.ColumnDefinitions[2].Width.Value;
            body.ColumnDefinitions[2].MinWidth=0;
            body.ColumnDefinitions[2].Width=GridLength.Auto;
            sidebar.Width=Math.Min(380,Math.Max(310,ActualWidth*0.31));
            body.ColumnDefinitions[1].Width=new GridLength(0);
            sideSplitter.Visibility=Vis.Collapsed;
        }
    }

    void BeginInvoke(Action task) => Dispatcher.BeginInvoke(task,DispatcherPriority.Background);
    void FitFrame() {
        bool zoom=WindowState==WindowState.Maximized;
        double edge=SystemParameters.WindowNonClientFrameThickness.Left;
        frame.Margin=new Thickness(zoom&&!fullscreen?Math.Max(7,edge):0);
        if(max!=null) {
            max.Content=Ico(zoom?"restore":"max",16,BarInk,1.55);
            max.ToolTip=zoom?"Восстановить":"Развернуть";
        }
    }
    void Dirty() {if(!closing){saver.Stop();saver.Start();}}
    void Save() {
        if(!fullscreen && WindowState!=WindowState.Minimized) {
            prefs.Maximized=WindowState==WindowState.Maximized;
            if(!prefs.Maximized){prefs.Width=ActualWidth;prefs.Height=ActualHeight;}
        }
        bool saveSession=!prefs.ClearOnExit && (prefs.Restore || prefs.StartupMode==1);
        var list=tabs.Where(t=>!t.Private && !t.IsSettings).Take(120).ToList();
        prefs.OrderSession=saveSession?list.Select(t=>new OrderSessionItem{Url=t.Url.Length<=4096?t.Url:"",Title=t.Title??"",Pinned=t.Pinned,SpaceId=t.SpaceId,FolderId=t.FolderId,LastActive=t.LastActive}).ToList():new List<OrderSessionItem>();
        prefs.Session=saveSession?list.Select(t=>t.Url.Length<=4096?t.Url:"").ToList():new List<string>();
        // Explicit folders and pinned sites survive even when session restore is off.
        foreach(var folder in prefs.OrderFolders) {
            var members=FolderMembers(folder).Where(t=>!t.Private && !t.IsSettings).ToList();
            if(members.Count>0)folder.Urls=members.Where(t=>Addresses.Web(t.Url)!=null).Select(t=>t.Url).ToList();
        }
        foreach(var space in prefs.Spaces)
            space.PinnedSites=tabs.Where(t=>t.SpaceId==space.Id && t.Pinned && !t.Private && !t.Closed && !t.IsSettings && Addresses.Web(t.Url)!=null).Select(t=>t.Url).Distinct().ToList();
        prefs.OrderRules.RemoveAll(r=>!prefs.OrderFolders.Any(f=>f.Id==r.FolderId));
        prefs.PinnedUrls=saveSession?list.Where(t=>t.Pinned && !string.IsNullOrEmpty(t.Url)).Select(t=>t.Url).Distinct().ToList():new List<string>();
        prefs.Last=Math.Max(0,list.Where(t=>t.SpaceId==prefs.CurrentSpaceId).ToList().IndexOf(current));
        try {prefs.Save();}catch(Exception ex){if(!closing)Title="StenBrowser · Настройки не сохранены — "+ex.Message;}
    }

    void ApplyTheme(bool propagate=true) {
        if(applyingTheme)return;
        applyingTheme=true;
        try {
            ApplyPaletteFromPrefs();
            foreach(var win in OpenWindows.ToArray()) {
                if(win==this || propagate) win.RefreshChromeTheme();
            }
        } finally { applyingTheme=false; }
        Dirty();
    }

    // These controls are created before the constructor loads the user's palette.
    // Assign their brushes on first launch as well as on every theme change.
    void ApplyChromePalette() {
        Icon=UI.AccentIcon();
        FontFamily=UI.Font;
        Background=BarBg;Foreground=Ink;
        sidebar.Background=Paper;sidebar.BorderBrush=Quiet;
        bookmarksBar.Background=Paper;bookmarksBar.BorderBrush=NavBorder;
        translateBar.Background=Paper;translateBar.BorderBrush=NavBorder;
        sideSplitter.Background=Clear;
        divider.Background=Gold;
        dropMarker.Background=Gold;
        loadingBar.Background=Gold;
        orderBar.Background=Paper;orderBar.BorderBrush=NavBorder;
    }

    void RefreshChromeTheme() {
        if(closing)return;
        ApplyChromePalette();
        ApplyDwmDarkMode();
        UpdateClockInterval();

        HideMatches();
        int topIdx=layout.Children.IndexOf(top);
        if(topIdx>=0) {
            layout.Children.RemoveAt(topIdx);
            if(scroll.Parent is Panel oldTop) oldTop.Children.Remove(scroll);
            scroll.Content=null;
            top=TopBar();
            DockPanel.SetDock(top,Dock.Top);
            layout.Children.Insert(topIdx,top);
        }
        int navIdx=layout.Children.IndexOf(nav);
        if(navIdx>=0) {
            layout.Children.RemoveAt(navIdx);
            if(loadingTrack.Parent is Panel oldNav) oldNav.Children.Remove(loadingTrack);
            nav=NavigationBar();
            DockPanel.SetDock(nav,Dock.Top);
            layout.Children.Insert(navIdx,nav);
        }
        top.Visibility=nav.Visibility=fullscreen?Vis.Collapsed:Vis.Visible;

        foreach(var t in tabs) {
            t.Host.Background=PageBg;
            BuildTabHeader(t);
            PaintTab(t);
            ApplyWebSettings(t);
            if(t.IsSettings) BuildSettingsPage(t);
        }
        RebuildStrip();
        BuildBookmarksBar();
        BuildUpdateBar();
        BuildOrderBar();RefreshOrderBar();
        if(translateBarOpen) BuildTranslateBar();
        UpdateDownloadBadge();
        torWindow?.BuildChrome();
        RefreshHomes();
        FitTabs();
        FitFrame();
        Sync();
        if(screen!="") PanelFor(screen,true);
    }

    FrameworkElement TopBar() {
        int barH=prefs.CompactTabs?38:44;
        chrome.CaptionHeight=barH-2;
        var topGrid=Columns(58,0,-1,138);topGrid.Background=BarBg;topGrid.Height=barH;
        var mark=Row();mark.Children.Add(Brand(prefs.CompactTabs?20:24,true,!IsDark));mark.Children.Add(Ico("down",13,BarInk,2.2));
        var more=Place(topGrid,Btn(mark,Loc.T("tabs_list")+"  ·  Ctrl+Shift+A",()=>PanelFor("tabs"),48,barH-12),0);
        more.Margin=new Thickness(1,3,0,0);WindowChrome.SetIsHitTestVisibleInChrome(more,true);
        scroll.Content=stripHost;scroll.Margin=new Thickness(0,prefs.CompactTabs?4:6,0,0);
        scroll.AllowDrop=true;
        scroll.PreviewMouseWheel-=OnStripWheel;scroll.PreviewMouseWheel+=OnStripWheel;
        scroll.DragOver-=StripDragOver;scroll.DragOver+=StripDragOver;
        scroll.DragLeave-=StripDragLeave;scroll.DragLeave+=StripDragLeave;
        scroll.Drop-=StripDrop;scroll.Drop+=StripDrop;
        scroll.MouseDoubleClick-=StripDoubleClick;scroll.MouseDoubleClick+=StripDoubleClick;
        Place(topGrid,scroll,1);WindowChrome.SetIsHitTestVisibleInChrome(scroll,true);
        var add=Place(topGrid,Btn(Ico("plus",20,BarInk,2),Loc.T("new_tab")+"  ·  Ctrl+T",()=>NewTab(),33,barH-12),2);
        add.HorizontalAlignment=H.Left;add.Margin=new Thickness(4,3,0,0);WindowChrome.SetIsHitTestVisibleInChrome(add,true);
        var sys=Place(topGrid,Row(),3);WindowChrome.SetIsHitTestVisibleInChrome(sys,true);
        sys.Children.Add(Btn(Ico("min",17,BarInk,1.5),Loc.T("minimize_win"),()=>WindowState=WindowState.Minimized,46,barH,0));
        max=Btn(Ico("max",16,BarInk,1.5),Loc.T("maximize_win"),()=>WindowState=WindowState==WindowState.Normal?WindowState.Maximized:WindowState.Normal,46,barH,0);
        sys.Children.Add(max);
        sys.Children.Add(Btn(Ico("close",19,BarInk,1.55),Loc.T("close_app"),Close,46,barH,0,Clear,ColorOf("#F56F55")));
        return topGrid;
    }

    void MigrateVestigialSeedSpaces() {
        if(prefs.Spaces==null || prefs.Spaces.Count==0) return;
        bool Pristine(SpaceDef sp) {
            if(sp==null || sp.PinnedSites.Count>0 || prefs.OrderFolders.Any(f=>f.SpaceId==sp.Id) || prefs.OrderSession.Any(t=>t.SpaceId==sp.Id)) return false;
            if(sp.Id==1 && sp.Name=="Работа" && sp.Emoji=="💼" && sp.Color=="#4A4C46" && sp.AppTheme==2 && sp.AccentIndex==6 && sp.Theme==2 && sp.CustomWallpaper=="" && sp.Engine==0 && !sp.KidsMode) return true;
            if(sp.Id==2 && sp.Name=="Отдых" && sp.Emoji=="🏖️" && sp.Color=="#FFCF36" && sp.AppTheme==0 && sp.AccentIndex==0 && sp.Theme==0 && sp.CustomWallpaper=="" && sp.Engine==2 && !sp.KidsMode) return true;
            var kidsSeed=new[]{"youtube.com","youtu.be","youtubekids.com","kids.yandex.ru","uchi.ru","interneturok.ru","khanacademy.org","pbshome.org","nickjr.com"};
            if(sp.Id==3 && sp.Name=="Дети" && sp.Emoji=="🧸" && sp.Color=="#2EC27E" && sp.AppTheme==0 && sp.AccentIndex==4 && sp.Theme==0 && sp.CustomWallpaper=="" && sp.Engine==0 && sp.KidsMode && sp.AllowedDomains!=null && sp.AllowedDomains.Count==kidsSeed.Length && sp.AllowedDomains.SequenceEqual(kidsSeed,StringComparer.OrdinalIgnoreCase)) return true;
            return false;
        }
        var vestigial=prefs.Spaces.Where(Pristine).ToList();
        if(vestigial.Count==0) return;
        bool kept=prefs.Spaces.Any(s=>!Pristine(s));
        var ids=new HashSet<int>(vestigial.Select(s=>s.Id));
        foreach(var t in tabs) if(ids.Contains(t.SpaceId)) t.SpaceId=0;
        foreach(var f in prefs.OrderFolders??new List<FolderDef>()) if(ids.Contains(f.SpaceId)) f.SpaceId=0;
        if(prefs.OrderSession!=null) foreach(var item in prefs.OrderSession) if(ids.Contains(item.SpaceId)) item.SpaceId=0;
        prefs.Spaces=prefs.Spaces.Where(s=>!ids.Contains(s.Id)).ToList();
        if(ids.Contains(prefs.CurrentSpaceId)) prefs.CurrentSpaceId=kept?(prefs.Spaces.Count>0?prefs.Spaces[0].Id:0):0;
        Dirty();
    }

    void OnStripWheel(object s,MouseWheelEventArgs e) {scroll.ScrollToHorizontalOffset(scroll.HorizontalOffset-e.Delta);e.Handled=true;}
    void StripDoubleClick(object s,MouseButtonEventArgs e) {
        if(e.OriginalSource==scroll || e.OriginalSource==stripHost || e.OriginalSource==strip) NewTab();
    }

    FrameworkElement NavigationBar() {
        var outer=new Grid();
        var grid=Columns(0,-1,0);grid.Height=55;grid.Margin=new Thickness(9,0,10,0);
        var before=Place(grid,Row());
        before.Children.Add(back=Tool("left",Loc.T("back")+"  ·  Alt+←",Back));
        before.Children.Add(forward=Tool("right",Loc.T("forward")+"  ·  Alt+→",Forward));
        before.Children.Add(reload=Tool("reload",Loc.T("reload")+"  ·  Ctrl+R",Reload,19));
        homeBtn=Tool("home",Loc.T("home")+"  ·  Alt+Home",()=>GoHome(current),19);
        homeBtn.Visibility=prefs.ShowHome?Vis.Visible:Vis.Collapsed;
        before.Children.Add(homeBtn);

        var slot=Columns(38,-1,41);
        indicator=Place(slot,new ContentControl{VerticalAlignment=V.Center,HorizontalAlignment=H.Center});
        address=Field(Loc.T("search_placeholder"),out var host,14.5);Place(slot,host,1);
        star=Place(slot,Btn(Ico("star",19),Loc.T("bookmark_tip")+"  ·  Ctrl+D",Favorite,32,32,16),2);
        location=Place(grid,Box(slot,Surface,22),1);location.Margin=new Thickness(10,7,10,7);location.BorderThickness=new Thickness(1.2);location.BorderBrush=Quiet;
        address.GotKeyboardFocus+=(s,e)=>{typing=true;location.BorderBrush=Gold;address.SelectAll();};
        address.PreviewMouseLeftButtonDown+=(s,e)=>{if(!address.IsKeyboardFocusWithin) {e.Handled=true;AddressFocus();}};
        address.LostKeyboardFocus+=(s,e)=>{typing=false;location.BorderBrush=Quiet;if(current!=null)address.Text=DisplayUrl(current);};
        address.KeyDown+=(s,e)=>{
            if(e.Key==Key.Enter) {
                e.Handled=true;var value=address.Text;
                if(Keyboard.Modifiers==ModifierKeys.Alt) {
                    var lp=Addresses.LocalFile(value);
                    if(lp!=null) OpenLocalFile(Addresses.LocalPath(lp),true);
                    else NewTab(Addresses.Resolve(value,prefs.Engine,prefs.CustomSearchUrl),current.Private);
                } else GoUser(current,value);
            }
        };
        ConnectSearch(address,location);
        var after=Place(grid,Row(),2);
        fileBtn=Tool("folder",Loc.T("open_file")+"  ·  Ctrl+O",PickAndOpenFiles,19);
        fileBtn.Visibility=prefs.ShowOpenFile?Vis.Visible:Vis.Collapsed;
        after.Children.Add(fileBtn);
        translateBtn=Tool("translate",Loc.T("translate_page")+"  ·  Ctrl+Shift+L",ToggleTranslateBar,19);
        translateBtn.Visibility=prefs.ShowTranslator?Vis.Visible:Vis.Collapsed;
        after.Children.Add(translateBtn);
        pluginsBtn=Tool("puzzle",Loc.T("plugins")+"  ·  Ctrl+Shift+E",()=>PanelFor("plugins"),19);
        after.Children.Add(pluginsBtn);
        after.Children.Add(split=Tool("split",Loc.T("split")+"  ·  Ctrl+Shift+S",Split,19));
        after.Children.Add(bookmark=Tool("mark",Loc.T("bookmarks")+"  ·  Ctrl+Shift+B",()=>PanelFor("marks")));
        after.Children.Add(history=Tool("history",Loc.T("history")+"  ·  Ctrl+H",()=>PanelFor("history")));
        var dlGrid=new Grid{Width=36,Height=36};
        downloads=Tool("download",Loc.T("downloads")+"  ·  Ctrl+J",()=>PanelFor("downloads"));
        dlDot=new Border{Width=8,Height=8,CornerRadius=new CornerRadius(4),Background=Gold,BorderBrush=Paper,BorderThickness=new Thickness(1.5),HorizontalAlignment=H.Right,VerticalAlignment=V.Top,Margin=new Thickness(0,5,5,0),IsHitTestVisible=false,Visibility=Vis.Collapsed};
        dlGrid.Children.Add(downloads);dlGrid.Children.Add(dlDot);
        after.Children.Add(dlGrid);
        if(prefs.OrderShowPlanet)
            after.Children.Add(Tool("planet",Loc.T("order_planet_tip")+"  ·  Ctrl+Space",ToggleOrderSpaces,19));
        after.Children.Add(Tool("onion",Loc.T("tor_open")+"  ·  Ctrl+Alt+T",OpenTorWindow,19));
        after.Children.Add(new Border{Width=1,Height=23,Margin=new Thickness(8,0,8,0),Background=Quiet});
        var menu=Tool("menu",Loc.T("menu"),null,21);
        menu.Click+=(s,e)=>OpenMenu(menu);after.Children.Add(menu);

        outer.Children.Add(grid);
        outer.Children.Add(loadingTrack);
        var bar=Box(outer,Paper);bar.BorderBrush=NavBorder;bar.BorderThickness=new Thickness(0,0,0,1);return bar;
    }

    void UpdateLoadingBar(bool busy) {
        bool show=busy && prefs.ShowLoadingBar;
        loadingTrack.Visibility=show?Vis.Visible:Vis.Collapsed;
        if(show && !loadingAnimRunning && UI.AnimationsEnabled) {
            loadingAnimRunning=true;
            var tt=new TranslateTransform(-180,0);
            loadingBar.RenderTransform=tt;
            double end=Math.Max(800,ActualWidth+180);
            var anim=new DoubleAnimation(-180,end,TimeSpan.FromSeconds(1.15)) {
                RepeatBehavior=RepeatBehavior.Forever,
                EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}
            };
            tt.BeginAnimation(TranslateTransform.XProperty,anim);
        } else if(!show && loadingAnimRunning) {
            loadingAnimRunning=false;
            loadingBar.RenderTransform=null;
        }
    }

    // --- Bookmarks Bar (with drag reorder + drop links to save!) ---
    void BuildBookmarksBar() {
        bookmarksBar.Child=null;
        bool show=prefs.ShowBookmarksBar && !fullscreen;
        bookmarksBar.Visibility=show?Vis.Visible:Vis.Collapsed;
        if(!show)return;
        var row=Row();row.Margin=new Thickness(12,0,12,0);
        var sv=new ScrollViewer{Content=row,HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,Height=34};
        sv.PreviewMouseWheel+=(s,e)=>{sv.ScrollToHorizontalOffset(sv.HorizontalOffset-e.Delta);e.Handled=true;};
        var filePill=Row();filePill.Children.Add(Ico("folder",13,Gray,1.8));filePill.Children.Add(Txt("  Открыть файл",12.5,Gray,500));
        var fb=Btn(filePill,"Открыть локальный файл  ·  Ctrl+O",PickAndOpenFiles,double.NaN,26,8);
        fb.Padding=new Thickness(8,0,8,0);fb.Margin=new Thickness(0,0,4,0);
        row.Children.Add(fb);
        if(prefs.Marks.Count>0) {
            row.Children.Add(new Border{Width=1,Height=16,Background=Quiet,Margin=new Thickness(4,0,6,0)});
        }
        foreach(var mark in prefs.Marks.Take(30)) {
            var m=mark;
            var p=Row();
            var mIcon=new ContentControl{Width=14,Height=14,VerticalAlignment=V.Center,Content=Ico("mark",12.5,Gray,1.8)};
            var cachedMarkIcon=FaviconCache.TryGet(m.Url);
            if(cachedMarkIcon!=null) {
                var img=new Image{Source=cachedMarkIcon,Width=14,Height=14,Stretch=Stretch.Uniform};
                RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
                mIcon.Content=img;
            } else if(!current.Private) {
                string markUrl=m.Url;
                Task.Run(async()=>{
                    var fetched=await FaviconCache.GetOrFetchAsync(markUrl);
                    if(fetched==null) return;
                    BeginInvoke(()=>{
                        if(closing) return;
                        var img=new Image{Source=fetched,Width=14,Height=14,Stretch=Stretch.Uniform};
                        RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
                        mIcon.Content=img;
                    });
                });
            }
            p.Children.Add(mIcon);
            var t=Txt(m.Name,12.5,Ink,500);t.MaxWidth=150;t.Margin=new Thickness(5,0,0,0);p.Children.Add(t);
            var b=Btn(p,m.Name+"\n"+m.Url,()=>GoUser(current,m.Url),double.NaN,26,8);
            b.Padding=new Thickness(8,0,8,0);b.Margin=new Thickness(0,0,3,0);
            b.PreviewMouseDown+=(s,e)=>{if(e.ChangedButton==MouseButton.Middle)NewTab(m.Url,current.Private,false);};
            // Drag bookmarks to reorder OR open on tab strip!
            Point bStart=default(Point);bool bArmed=false;
            b.PreviewMouseLeftButtonDown+=(s,e)=>{bStart=e.GetPosition(b);bArmed=true;};
            b.PreviewMouseMove+=(s,e)=>{
                if(!bArmed || e.LeftButton!=MouseButtonState.Pressed)return;
                var cur=e.GetPosition(b);
                if(Math.Abs(cur.X-bStart.X)>8 || Math.Abs(cur.Y-bStart.Y)>8) {
                    bArmed=false;
                    var data=new DataObject();
                    data.SetData("StenBrowser.Link",m);
                    data.SetData("StenBrowser.Mark",m);
                    data.SetData(DataFormats.UnicodeText,m.Url);
                    data.SetData(DataFormats.Text,m.Url);
                    DragDrop.DoDragDrop(b,data,DragDropEffects.Move|DragDropEffects.Copy|DragDropEffects.Link);
                }
            };
            b.PreviewMouseLeftButtonUp+=(s,e)=>bArmed=false;
            b.AllowDrop=true;
            b.DragOver+=(s,e)=>{
                if(e.Data.GetDataPresent("StenBrowser.Mark")) { e.Effects=DragDropEffects.Move; e.Handled=true; }
                else if(Addresses.ExtractUrl(e.Data)!=null) { e.Effects=PickDropEffect(e,DragDropEffects.Copy); e.Handled=true; }
            };
            b.Drop+=(s,e)=>{
                if(e.Data.GetData("StenBrowser.Mark") is Link srcMark && srcMark!=m && prefs.Marks.Contains(srcMark)) {
                    int ix=prefs.Marks.IndexOf(m);
                    prefs.Marks.Remove(srcMark);prefs.Marks.Insert(ix,srcMark);
                    BuildBookmarksBar();Dirty();if(screen=="marks")RefreshList();e.Handled=true;
                }
            };
            var cm=Menu();
            Option(cm,Loc.T("open_in_new_tab"),()=>NewTab(m.Url,current.Private),"plus");
            Option(cm,Loc.T("copy_url"),()=>CopyText(m.Url),"copy");
            Option(cm,Loc.T("delete_bookmark"),()=>{prefs.Marks.Remove(m);BuildBookmarksBar();Dirty();Sync();if(screen=="marks")RefreshList();},"trash");
            b.ContextMenu=cm;
            row.Children.Add(b);
        }
        if(prefs.Marks.Count==0) {
            var empty=Txt(Loc.T("bookmarks_bar_empty"),12,Gray);
            empty.Margin=new Thickness(8,0,0,0);
            row.Children.Add(empty);
        }
        bookmarksBar.Child=sv;
    }

    void BookmarksBarDragOver(object s,DragEventArgs e) {
        if(Addresses.ExtractUrl(e.Data)!=null) {
            e.Effects=PickDropEffect(e,DragDropEffects.Copy);
            e.Handled=true;
        }
    }
    void BookmarksBarDrop(object s,DragEventArgs e) {
        if(e.Data.GetDataPresent("StenBrowser.Mark")) return;
        string url=Addresses.ExtractUrl(e.Data);
        if(url==null) return;
        if(prefs.Marks.All(m=>!string.Equals(m.Url,url,StringComparison.OrdinalIgnoreCase))) {
            string name=null;
            try { if(e.Data.GetData("StenBrowser.Link") is Link lk && !string.IsNullOrWhiteSpace(lk.Name)) name=lk.Name; } catch {}
            if(string.IsNullOrEmpty(name)) { try { name=new Uri(url).Host; } catch { name=url; } }
            prefs.Marks.Insert(0,new Link(name,url));
            BuildBookmarksBar();Dirty();Sync();if(screen=="marks")RefreshList();
        }
        e.Handled=true;
    }

    static DragDropEffects PickDropEffect(DragEventArgs e,DragDropEffects preferred) {
        if((e.AllowedEffects & preferred)!=0) return preferred;
        if((e.AllowedEffects & DragDropEffects.Link)!=0) return DragDropEffects.Link;
        if((e.AllowedEffects & DragDropEffects.Copy)!=0) return DragDropEffects.Copy;
        if((e.AllowedEffects & DragDropEffects.Move)!=0) return DragDropEffects.Move;
        return DragDropEffects.None;
    }

    string DisplayUrl(Tab t) {
        if(t==null || t.IsHome)return "";
        if(t.IsSettings)return "sten://settings";
        return Addresses.LocalPath(t.Url)??t.Url;
    }

    void CopyText(string text) {
        try {if(!string.IsNullOrEmpty(text))Clipboard.SetText(text);}catch{}
    }

    void OpenMenu(Button owner) {
        var menu=Menu();
        Option(menu,Loc.T("new_tab"),()=>NewTab(),"plus","Ctrl+T");
        Option(menu,Loc.T("new_window"),()=>NewWindow(),"window","Ctrl+N");
        Option(menu,Loc.T("private_tab"),()=>NewTab(null,true),"private","Ctrl+Shift+N");
        Option(menu,Loc.T("tor_open"),OpenTorWindow,"onion","Ctrl+Alt+T");
        Option(menu,Loc.T("reopen_tab"),UndoClose,"reload","Ctrl+Shift+T",closed.Count>0);
        Option(menu,Loc.T("all_tabs"),()=>PanelFor("tabs"),"tabs","Ctrl+Shift+A");
        menu.Items.Add(new Separator());
        Option(menu,Loc.T("open_file")+"…",PickAndOpenFiles,"folder","Ctrl+O");
        Option(menu,Loc.T("translate_page"),ToggleTranslateBar,"translate","Ctrl+Shift+L");
        Option(menu,Loc.T("plugins"),()=>PanelFor("plugins"),"puzzle","Ctrl+Shift+E");
        Option(menu,prefs.ShowBookmarksBar?Loc.T("hide_bookmarks_bar"):Loc.T("show_bookmarks_bar"),()=>{prefs.ShowBookmarksBar=!prefs.ShowBookmarksBar;BuildBookmarksBar();Dirty();},"mark","Ctrl+Shift+O");
        Option(menu,UI.IsDark?Loc.T("light_theme"):Loc.T("dark_theme"),()=>{prefs.AppTheme=UI.IsDark?0:1;ApplyTheme();},UI.IsDark?"sun":"moon");
        menu.Items.Add(new Separator());
        Option(menu,right==null?Loc.T("split"):Loc.T("exit_split"),Split,"split","Ctrl+Shift+S");
        Option(menu,Loc.T("fullscreen"),()=>Full(!fullscreen),"full","F11");
        if(!current.IsHome && !current.IsSettings && current.Core!=null) {
            var zoom=Row();
            zoom.Children.Add(Txt(Loc.T("zoom_label")+"     ",13.5));
            zoom.Children.Add(Btn(Ico("minus",16),Loc.T("zoom_out"),()=>Zoom(-1),31,28));
            var reset=Btn(Txt(Math.Round(current.Zoom*100)+" %",13),Loc.T("zoom_reset"),()=>Zoom(0),62,28);
            zoom.Children.Add(reset);zoom.Children.Add(Btn(Ico("plus",16),Loc.T("zoom_in"),()=>Zoom(1),31,28));
            zoom.AddHandler(Button.ClickEvent,new RoutedEventHandler((s,e)=>reset.Content=Txt(Math.Round(current.Zoom*100)+" %",13)));
            menu.Items.Add(new MenuItem{Header=zoom,StaysOpenOnClick=true});
            Option(menu,Loc.T("print"),()=>current.Core?.ShowPrintUI(),"copy","Ctrl+P");
            if(prefs.DevTools) Option(menu,Loc.T("devtools")+Loc.T("devtools_side_suffix"),()=>OpenDockedDevTools(current),"code","F12");
        }
        menu.Items.Add(new Separator());
        Option(menu,Loc.T("settings"),()=>OpenSettingsTab(),"tune","Ctrl+,");
        Option(menu,Loc.T("about"),()=>PanelFor("about"),"info");
        ShowMenu(owner,menu,true);
    }

    void NewWindow(TabTransfer initial=null) {
        var win=new Browser(initial);
        win.Show();
        win.Activate();
    }

    void OpenSettingsTab(string category=null) {
        if(!string.IsNullOrEmpty(category)) { settingsTab=category; settingsQuery=""; }
        if(screen!="") PanelFor("");
        var existing=tabs.FirstOrDefault(x=>x.IsSettings);
        if(existing!=null) {
            BuildSettingsPage(existing);
            Select(existing);
            return;
        }
        var t=NewTab(null,false,true);
        t.IsHome=false;t.IsSettings=true;t.Url="sten://settings";t.Title="Настройки";t.AllowLocal=false;
        ResetWeb(t);
        BuildSettingsPage(t);
        PaintTab(t);
        Sync();
    }

    void AddressFocus() {typing=true;address.Focus();address.SelectAll();}

    void Shortcut(object sender,KeyEventArgs e) {
        var mod=Keyboard.Modifiers;Key key=e.Key==Key.System?e.SystemKey:e.Key;
        Action a=null;
        if(mod==ModifierKeys.Control && key==Key.Space) { CycleSpace(1); e.Handled=true; return; }
        if(mod==ModifierKeys.Control) {
            if(key>=Key.D1 && key<=Key.D9) {
                var visible=tabs.Where(t=>!t.Closed && t.SpaceId==prefs.CurrentSpaceId).ToList();
                int index=key==Key.D9?visible.Count-1:key-Key.D1;if(index<visible.Count)a=()=>Select(visible[index]);
            }
            else switch(key) {
                case Key.K:case Key.L:a=AddressFocus;break;
                case Key.T:a=()=>NewTab(null,current.Private);break;
                case Key.N:a=()=>NewWindow();break;
                case Key.O:a=PickAndOpenFiles;break;
                case Key.W:case Key.F4:a=()=>CloseTab(current);break;
                case Key.Tab:case Key.PageDown:a=()=>Cycle(1);break;
                case Key.PageUp:a=()=>Cycle(-1);break;
                case Key.H:a=()=>PanelFor("history");break;
                case Key.J:a=()=>PanelFor("downloads");break;
                case Key.D:a=Favorite;break;
                case Key.R:a=Reload;break;
                case Key.P:if(!current.IsHome && !current.IsSettings && current.Core!=null)a=()=>current.Core?.ShowPrintUI();break;
                case Key.OemComma:a=()=>OpenSettingsTab();break;
                case Key.Add:case Key.OemPlus:a=()=>Zoom(1);break;
                case Key.Subtract:case Key.OemMinus:a=()=>Zoom(-1);break;
                case Key.D0:case Key.NumPad0:a=()=>Zoom(0);break;
            }
        }
        if(mod==(ModifierKeys.Control|ModifierKeys.Alt) && key==Key.T) { OpenTorWindow(); e.Handled=true; return; }
        if(mod==(ModifierKeys.Control|ModifierKeys.Shift))switch(key) {
            case Key.Tab:a=()=>Cycle(-1);break;
            case Key.PageUp:a=()=>MoveTabBy(current,-1);break;
            case Key.PageDown:a=()=>MoveTabBy(current,1);break;
            case Key.T:a=UndoClose;break;
            case Key.N:case Key.P:a=()=>NewTab(null,true);break;
            case Key.B:a=()=>PanelFor("marks");break;
            case Key.O:a=()=>{prefs.ShowBookmarksBar=!prefs.ShowBookmarksBar;BuildBookmarksBar();Dirty();};break;
            case Key.A:a=()=>PanelFor("tabs");break;
            case Key.S:a=Split;break;
            case Key.L:a=ToggleTranslateBar;break;
            case Key.E:a=()=>PanelFor("plugins");break;
            case Key.I:case Key.J:case Key.C:if(prefs.DevTools)a=()=>ToggleDockedDevTools(current);break;
            case Key.OemPlus:a=()=>Zoom(1);break;
        }
        if(mod==ModifierKeys.Alt)switch(key) {
            case Key.Left:a=Back;break;
            case Key.Right:a=Forward;break;
            case Key.Home:a=()=>GoHome(current);break;
            case Key.D:a=AddressFocus;break;
        }
        if(mod==ModifierKeys.None)switch(key) {
            case Key.F5:a=Reload;break;
            case Key.F6:a=AddressFocus;break;
            case Key.F11:a=()=>Full(!fullscreen);break;
            case Key.F12:if(prefs.DevTools)a=()=>ToggleDockedDevTools(current);break;
            case Key.Escape:
                if(suggestions.IsOpen)a=HideMatches;
                else if(screen!="")a=()=>PanelFor("");
                else if(fullscreen && !mediaScreen)a=()=>Full(false);
                else if(typing)a=()=>{address.Text=DisplayUrl(current);ContentFocus();};
                else if(current.Busy)a=Reload;
                break;
        }
        if(a!=null) {e.Handled=true;BeginInvoke(()=>{if(!closing && current!=null)a();});}
    }

    void Full(bool on) {
        if(fullscreen==on)return;
        fullscreen=on;
        if(on) {
            priorState=WindowState;PanelFor("");WindowState=WindowState.Normal;ResizeMode=ResizeMode.NoResize;WindowStyle=WindowStyle.None;
            WindowChrome.SetWindowChrome(this,null);WindowState=WindowState.Maximized;
        } else {
            WindowState=WindowState.Normal;WindowStyle=WindowStyle.SingleBorderWindow;ResizeMode=ResizeMode.CanResize;WindowChrome.SetWindowChrome(this,chrome);
            WindowState=priorState;
        }
        top.Visibility=nav.Visibility=on?Vis.Collapsed:Vis.Visible;
        BuildBookmarksBar();
        BuildUpdateBar();
        FitFrame();
    }

    void Zoom(int value) {
        if(current.Web==null || current.IsHome || current.IsSettings)return;
        double scale=value==0?prefs.DefaultZoom:Math.Min(4,Math.Max(.3,Math.Round(current.Web.ZoomFactor+value*.1,2)));
        current.Web.ZoomFactor=scale;current.Zoom=scale;
    }
    void Cycle(int move) {
        var visible=tabs.Where(t=>!t.Closed && t.SpaceId==prefs.CurrentSpaceId && t.FolderId==0).ToList();
        if(visible.Count==0) return;
        int cur=visible.IndexOf(current);
        if(cur<0) cur=0;
        Select(visible[(cur+move+visible.Count)%visible.Count]);
    }
    void UndoClose() {
        if(closed.Count==0)return;
        string url=closed.Pop();
        if(closedList.Count>0 && closedList[0].Url==url) closedList.RemoveAt(0);
        var local=Addresses.LocalFile(url);
        if(local!=null) OpenLocalFile(Addresses.LocalPath(local),true);
        else NewTab(url);
    }
    void ContentFocus() {if(current.IsHome)current.Query?.Focus();else if(!current.IsSettings)current.Web?.Focus();}

    // --- Memory Saver / Tab Sleeping ---
    async void SleepInactiveTabs() {
        if(closing || !prefs.AutoSleepTabs)return;
        long threshold=DateTime.UtcNow.AddMinutes(-Math.Max(1,prefs.SleepMinutes)).Ticks;
        foreach(var t in tabs.ToArray()) {
            if(t==current || t==left || t==right || t.Pinned || t.Audio || t.IsHome || t.IsSettings || t.Sleeping || t.Core==null)continue;
            if(t.LastActive<=threshold) {
                try {
                    bool ok=await t.Core.TrySuspendAsync();
                    if(ok && !t.Closed && t!=current) { t.Sleeping=true; PaintTab(t); }
                } catch {}
            }
        }
    }
    async Task<int> FreeMemoryNow() {
        int count=0;
        foreach(var t in tabs.ToArray()) {
            if(t==current || t==left || t==right || t.Audio || t.IsHome || t.IsSettings || t.Sleeping || t.Core==null)continue;
            try {
                bool ok=await t.Core.TrySuspendAsync();
                if(ok && !t.Closed && t!=current) { t.Sleeping=true; PaintTab(t); count++; }
            } catch {}
        }
        try { GC.Collect(); GC.WaitForPendingFinalizers(); } catch {}
        return count;
    }

    // --- Tab Creation, Drag/Drop, Reordering & Transfer ---
    int InsertionIndexForNewTab(bool pinned) {
        if(pinned) return tabs.Count(x=>x.Pinned);
        if(prefs.OpenTabNext && current!=null) {
            int ix=tabs.IndexOf(current)+1;
            int minIdx=tabs.Count(x=>x.Pinned);
            return Math.Max(minIdx,Math.Min(tabs.Count,ix));
        }
        return tabs.Count;
    }

    Tab NewTab(string url=null,bool priv=false,bool activate=true,bool pinned=false,int insertAt=-1) {
        var t=new Tab{Owner=this,Private=priv,Pinned=pinned,Title=priv?Loc.T("private_tab"):Loc.T("new_tab"),Zoom=prefs.DefaultZoom};
        if(!string.IsNullOrEmpty(url)){t.Url=url;t.Title=url;t.IsHome=false;t.Pending=url;}
        if(insertAt<0) insertAt=InsertionIndexForNewTab(pinned);
        insertAt=Math.Max(0,Math.Min(tabs.Count,insertAt));
        tabs.Insert(insertAt,t);
        t.SpaceId=prefs.CurrentSpaceId;
        BuildTabHeader(t);
        if(!t.Pinned && t.FolderId==0 && ExpandedFolderId!=0) expandedFolders.Clear();
        pages.Children.Add(t.Host);
        t.Host.Visibility=Vis.Collapsed;
        PaintTab(t);
        RebuildStrip();
        if(prefs.Animations && IsLoaded) {
            double targetW=TargetTabWidth(t);
            t.Header.Width=0;t.Header.Opacity=0;
            var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
            var dur=TimeSpan.FromMilliseconds(220);
            t.Animating=true;
            var wAnim=new DoubleAnimation(0,targetW,dur){EasingFunction=ease};
            wAnim.Completed+=(s,e)=>{t.Animating=false;t.Header.BeginAnimation(WidthProperty,null);if(!t.Closing)FitTabs();};
            t.Header.BeginAnimation(WidthProperty,wAnim);
            t.Header.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(180)){EasingFunction=ease});
        }
        bool shouldSwitch=activate && (current==null || prefs.SwitchToNewTab || url==null);
        if(shouldSwitch) Select(t);
        else if(t.Pending!=null && current!=null && !prefs.LazyRestore) LoadPending(t);
        Dirty();return t;
    }

    static bool IsInsideButton(DependencyObject source) {
        while(source!=null) {
            if(source is Button) return true;
            source=VisualTreeHelper.GetParent(source);
        }
        return false;
    }

    void BuildTabHeader(Tab t) {
        int h=prefs.CompactTabs?33:38;
        var grid=t.Pinned?Columns(-1):Columns(30,-1,0,0);
        grid.Margin=t.Pinned?new Thickness(0):new Thickness(4,0,6,0);
        t.Badge=Place(grid,new ContentControl{HorizontalAlignment=H.Center,VerticalAlignment=V.Center});
        t.Caption=Txt(t.Title,prefs.CompactTabs?12.5:13,BarInk,500);t.Caption.Margin=new Thickness(2,0,5,0);
        t.Sound=Btn(Ico("audio",16,BarInk),Loc.T("sound"),()=>Mute(t),23,23);
        t.Close=Btn(Ico("close",15,BarInk,2),Loc.T("close_tab"),()=>CloseTab(t),23,23,12);
        if(!t.Pinned) {
            Place(grid,t.Caption,1);
            Place(grid,t.Sound,2);
            Place(grid,t.Close,3);
        }
        var header=t.Header=Box(grid,Clear);
        header.CornerRadius=new CornerRadius(R(11),R(11),0,0);header.Height=h;header.Cursor=Cursors.Hand;
        header.AllowDrop=true;
        header.MouseEnter+=(s,e)=>{if(current!=t)header.Background=TabHover;};
        header.MouseLeave+=(s,e)=>PaintTab(t);

        Point origin=new Point();
        bool armed=false;
        bool dragged=false;
        header.MouseLeftButtonDown+=(s,e)=>{
            if(IsInsideButton(e.OriginalSource as DependencyObject)) return;
            origin=e.GetPosition(header);armed=true;dragged=false;
            header.CaptureMouse();
            Select(t,false);
            e.Handled=true;
        };
        header.MouseMove+=(s,e)=>{
            if(!armed || e.LeftButton!=MouseButtonState.Pressed)return;
            var cur=e.GetPosition(header);
            if(Math.Abs(cur.X-origin.X)>6 || Math.Abs(cur.Y-origin.Y)>8) {
                armed=false;dragged=true;
                if(header.IsMouseCaptured) header.ReleaseMouseCapture();
                var payload=new TabDragPayload{Source=this,Tab=t};
                activeDrag=payload;
                var data=new DataObject();
                data.SetData("StenBrowser.Tab",payload);
                if(!string.IsNullOrEmpty(t.Url) && !t.IsSettings) {
                    data.SetData("StenBrowser.Link",new Link(t.Title,t.Url));
                    data.SetData(DataFormats.UnicodeText,t.Url);
                    data.SetData(DataFormats.Text,t.Url);
                }
                var effect=DragDrop.DoDragDrop(header,data,DragDropEffects.Move|DragDropEffects.Copy|DragDropEffects.Link);
                HideDropMarker();
                activeDrag=null;
                if(!payload.Dropped && payload.LeftSource && tabs.Count>1 && effect==DragDropEffects.None) {
                    DetachTab(t);
                }
            }
        };
        header.MouseLeftButtonUp+=(s,e)=>{
            bool wasArmed=armed;
            armed=false;
            if(header.IsMouseCaptured) header.ReleaseMouseCapture();
            if(wasArmed && !dragged && current==t) ContentFocus();
        };
        header.DragOver+=(s,e)=>HandleHeaderDragOver(t,header,e);
        header.Drop+=(s,e)=>HandleHeaderDrop(t,header,e);
        header.MouseDown+=(s,e)=>{if(e.ChangedButton==MouseButton.Middle){CloseTab(t);e.Handled=true;}};
        header.ContextMenu=Menu();
        header.ContextMenuOpening+=(s,e)=>PopulateTabMenu(t,header.ContextMenu);
    }

    void PopulateTabMenu(Tab t,ContextMenu m) {
        m.Items.Clear();
        if(t.Pending!=null) Option(m,Loc.T("launch_tab"),()=>{Select(t);LoadPending(t);},"play");
        if(!t.IsSettings) Option(m,Loc.T("reload"),()=>{if(t.Pending!=null)LoadPending(t);else if(t.Core!=null)t.Core.Reload();else if(!t.IsHome)GoUser(t,t.Url);},"reload","Ctrl+R");
        Option(m,Loc.T("duplicate"),()=>{
            if(t.IsSettings) OpenSettingsTab();
            else if(t.AllowLocal && Addresses.LocalPath(t.Url)!=null) OpenLocalFile(Addresses.LocalPath(t.Url),true);
            else NewTab(t.Url,t.Private);
        },"copy");
        Option(m,t.Pinned?Loc.T("unpin_tab"):Loc.T("pin_tab"),()=>TogglePinTab(t),"pin");
        Option(m,Loc.T("split"),()=>{if(current==t)Split();else SetSplit(current,t);},"split");
        Option(m,t.Muted?Loc.T("unmute"):Loc.T("mute"),()=>Mute(t),t.Muted?"audio":"mute");
        m.Items.Add(new Separator());

        var moveMenu=new MenuItem{Header=Loc.T("move"),Icon=Ico("tabs",16,Ink),MinHeight=33,Padding=new Thickness(8,4,10,4),Foreground=Ink};
        int idx=tabs.IndexOf(t);
        SubOption(moveMenu,Loc.T("move_left"),()=>MoveTabBy(t,-1),"left",idx>0);
        SubOption(moveMenu,Loc.T("move_right"),()=>MoveTabBy(t,1),"right",idx<tabs.Count-1);
        SubOption(moveMenu,Loc.T("move_start"),()=>MoveTab(t,t.Pinned?0:tabs.Count(x=>x.Pinned)),"up",idx>0);
        SubOption(moveMenu,Loc.T("move_end"),()=>MoveTab(t,t.Pinned?tabs.Count(x=>x.Pinned)-1:tabs.Count-1),"down",idx<tabs.Count-1);
        moveMenu.Items.Add(new Separator());
        SubOption(moveMenu,Loc.T("to_new_window"),()=>DetachTab(t),"window",tabs.Count>1);
        var others=OpenWindows.Where(w=>w!=this).ToList();
        for(int i=0;i<others.Count;i++) {
            var targetWin=others[i];
            string label=Loc.T("to_window")+" "+(i+1)+" ("+targetWin.tabs.Count+" "+Loc.T("tab_abbr")+")";
            SubOption(moveMenu,label,()=>SendTabToWindow(t,targetWin,-1),"external");
        }
        m.Items.Add(moveMenu);

        var folderMenu=new MenuItem{Header=Loc.T("order_folders"),Icon=Ico("folder",16,Ink),MinHeight=33,Padding=new Thickness(8,4,10,4),Foreground=Ink};
        if(t.FolderId!=0) SubOption(folderMenu,Loc.T("order_folder_out"),()=>{ t.FolderId=0; RebuildStrip(); },"folder");
        if(!t.IsSettings && !t.Private) {
            var spaceFolders=prefs.OrderFolders.Where(f=>f.SpaceId==prefs.CurrentSpaceId).ToList();
            foreach(var f in spaceFolders) {
                var folder=f;
                SubOption(folderMenu,folder.Name,()=>AssignTabToFolder(t,folder.Id),"folder");
            }
            SubOption(folderMenu,Loc.T("order_folder_new"),()=>{
                var host=HostOf(t.Url);
                var f=NewFolder(prefs.CurrentSpaceId,host.Length>0?host:Loc.T("order_folder_new"));
                AssignTabToFolder(t,f.Id);
            },"plus");
            var hostName=HostOf(t.Url);
            int domainCount=hostName.Length>0?tabs.Count(x=>!x.Closed && !x.Private && !x.IsSettings && !x.Pinned && x.FolderId==0 && x.SpaceId==prefs.CurrentSpaceId && HostOf(x.Url)==hostName):0;
            if(domainCount>=2) {
                SubOption(folderMenu,string.Format(Loc.T("order_domain_tab"),hostName),()=>GroupDomainIntoFolder(hostName),"zap");
            }
        }
        m.Items.Add(folderMenu);

        if(!string.IsNullOrEmpty(t.Url) && !t.IsSettings) Option(m,Loc.T("copy_url"),()=>CopyText(DisplayUrl(t)),"copy");
        m.Items.Add(new Separator());
        Option(m,Loc.T("close_right"),()=>{
            int pos=tabs.IndexOf(t);
            foreach(var other in tabs.Skip(pos+1).ToArray()) if(!other.Pinned && other.SpaceId==prefs.CurrentSpaceId) CloseTab(other);
        },"right",enabled:idx<tabs.Count-1);
        Option(m,Loc.T("close_others"),()=>{
            Select(t);
            foreach(var other in tabs.ToArray()) if(other!=t && !other.Pinned && other.SpaceId==prefs.CurrentSpaceId) CloseTab(other);
        },"tabs",enabled:tabs.Count(x=>x!=t && !x.Pinned)>0);
        Option(m,Loc.T("close_tab"),()=>CloseTab(t),"close","Ctrl+W");
    }

    void ShowDropMarkerAt(double x) {
        dropMarker.Margin=new Thickness(Math.Max(0,x-1.5),8,0,4);
        dropMarker.Visibility=Vis.Visible;
    }
    void HideDropMarker() { dropMarker.Visibility=Vis.Collapsed; }

    void HandleHeaderDragOver(Tab target,Border header,DragEventArgs e) {
        bool isTab=e.Data.GetDataPresent("StenBrowser.Tab") || activeDrag!=null;
        bool isFile=e.Data.GetDataPresent(DataFormats.FileDrop);
        bool hasUrl=!isTab && Addresses.ExtractUrl(e.Data)!=null;
        if(isTab || isFile || hasUrl) {
            if(activeDrag!=null) activeDrag.LeftSource=false;
            e.Effects=isTab?PickDropEffect(e,DragDropEffects.Move):PickDropEffect(e,DragDropEffects.Copy);
            var pos=e.GetPosition(header);
            var origin=header.TranslatePoint(new Point(0,0),stripHost);
            ShowDropMarkerAt(pos.X<header.ActualWidth/2?origin.X:origin.X+header.ActualWidth);
            e.Handled=true;
        }
    }

    void HandleHeaderDrop(Tab target,Border header,DragEventArgs e) {
        HideDropMarker();
        var pos=e.GetPosition(header);
        bool after=pos.X>=header.ActualWidth/2;
        int ix=tabs.IndexOf(target)+(after?1:0);
        var payload=(e.Data.GetData("StenBrowser.Tab") as TabDragPayload)??activeDrag;
        if(payload!=null && e.Data.GetDataPresent("StenBrowser.Tab")) {
            payload.Dropped=true;
            if(payload.Source==this) MoveTab(payload.Tab,ix);
            else if(payload.Source!=null && !payload.Source.closing) payload.Source.SendTabToWindow(payload.Tab,this,ix);
            e.Handled=true;return;
        }
        if(e.Data.GetDataPresent(DataFormats.FileDrop)) { OpenDroppedFiles(e,ix); return; }
        string url=Addresses.ExtractUrl(e.Data);
        if(url!=null) {
            NewTab(url,current.Private,true,false,ix);
            e.Handled=true;
        }
    }

    void StripDragOver(object s,DragEventArgs e) {
        bool isTab=e.Data.GetDataPresent("StenBrowser.Tab") || activeDrag!=null;
        bool isFile=e.Data.GetDataPresent(DataFormats.FileDrop);
        bool hasUrl=!isTab && Addresses.ExtractUrl(e.Data)!=null;
        if(isTab || isFile || hasUrl) {
            if(activeDrag!=null) activeDrag.LeftSource=false;
            e.Effects=isTab?PickDropEffect(e,DragDropEffects.Move):PickDropEffect(e,DragDropEffects.Copy);
            ShowDropMarkerAt(strip.ActualWidth);
            e.Handled=true;
        }
    }
    void StripDragLeave(object s,DragEventArgs e) {
        HideDropMarker();
        if(activeDrag!=null && activeDrag.Source==this) activeDrag.LeftSource=true;
    }
    void StripDrop(object s,DragEventArgs e) {
        HideDropMarker();
        var payload=(e.Data.GetData("StenBrowser.Tab") as TabDragPayload)??activeDrag;
        if(payload!=null && e.Data.GetDataPresent("StenBrowser.Tab")) {
            payload.Dropped=true;
            if(payload.Source==this) MoveTab(payload.Tab,tabs.Count);
            else if(payload.Source!=null && !payload.Source.closing) payload.Source.SendTabToWindow(payload.Tab,this,tabs.Count);
            e.Handled=true;return;
        }
        if(e.Data.GetDataPresent(DataFormats.FileDrop)) { OpenDroppedFiles(e,tabs.Count); return; }
        string url=Addresses.ExtractUrl(e.Data);
        if(url!=null) {
            NewTab(url,current.Private,true,false,tabs.Count);
            e.Handled=true;
        }
    }

    void WindowDragOver(object s,DragEventArgs e) {
        if(e.Data.GetDataPresent(DataFormats.FileDrop)) {
            e.Effects=PickDropEffect(e,DragDropEffects.Copy);
            e.Handled=true;
        } else if(!e.Data.GetDataPresent("StenBrowser.Tab") && !e.Data.GetDataPresent("StenBrowser.Pin") && !e.Data.GetDataPresent("StenBrowser.Mark") && Addresses.ExtractUrl(e.Data)!=null) {
            e.Effects=PickDropEffect(e,DragDropEffects.Link);
            e.Handled=true;
        }
    }
    void WindowDrop(object s,DragEventArgs e) {
        if(e.Data.GetDataPresent(DataFormats.FileDrop)) { OpenDroppedFiles(e,-1); return; }
        if(e.Data.GetDataPresent("StenBrowser.Tab") || e.Data.GetDataPresent("StenBrowser.Pin") || e.Data.GetDataPresent("StenBrowser.Mark")) return;
        string url=Addresses.ExtractUrl(e.Data);
        if(url!=null) {
            // Always open dropped links in a new tab instead of replacing the current page.
            NewTab(url,current?.Private??false,true);
            e.Handled=true;
        }
    }
    void OpenDroppedFiles(DragEventArgs e,int insertAt) {
        var files=e.Data.GetData(DataFormats.FileDrop) as string[];
        if(files==null || files.Length==0)return;
        bool openInNew=prefs.OpenFilesInNewTab || files.Length>1 || (!current.IsHome && !current.IsSettings);
        for(int i=0;i<files.Length;i++) {
            string path=files[i];
            if(!File.Exists(path))continue;
            OpenLocalFile(path,openInNew || i>0,openInNew?null:current,insertAt<0?-1:insertAt+i);
        }
        e.Handled=true;
    }

    void MoveTab(Tab source,int targetIndex) {
        if(source==null || source.Closed || !tabs.Contains(source))return;
        int oldIndex=tabs.IndexOf(source);
        int pinnedCount=tabs.Count(x=>x.Pinned);
        int minIx=source.Pinned?0:pinnedCount;
        int maxIx=source.Pinned?pinnedCount-1:tabs.Count-1;
        if(targetIndex>oldIndex) targetIndex--;
        targetIndex=Math.Max(minIx,Math.Min(maxIx,targetIndex));
        if(targetIndex==oldIndex)return;
        tabs.RemoveAt(oldIndex);
        tabs.Insert(targetIndex,source);
        RebuildStrip();
        if(screen=="tabs")RefreshList();
        Dirty();
    }

    void MoveTabBy(Tab t,int delta) {
        if(t==null)return;
        int ix=tabs.IndexOf(t);
        if(ix<0)return;
        int desired=delta>0?ix+2:ix-1;
        MoveTab(t,desired);
    }

    void TogglePinTab(Tab t) {
        if(t==null)return;
        t.Pinned=!t.Pinned;
        int oldIx=tabs.IndexOf(t);
        int targetIx=t.Pinned?tabs.Count(x=>x.Pinned && x!=t):tabs.Count(x=>x.Pinned);
        tabs.RemoveAt(oldIx);
        tabs.Insert(targetIx,t);
        BuildTabHeader(t);
        RebuildStrip();
        PaintTab(t);
        if(screen=="tabs")RefreshList();
        Dirty();
    }

    TabTransfer ToTransfer(Tab t) => new TabTransfer {
        Url=t.Url,Title=t.Title,Private=t.Private,Pinned=t.Pinned,Muted=t.Muted,
        AllowLocal=t.AllowLocal,IsHome=t.IsHome,IsSettings=t.IsSettings,Zoom=t.Zoom
    };

    Tab AddTransferredTab(TabTransfer tr,int insertAt=-1) {
        if(tr.IsSettings) {
            var st=NewTab(null,false,true,tr.Pinned,insertAt);
            st.IsHome=false;st.IsSettings=true;st.Url="sten://settings";st.Title="Настройки";
            BuildSettingsPage(st);PaintTab(st);return st;
        }
        if(tr.AllowLocal && Addresses.LocalPath(tr.Url)!=null) {
            var nt=NewTab(null,tr.Private,true,tr.Pinned,insertAt);
            nt.Muted=tr.Muted;nt.Zoom=tr.Zoom;
            OpenLocalFile(Addresses.LocalPath(tr.Url),false,nt);
            return nt;
        }
        var tab=NewTab(tr.IsHome?null:tr.Url,tr.Private,true,tr.Pinned,insertAt);
        tab.Muted=tr.Muted;tab.Zoom=tr.Zoom;
        if(!string.IsNullOrEmpty(tr.Title))tab.Title=tr.Title;
        PaintTab(tab);
        return tab;
    }

    void DetachTab(Tab t) {
        if(t==null || tabs.Count<=1)return;
        var tr=ToTransfer(t);
        CloseTab(t,false);
        NewWindow(tr);
    }

    void SendTabToWindow(Tab t,Browser target,int insertAt) {
        if(t==null || target==null || target==this || target.closing)return;
        var tr=ToTransfer(t);
        bool closeEmpty=tabs.Count==1;
        var added=target.AddTransferredTab(tr,insertAt);
        target.Select(added);
        target.Activate();
        if(closeEmpty) Close(); else CloseTab(t,false);
    }

    void LaunchAllDeferred() {
        foreach(var t in tabs.ToArray()) if(t.Pending!=null) LoadPending(t);
        if(screen=="tabs")RefreshList();
    }

    void LoadPending(Tab t) {
        if(t.Pending==null)return;
        string uri=t.Pending;t.Pending=null;
        if(t.AllowLocal && Addresses.LocalPath(uri)!=null) OpenLocalFile(Addresses.LocalPath(uri),false,t);
        else Go(t,uri);
    }
    void Mute(Tab t) {t.Muted=!t.Muted;if(t.Core!=null)t.Core.IsMuted=t.Muted;PaintTab(t);}
    double TargetTabWidth(Tab t) {
        if(t.Pinned) return 42;
        double space=Math.Max(120,ActualWidth-315);
        var visible=tabs.Where(x=>x.SpaceId==prefs.CurrentSpaceId).ToList();
        int pinnedCount=visible.Count(x=>x.Pinned);
        int normalCount=Math.Max(1,visible.Count(x=>!x.Pinned && x.FolderId==0));
        double remaining=Math.Max(60,space-pinnedCount*42);
        double maxW=prefs.TabWidthMode==1?280:prefs.TabWidthMode==2?172:236;
        double minW=prefs.TabWidthMode==1?115:84;
        return Math.Max(minW,Math.Min(maxW,Math.Floor(remaining/normalCount)));
    }
    int ExpandedFolderId => expandedFolders.Count>0?expandedFolders.First():0;

    void RebuildStrip() {
        strip.Children.Clear();
        var seen=new HashSet<int>();
        int expandId=ExpandedFolderId;
        if(expandId!=0) {
            var eid=prefs.OrderFolders.FirstOrDefault(x=>x.Id==expandId);
            if(eid==null || FolderMembers(eid).Count==0) { expandedFolders.Clear(); expandId=0; }
        }
        foreach(var t in tabs) {
            if(t.SpaceId!=prefs.CurrentSpaceId) continue;
            if(t.Header==null && t.FolderId==0) continue;
            if(t.FolderId!=0) {
                var f=prefs.OrderFolders.FirstOrDefault(x=>x.Id==t.FolderId);
                if(f!=null) {
                    if(expandId!=0) {
                        if(f.Id!=expandId) continue;   // только раскрытая папка + остальные закреплённые
                        if(seen.Add(f.Id)) strip.Children.Add(BuildFolderChip(f));
                        if(t.Header!=null && !t.Closing && !t.Animating && !strip.Children.Contains(t.Header)) strip.Children.Add(t.Header);
                        continue;
                    }
                    if(seen.Add(t.FolderId)) strip.Children.Add(BuildFolderChip(f));
                    continue;
                }
                t.FolderId=0;
            }
            if(expandId!=0 && !t.Pinned) continue;     // фильтр: сфокусированная папка прячет остальное
            if(t.Header!=null) strip.Children.Add(t.Header);
        }
        FitTabs();
    }

    void FitTabs() {
        double space=Math.Max(120,ActualWidth-315);
        scroll.MaxWidth=space;
        int expandId=ExpandedFolderId;
        var visible=tabs.Where(t=>t.SpaceId==prefs.CurrentSpaceId && (t.Pinned || (expandId==0 ? t.FolderId==0 : t.FolderId==expandId))).ToList();
        int pinnedCount=visible.Count(x=>x.Pinned);
        int normalCount=Math.Max(1,visible.Count(x=>!x.Pinned));
        double remaining=Math.Max(60,space-pinnedCount*42);
        double maxW=prefs.TabWidthMode==1?280:prefs.TabWidthMode==2?172:236;
        double minW=prefs.TabWidthMode==1?115:84;
        double width=Math.Max(minW,Math.Min(maxW,Math.Floor(remaining/normalCount)));
        foreach(var t in visible) {
            if(t.Closing || t.Animating) continue;
            t.Header.BeginAnimation(WidthProperty,null);
            if(t.Pinned) {
                t.Header.Width=42;
                t.Close.Visibility=Vis.Collapsed;
                t.Sound.Visibility=Vis.Collapsed;
                t.Caption.Visibility=Vis.Collapsed;
            } else {
                t.Header.Width=width;
                t.Caption.Visibility=Vis.Visible;
                t.Close.Visibility=(prefs.AlwaysShowClose || width>=114 || current==t)?Vis.Visible:Vis.Collapsed;
            }
        }
        RefreshOrderBar();
    }
    void PaintTab(Tab t) {
        if(t.Header==null)return;
        t.Header.Background=current==t?Paper:right!=null && (t==right||t==left)?TabSplit:Clear;
        var tip=t.Sleeping?"["+Loc.T("tab_sleeping")+"] "+t.Title:t.Pending!=null?"["+Loc.T("not_loaded")+"] "+t.Title:t.Title;
        t.Header.ToolTip=tip.Length>150?tip.Substring(0,150):tip;
        var captionFg=current==t?Ink:BarInk;
        t.Caption.Text=t.IsHome?(t.Private?Loc.T("private_tab"):Loc.T("new_tab")):t.IsSettings?Loc.T("settings"):t.Title;
        t.Caption.Foreground=t.Sleeping?Gray:captionFg;
        t.Badge.Content=t.Private?Ico("private",18,captionFg):
            t.IsSettings?Ico("tune",16,captionFg):
            t.IsHome?Brand(17):
            t.AllowLocal?Ico("file",16,captionFg):
            t.Sleeping?Ico("moon",14,Gray):
            t.Icon!=null?MakeFaviconImage(t.Icon,16):
            t.Pending!=null?Ico("play",14,Gray):
            Ico("globe",16,captionFg);
        t.Sound.Visibility=(!t.Pinned && (t.Audio||t.Muted))?Vis.Visible:Vis.Collapsed;
        t.Sound.Content=Ico(t.Muted?"mute":"audio",15,captionFg);
        t.Sound.ToolTip=t.Muted?Loc.T("unmute"):Loc.T("mute");
        t.Close.Content=Ico("close",15,captionFg,2);
    }

    void CloseTab(Tab t,bool recordClosed=true) {
        if(t==null || t.Closed || t.Closing)return;
        int closingFolderId=t.FolderId;
        string closingUrl=t.Url;
        if(tabs.Count==1){PersistFolderMembership(t,closingFolderId,closingUrl);Close();return;}
        int i=tabs.IndexOf(t);
        if(recordClosed && !t.Private && !t.IsSettings && t.Url.Length>0) {
            closed.Push(t.Url);
            closedList.Insert(0,new ClosedTab{Title=t.Title,Url=t.Url,AllowLocal=t.AllowLocal,When=DateTime.Now.Ticks});
            if(closedList.Count>30)closedList.RemoveRange(30,closedList.Count-30);
        }
        var next=t==left?right:t==right?left:null;
        if(t==left||t==right){left=right=null;}
        t.Closing=true;t.Closed=true;
        CloseTabDevTools(t);
        tabs.Remove(t);
        pages.Children.Remove(t.Host);
        bool animateClose=prefs.Animations && IsLoaded && strip.Children.Contains(t.Header);
        if(animateClose) {
            t.Header.IsHitTestVisible=false;
            double startW=t.Header.ActualWidth>0?t.Header.ActualWidth:(t.Pinned?42:160);
            var tt=t.Header.RenderTransform as TranslateTransform ?? new TranslateTransform();
            t.Header.RenderTransform=tt;
            var ease=new CubicEase{EasingMode=EasingMode.EaseIn};
            var dur=TimeSpan.FromMilliseconds(180);
            var wAnim=new DoubleAnimation(startW,0,dur){EasingFunction=ease};
            wAnim.Completed+=(s,e)=>{
                RebuildStrip();
                try { t.Web?.Dispose(); } catch {}
                t.Web=null;
            };
            t.Header.BeginAnimation(WidthProperty,wAnim);
            t.Header.BeginAnimation(OpacityProperty,new DoubleAnimation(t.Header.Opacity,0,TimeSpan.FromMilliseconds(135)){EasingFunction=ease});
            tt.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(0,8,dur){EasingFunction=ease});
            var outEase=new CubicEase{EasingMode=EasingMode.EaseOut};
            foreach(var other in tabs) if(!other.Closing && !other.Animating) {
                double ow=TargetTabWidth(other);
                other.Header.BeginAnimation(WidthProperty,new DoubleAnimation(other.Header.ActualWidth>0?other.Header.ActualWidth:ow,ow,TimeSpan.FromMilliseconds(210)){EasingFunction=outEase});
            }
        } else {
            try { t.Web?.Dispose(); } catch {}
            t.Web=null;
        }
        if(t==current){
            Tab sel=next;
            if(sel==null) {
                var vis=tabs.Where(x=>!x.Closed && x.SpaceId==prefs.CurrentSpaceId).ToList();
                sel=vis.Count>0?vis[Math.Min(i,vis.Count-1)]:NewTab(null,false,true);
            }
            Select(sel);
        }else ShowPages();
        RebuildStrip();
        PersistFolderMembership(t,closingFolderId,closingUrl);
        Dirty();if(screen=="tabs")PanelFor("tabs",true);
    }
    void PersistFolderMembership(Tab closingTab,int closingFolderId,string closingUrl) {
        if(closingFolderId==0 || closingTab.Private || closingTab.IsSettings) return;
        var folder=prefs.OrderFolders.FirstOrDefault(x=>x.Id==closingFolderId);
        if(folder==null) return;
        if(tabs.Any(x=>!x.Closed && x!=closingTab && x.FolderId==closingFolderId)) return;
        if(Addresses.Web(closingUrl)==null) return;
        if(folder.Urls==null) folder.Urls=new List<string>();
        if(!folder.Urls.Contains(closingUrl)) folder.Urls.Add(closingUrl);
    }
    // ================= «Порядок» =================

    static Color HexColor(string hex) {
        try { return (Color)ColorConverter.ConvertFromString(hex); }
        catch { return Colors.SlateGray; }
    }
    static string HostOf(string url) {        try {
            if(string.IsNullOrEmpty(url) || !Uri.TryCreate(url,UriKind.Absolute,out var u)) return "";
            string h=(u.Host??"").ToLowerInvariant();
            if(h.StartsWith("www.")) h=h.Substring(4);
            return h;
        } catch { return ""; }
    }

    static string NormalizeUrlKey(string url) {
        try {
            var u=new Uri(url);
            string s=u.Host.ToLowerInvariant();
            if(s.StartsWith("www.")) s=s.Substring(4);
            s+=u.AbsolutePath.TrimEnd('/');
            if(!string.IsNullOrEmpty(u.Query)) s+=u.Query;
            return s;
        } catch { return url??""; }
    }

    static readonly string[] FolderColors={"#8E6CEF","#3B8FF5","#2EC27E","#FF9F2E","#F25B7E","#20201D"};
    static readonly string[] SpaceEmojis={"✨","💼","🏖️","🧸","📚","🎧","🎮","🌱","🏃","🍳","🎸","🌙"};
    static readonly string[] SpaceColors={"#3B8FF5","#8E6CEF","#2EC27E","#F25B7E","#FF9F2E","#FFCF36","#4A4C46"};
    string NextFolderColor() => FolderColors[prefs.OrderFolders.Count%FolderColors.Length];

    FolderDef NewFolder(int spaceId,string name) {
        int id=1;
        foreach(var f in prefs.OrderFolders) id=Math.Max(id,f.Id+1);
        var folder=new FolderDef{Id=id,SpaceId=spaceId,Name=string.IsNullOrWhiteSpace(name)?Loc.T("order_folder_new"):name,Color=NextFolderColor()};
        prefs.OrderFolders.Add(folder);
        return folder;
    }

    List<Tab> FolderMembers(FolderDef f) {
        if(f==null) return new List<Tab>();
        return tabs.Where(t=>!t.Closed && t.FolderId==f.Id).ToList();
    }

    void AssignTabToFolder(Tab t,int folderId) {
        if(t==null || t.Closed) return;
        t.FolderId=folderId;
        if(folderId!=0 && !t.Private) {
            var host=HostOf(t.Url);
            if(host.Length>0) {
                prefs.OrderRules.RemoveAll(r=>r.Domain==host && prefs.OrderFolders.Any(f=>f.Id==r.FolderId && f.SpaceId==prefs.CurrentSpaceId));
                prefs.OrderRules.Add(new OrderRule{Domain=host,FolderId=folderId});
            }
        }
        RebuildStrip();
        PaintTab(t);
        Dirty();
    }

    void MaybeApplyRule(Tab t,string url) {
        if(t==null || t.Private || t.FolderId!=0 || t==current) return;
        var host=HostOf(url);
        if(host.Length==0) return;
        var rule=prefs.OrderRules.FirstOrDefault(r=>r.Domain==host && prefs.OrderFolders.Any(f=>f.Id==r.FolderId && f.SpaceId==t.SpaceId));
        if(rule==null) return;
        if(!prefs.OrderFolders.Any(f=>f.Id==rule.FolderId)) return;
        t.FolderId=rule.FolderId;
        RebuildStrip();
    }

    (string host,int count) DomainGroupSuggestion() {
        if(!prefs.AutoFolders) return (null,0);
        var g=tabs.Where(t=>!t.Private && !t.IsSettings && !t.Pinned && t.FolderId==0 && t.SpaceId==prefs.CurrentSpaceId && t.Url.Length>0)
            .Select(t=>new {t,host=HostOf(t.Url)})
            .Where(x=>x.host.Length>0)
            .GroupBy(x=>x.host)
            .Where(x=>x.Count()>=2)
            .OrderByDescending(x=>x.Count())
            .FirstOrDefault();
        return g==null?(null,0):(g.Key,g.Count());
    }

    void GroupDomainIntoFolder(string host) {
        if(string.IsNullOrEmpty(host)) return;
        var folder=NewFolder(prefs.CurrentSpaceId,host);
        foreach(var t in tabs.Where(t=>!t.Private && !t.IsSettings && !t.Pinned && t.FolderId==0 && t.SpaceId==prefs.CurrentSpaceId && HostOf(t.Url)==host).ToList())
            t.FolderId=folder.Id;
        prefs.OrderRules.RemoveAll(r=>r.Domain==host && prefs.OrderFolders.Any(f=>f.Id==r.FolderId && f.SpaceId==prefs.CurrentSpaceId));
        prefs.OrderRules.Add(new OrderRule{Domain=host,FolderId=folder.Id});
        RebuildStrip();
        Dirty();
    }

    (List<Tab> doomed,int dupes,int sleeping,int notToday,long mb) SmartCleanupPlan() {
        var now=DateTime.Now;
        var seen=new Dictionary<string,Tab>(StringComparer.OrdinalIgnoreCase);
        var doomedSet=new HashSet<Tab>();
        int dupes=0;
        foreach(var t in tabs.Where(t=>!t.Private && !t.IsSettings && !t.Pinned && t!=current && t.SpaceId==prefs.CurrentSpaceId && !string.IsNullOrEmpty(t.Url))) {
            var key=NormalizeUrlKey(t.Url);
            if(seen.TryGetValue(key,out var keep)) {
                if(t.LastActive>keep.LastActive) { seen[key]=t; if(doomedSet.Add(keep))dupes++; }
                else if(doomedSet.Add(t))dupes++;
            } else seen[key]=t;
        }
        int sleeping=0,notToday=0;
        foreach(var t in tabs.Where(t=>!t.Private && !t.IsSettings && !t.Pinned && t!=current && t.SpaceId==prefs.CurrentSpaceId)) {
            if(doomedSet.Contains(t)) continue;
            if(t.Sleeping) { if(doomedSet.Add(t)) sleeping++; continue; }
            if(t.LastActive>0) {
                var last=new DateTime(t.LastActive,DateTimeKind.Utc).ToLocalTime();
                if(last.Date<now.Date) { if(doomedSet.Add(t)) notToday++; }
            }
        }
        long mb=dupes*45L+sleeping*60L+notToday*35L;
        return (doomedSet.ToList(),dupes,sleeping,notToday,mb);
    }

    void SmartCleanup() {
        var plan=SmartCleanupPlan();
        foreach(var t in plan.doomed.ToList()) CloseTab(t);
        orderBar.Visibility=Vis.Collapsed;
        orderDismissedFor=-1;
        RebuildStrip();
        Dirty();
    }

    void BuildOrderBar() {
        var grid=Columns(34,-1,0,0);grid.Margin=new Thickness(12,6,12,6);
        orderBar.Child=grid;
        var icon=new Border{Width=30,Height=30,CornerRadius=new CornerRadius(15),Background=Gold,VerticalAlignment=V.Center};
        icon.Child=Ico("zap",16,AccentInk,1.8);
        Place(grid,icon,0);
        var textHost=new StackPanel{VerticalAlignment=V.Center,Margin=new Thickness(10,0,10,0)};
        var title=Txt(Loc.T("order_clean_banner"),13,Ink,700);
        orderText=Txt("",12,Ink,500);orderText.Margin=new Thickness(0,1,0,0);orderText.Opacity=0.75;
        textHost.Children.Add(title);textHost.Children.Add(orderText);
        Place(grid,textHost,1);
        var actions=Row();actions.VerticalAlignment=V.Center;
        orderDomainBtn=Btn(Txt("",12,Ink,600),"",null,double.NaN,32,16,Clear,ColorOf("#33FFFFFF"));
        orderDomainBtn.Padding=new Thickness(12,0,12,0);orderDomainBtn.Margin=new Thickness(0,0,8,0);
        orderDomainBtn.Visibility=Vis.Collapsed;
        actions.Children.Add(orderDomainBtn);
        orderCleanBtn=Btn(Txt(Loc.T("order_clean_action"),12.5,AccentInk,700),Loc.T("order_clean_action"),SmartCleanup,double.NaN,34,17,Gold,GoldHot);
        orderCleanBtn.Padding=new Thickness(16,0,16,0);orderCleanBtn.Margin=new Thickness(0,0,8,0);
        actions.Children.Add(orderCleanBtn);
        var keep=Btn(Txt(Loc.T("order_clean_left"),12.5,Ink,600),Loc.T("order_clean_left"),()=>{ orderDismissedFor=tabs.Count(t=>!t.Private && !t.IsSettings && t.SpaceId==prefs.CurrentSpaceId); orderBar.Visibility=Vis.Collapsed; },double.NaN,34,17,Clear,Clear);
        keep.Padding=new Thickness(12,0,4,0);
        actions.Children.Add(keep);
        Place(grid,actions,2);
    }

    void RefreshOrderBar() {
        if(closing || orderBar==null || orderText==null) return;
        int threshold=prefs.OrderCleanupThreshold;
        if(threshold<=0 || !prefs.OrderSuggestions) { orderBar.Visibility=Vis.Collapsed; orderDismissedFor=-1; return; }
        int open=tabs.Count(t=>!t.Private && !t.IsSettings && t.SpaceId==prefs.CurrentSpaceId);
        if(open<threshold) { orderBar.Visibility=Vis.Collapsed; orderDismissedFor=-1; return; }
        if(orderDismissedFor==open) { orderBar.Visibility=Vis.Collapsed; return; }
        var plan=SmartCleanupPlan();
        var (dom,domCount)=DomainGroupSuggestion();
        bool showClean=plan.doomed.Count>0;
        bool showDomain=prefs.AutoFolders && dom!=null && domCount>=2;
        if(!showClean && !showDomain) { orderBar.Visibility=Vis.Collapsed; return; }
        if(orderCleanBtn!=null) orderCleanBtn.Visibility=showClean?Vis.Visible:Vis.Collapsed;
        if(showClean) {
            var parts=new List<string>();
            if(plan.dupes>0) parts.Add(plan.dupes+" "+Loc.T("order_dupes"));
            if(plan.sleeping>0) parts.Add(plan.sleeping+" "+Loc.T("order_sleep"));
            if(plan.notToday>0) parts.Add(plan.notToday+" "+Loc.T("order_nottoday"));
            string detail=string.Join(" · ",parts);
            if(prefs.OrderShowFreedMb && plan.mb>0) detail+=" · "+string.Format(Loc.T("order_freed"),plan.mb);
            orderText.Text=detail;
            orderText.Visibility=Vis.Visible;
        } else {
            orderText.Text="";
            orderText.Visibility=Vis.Collapsed;
        }
        if(showDomain) {
            orderDomainBtn.Content=Txt(string.Format(Loc.T("order_domain_group"),dom,domCount),12,Ink,600);
            orderDomainBtn.ToolTip=string.Format(Loc.T("order_domain_group"),dom,domCount);
            orderDomainBtn.Click-=OrderDomainClick;orderDomainBtn.Click+=OrderDomainClick;
            orderDomainBtn.Tag=dom;
            orderDomainBtn.Visibility=Vis.Visible;
        } else orderDomainBtn.Visibility=Vis.Collapsed;
        orderBar.Visibility=Vis.Visible;
    }

    void OrderDomainClick(object s,RoutedEventArgs e) {
        var dom=(s as Button)?.Tag as string;
        if(!string.IsNullOrEmpty(dom)) GroupDomainIntoFolder(dom);
    }

    string LetterFor(Tab t) {
        if(t.IsHome) return "S";
        if(t.IsSettings) return "S";
        var s=(t.Title??"").Trim();
        if(s.Length==0) s=HostOf(t.Url);
        return s.Length>0?s.Substring(0,1).ToUpperInvariant():"?";
    }

    FrameworkElement BuildFolderChip(FolderDef f) {
        var members=FolderMembers(f);
        bool open=expandedFolders.Contains(f.Id);
        var grid=Columns(36,-1,26);
        var stack=new Grid{Width=33,Height=20,VerticalAlignment=V.Center,HorizontalAlignment=H.Left,Margin=new Thickness(2,0,0,0)};
        int i=0;
        foreach(var m in members.Take(2)) {
            var dot=new Border{Width=17,Height=17,CornerRadius=new CornerRadius(9),Background=ColorOf(i==0?f.Color:"#20201D"),
                Margin=new Thickness(i*11,0,0,0),VerticalAlignment=V.Center,HorizontalAlignment=H.Left,BorderBrush=BarBg,BorderThickness=new Thickness(1.6)};
            var lt=Txt(LetterFor(m),9,ColorOf("#FFFFFF"),700);lt.HorizontalAlignment=H.Center;lt.VerticalAlignment=V.Center;dot.Child=lt;
            stack.Children.Add(dot);i++;
        }
        Place(grid,stack,0);
        var row=Row();row.VerticalAlignment=V.Center;
        var nm=Txt(f.Name,12.5,BarInk,600);nm.MaxWidth=110;nm.TextTrimming=TextTrimming.CharacterEllipsis;nm.Margin=new Thickness(2,0,6,0);
        row.Children.Add(nm);
        var cnt=new Border{Background=Gold,CornerRadius=new CornerRadius(9),MinWidth=20,Height=17,VerticalAlignment=V.Center};
        var ct=Txt(members.Count.ToString(),10.5,AccentInk,700);ct.HorizontalAlignment=H.Center;ct.VerticalAlignment=V.Center;cnt.Child=ct;
        row.Children.Add(cnt);
        var arrow=Ico(open?"chevron_up":"chevron_down",12,BarInk,2.2);arrow.Margin=new Thickness(1,0,2,0);row.Children.Add(arrow);
        Place(grid,row,1);
        var close=Btn(Ico("close",12,BarInk,2),Loc.T("order_folder_close"),()=>SaveFolderAndClose(f),23,23,8,Clear,Clear);
        Place(grid,close,2);
        var chip=Box(grid,open?Light:Clear);
        chip.Tag="folder:"+f.Id;
        chip.CornerRadius=new CornerRadius(R(11),R(11),0,0);
        chip.Height=prefs.CompactTabs?33:38;
        chip.Cursor=Cursors.Hand;chip.Padding=new Thickness(6,0,2,0);
        chip.MouseEnter+=(s,e)=>chip.Background=TabHover;
        chip.MouseLeave+=(s,e)=>chip.Background=expandedFolders.Contains(f.Id)?Light:Clear;
        chip.MouseLeftButtonUp+=(s,e)=>{ if(!IsInsideButton(e.OriginalSource as DependencyObject)) ToggleFolderExpand(f); };
        chip.ContextMenu=Menu();
        chip.ContextMenuOpening+=(s,e)=>PopulateFolderMenu(f,chip.ContextMenu);
        chip.AllowDrop=true;
        chip.DragOver+=(s,e)=>{ if(e.Data.GetDataPresent("StenBrowser.Tab") || activeDrag!=null) { e.Effects=DragDropEffects.Move; e.Handled=true; } };
        chip.Drop+=(s,e)=>{
            var payload=(e.Data.GetData("StenBrowser.Tab") as TabDragPayload)??activeDrag;
            if(payload==null) return;
            e.Handled=true;
            if(payload.Source==this) { AssignTabToFolder(payload.Tab,f.Id); payload.Dropped=true; return; }
            if(payload.Source!=null && !payload.Source.closing) {
                payload.Source.SendTabToWindow(payload.Tab,this,tabs.Count);
                var added=tabs[tabs.Count-1];
                AssignTabToFolder(added,f.Id);
                payload.Dropped=true;
            }
        };
        return chip;
    }

    void ToggleFolderExpand(FolderDef f) {
        if(f==null) return;
        PulseFolderChip(f);
        if(expandedFolders.Contains(f.Id)) { CollapseFolderAnimated(f); return; }
        expandedFolders.Clear();
        expandedFolders.Add(f.Id);
        RebuildStrip();
        FadeInFolderMembers(f);
        var members=FolderMembers(f);
        if(members.Count>0 && (current==null || current.FolderId!=f.Id)) Select(members[0]);
    }

    FrameworkElement FindFolderChip(FolderDef f) {
        foreach(var child in strip.Children) if(child is FrameworkElement fe && Equals(fe.Tag,"folder:"+f.Id)) return fe;
        return null;
    }

    void PulseFolderChip(FolderDef f) {
        var chip=FindFolderChip(f); if(chip==null) return;
        var st=chip.RenderTransform as ScaleTransform ?? new ScaleTransform(1,1); chip.RenderTransform=st;
        chip.RenderTransformOrigin=new Point(.5,.5);
        st.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(1,1.13,TimeSpan.FromMilliseconds(110)){AutoReverse=true,EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
        st.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(1,1.13,TimeSpan.FromMilliseconds(110)){AutoReverse=true,EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
    }

    static TranslateTransform EnsureTranslate(FrameworkElement fe) {
        var tt=fe.RenderTransform as TranslateTransform; if(tt!=null) return tt;
        tt=new TranslateTransform(); fe.RenderTransform=tt; return tt;
    }

    void FadeInFolderMembers(FolderDef f) {
        int i=0;
        foreach(var m in FolderMembers(f)) {
            var chip=m.Header; if(chip==null) { i++; continue; }
            double target=chip.Width>0?chip.Width:TargetTabWidth(m);
            m.Animating=true;
            var tt=EnsureTranslate(chip); tt.Y=10;
            chip.Width=0; chip.Opacity=0;
            var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
            var delay=TimeSpan.FromMilliseconds(i*55);
            var w=new DoubleAnimation(0,target,TimeSpan.FromMilliseconds(250)){EasingFunction=ease,BeginTime=delay};
            w.Completed+=(s2,e2)=>{ chip.BeginAnimation(WidthProperty,null); chip.Width=target; m.Animating=false; };
            chip.BeginAnimation(WidthProperty,w);
            chip.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(180)){BeginTime=delay});
            tt.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(10,0,TimeSpan.FromMilliseconds(250)){EasingFunction=ease,BeginTime=delay});
            i++;
        }
    }

    void FadeInTripTabs() {
        int i=0;
        foreach(var child in strip.Children) {
            var fe=child as FrameworkElement; if(fe==null) continue;
            if((fe.Tag as string)?.StartsWith("folder:")==true) continue;
            var tt=EnsureTranslate(fe); tt.Y=8; fe.Opacity=0;
            var delay=TimeSpan.FromMilliseconds(i*40);
            fe.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(190)){BeginTime=delay,EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
            tt.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(8,0,TimeSpan.FromMilliseconds(220)){BeginTime=delay,EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
            i++;
        }
    }

    void CollapseFolderAnimated(FolderDef f) {
        var members=FolderMembers(f).Where(m=>m.Header!=null).ToList();
        if(members.Count==0){expandedFolders.Remove(f.Id);RebuildStrip();return;}
        int remaining=members.Count;
        foreach(var m in members){
            var chip=m.Header; if(chip==null){remaining--;continue;}
            m.Animating=true;
            chip.IsHitTestVisible=false;
            var tt=EnsureTranslate(chip);
            double startW=chip.ActualWidth>0?chip.ActualWidth:(chip.Width>0?chip.Width:TargetTabWidth(m));
            var ease=new CubicEase{EasingMode=EasingMode.EaseIn};
            var w=new DoubleAnimation(startW,0,TimeSpan.FromMilliseconds(190)){EasingFunction=ease};
            var o=new DoubleAnimation(chip.Opacity,0,TimeSpan.FromMilliseconds(150)){EasingFunction=ease};
            var y=new DoubleAnimation(0,8,TimeSpan.FromMilliseconds(190)){EasingFunction=ease};
            w.Completed+=(s2,e2)=>{
                if(--remaining==0){
                    expandedFolders.Clear();
                    foreach(var m2 in members) if(m2.Header!=null){ m2.Header.IsHitTestVisible=true; m2.Header.RenderTransform=null; }
                    foreach(var m2 in members) m2.Animating=false;
                    RebuildStrip();
                    FadeInTripTabs();
                }
            };
            chip.BeginAnimation(WidthProperty,w); chip.BeginAnimation(OpacityProperty,o); tt.BeginAnimation(TranslateTransform.YProperty,y);
        }
    }

    void SaveFolderAndClose(FolderDef f) {
        expandedFolders.Clear();
        var members=FolderMembers(f);
        var urls=members.Where(t=>!t.Private && !t.IsSettings && !string.IsNullOrEmpty(t.Url) && Addresses.Web(t.Url)!=null).Select(t=>t.Url).ToList();
        if(urls.Count>0) f.Urls=urls;
        foreach(var t in members.ToList()) CloseTab(t,false);
        RebuildStrip();
        Dirty();
    }

    void OpenSavedFolder(FolderDef f) {
        var urls=(f.Urls??new List<string>()).ToArray();
        int targetSpace=(f.SpaceId>0 && prefs.Spaces.Any(s=>s.Id==f.SpaceId))?f.SpaceId:prefs.CurrentSpaceId;
        if(targetSpace!=prefs.CurrentSpaceId) SwitchSpace(targetSpace);
        Tab first=null;
        foreach(var url in urls) {
            var target=Addresses.Web(url);
            if(target==null) continue;
            var nt=NewTab(target,false,false,false);
            nt.SpaceId=targetSpace;
            nt.FolderId=f.Id;
            if(first==null)first=nt;
            if(!prefs.LazyRestore) LoadPending(nt);
        }
        if(first!=null)Select(first);
        RebuildStrip();
        Dirty();
    }

    void DissolveFolder(FolderDef f) {
        expandedFolders.Clear();
        foreach(var t in FolderMembers(f)) t.FolderId=0;
        prefs.OrderFolders.Remove(f);
        prefs.OrderRules.RemoveAll(r=>r.FolderId==f.Id);
        RebuildStrip();
        Dirty();
    }

    void PopulateFolderMenu(FolderDef f,ContextMenu m) {
        m.Items.Clear();
        int n=FolderMembers(f).Count;
        bool open=expandedFolders.Contains(f.Id);
        Option(m,Loc.T(open?"order_folder_collapse":"order_folder_all")+" ("+n+")",()=>ToggleFolderExpand(f),"tabs");
        Option(m,Loc.T("order_folder_close"),()=>SaveFolderAndClose(f),"folder");
        Option(m,Loc.T("order_folder_del"),()=>DissolveFolder(f),"trash");
    }

    bool KidsAllows(string url) {
        var sp=prefs.Spaces.FirstOrDefault(s=>s.Id==prefs.CurrentSpaceId);
        if(sp==null || !sp.KidsMode) return true;
        var host=HostOf(url);
        if(host.Length==0) return false;
        foreach(var raw in sp.AllowedDomains) {
            var d=(raw??"").Trim().ToLowerInvariant();
            if(d.StartsWith("*.")) d=d.Substring(2);
            if(d.Length==0) continue;
            if(host==d || host.EndsWith("."+d,StringComparison.Ordinal)) return true;
        }
        return false;
    }

    void ShowKidsBlocked(Tab t,string url) {
        t.IsHome=false;t.IsSettings=false;t.Pending=null;t.Busy=false;
        t.Url=url;t.Title=Loc.T("order_kids_title");
        ResetWeb(t);
        t.Host.Background=Paper;
        var panel=new StackPanel{HorizontalAlignment=H.Center,VerticalAlignment=V.Center,MaxWidth=460};
        var icon=new Border{Width=72,Height=72,CornerRadius=new CornerRadius(36),Background=Gold,HorizontalAlignment=H.Center};
        icon.Child=Ico("shield",34,AccentInk,1.7);
        panel.Children.Add(icon);
        var h=Txt(Loc.T("order_kids_title"),24,Ink,700);h.Margin=new Thickness(0,16,0,6);h.HorizontalAlignment=H.Center;panel.Children.Add(h);
        var p=Txt(Loc.T("order_kids_text"),14,Gray,400);p.TextWrapping=TextWrapping.Wrap;p.TextAlignment=TextAlignment.Center;panel.Children.Add(p);
        var back=Pill(Loc.T("order_kids_back"),Back);back.Margin=new Thickness(0,18,0,0);back.HorizontalAlignment=H.Center;panel.Children.Add(back);
        t.Host.Children.Add(panel);
        t.Host.Visibility=Vis.Visible;
        Update(t);
    }

    internal void CycleSpace(int dir) {
        var list=prefs.Spaces;
        if(list.Count<=1) return;
        int i=list.FindIndex(s=>s.Id==prefs.CurrentSpaceId);
        if(i<0) i=0;
        i=(i+dir+list.Count)%list.Count;
        SwitchSpace(list[i].Id);
    }

    void CreateSpace() {
        int id=prefs.Spaces.Count==0?1:prefs.Spaces.Max(s=>s.Id)+1;
        string custom=(orderModalSpaceName??"").Trim();
        var sp=new SpaceDef{Id=id,Name=custom.Length>0?custom:Loc.T("order_space_new")+" "+(prefs.Spaces.Count+1),
            Emoji=string.IsNullOrEmpty(orderModalEmoji)?"✨":orderModalEmoji,Color=string.IsNullOrEmpty(orderModalColor)?"#3B8FF5":orderModalColor,
            AppTheme=prefs.AppTheme,AccentIndex=prefs.AccentIndex,Theme=prefs.Theme,CustomWallpaper=prefs.CustomWallpaper??"",Engine=prefs.Engine};
        sp.Pins=prefs.Spaces.Count==0?prefs.Pins:prefs.Pins.Select(p=>new Link(p.Name,p.Url,p.Kind)).ToList();
        prefs.Spaces.Add(sp);
        if(prefs.Spaces.Count==1) {
            foreach(var t in tabs) if(t.SpaceId==0) t.SpaceId=sp.Id;
            foreach(var f in prefs.OrderFolders) if(f.SpaceId==0) f.SpaceId=sp.Id;
        }
        Dirty();
        SwitchSpace(sp.Id);
    }

    internal void SwitchSpace(int id) {
        if(id==prefs.CurrentSpaceId) { CloseOrderSpaces(); return; }
        var old=prefs.Spaces.FirstOrDefault(s=>s.Id==prefs.CurrentSpaceId);
        if(old!=null) { old.Pins=prefs.Pins;old.AppTheme=prefs.AppTheme;old.AccentIndex=prefs.AccentIndex;old.Theme=prefs.Theme;old.CustomWallpaper=prefs.CustomWallpaper;old.Engine=prefs.Engine; }
        var sp=prefs.Spaces.FirstOrDefault(s=>s.Id==id);
        if(sp==null) return;
        expandedFolders.Clear();
        prefs.CurrentSpaceId=sp.Id;
        prefs.Pins=sp.Pins;
        prefs.AppTheme=sp.AppTheme;prefs.AccentIndex=sp.AccentIndex;
        prefs.Theme=sp.Theme;prefs.CustomWallpaper=sp.CustomWallpaper??"";prefs.Engine=sp.Engine;
        ApplyTheme(true);
        RefreshHomes();
        RebuildStrip();
        var visible=tabs.Where(t=>!t.Closed && t.SpaceId==prefs.CurrentSpaceId).ToList();
        if(visible.Count==0) NewTab(null,false,true);
        else if(current!=null && visible.Contains(current)) Select(current,false);
        else Select(visible.OrderByDescending(t=>t.LastActive).First());
        if(screen!="") PanelFor("");
        Dirty();
        CloseOrderSpaces();
    }

    void ToggleOrderSpaces() {
        if(spacesWindow!=null) { CloseOrderSpaces(); return; }
        ShowOrderSpaces();
    }

    void CloseOrderSpaces() {
        if(spacesWindow!=null) spacesWindow.Close();
    }

    void ReshowOrderSpaces() {
        var card=BuildOrderSpacesCard();
        if(spacesWindow!=null && spacesWindow.IsVisible) { spacesWindow.UpdateCard(card); return; }
        spacesWindow=new OrderSpacesWindow(this,card);
        spacesWindow.Closed+=OrderSpacesClosed;
        spacesWindow.Show();
    }

    void OrderSpacesClosed(object s,EventArgs e) {
        if(spacesWindow==s) {
            spacesWindow=null;
            orderModalSpaceName="";orderModalEmoji="✨";orderModalColor="#3B8FF5";
            emojiPicker=null;colorPicker=null;
        }
    }

    internal int OrderSpaceCount => prefs.Spaces.Count;
    internal int OrderSpaceId(int index) => prefs.Spaces[index].Id;

    void SetTorEngine(int engine) {
        prefs.TorEngine=engine;
        torWindow?.RefreshHome();
        if(settingsTab=="tor" || !string.IsNullOrWhiteSpace(settingsQuery)) RerenderActiveSettings();
        Dirty();
    }

    internal void ShowTorSettings() {
        if(WindowState==WindowState.Minimized) WindowState=WindowState.Normal;
        Activate();
        OpenSettingsTab("tor");
    }

    void OpenTorWindow() {
        if(torWindow!=null) {
            if(torWindow.WindowState==WindowState.Minimized)torWindow.WindowState=WindowState.Normal;
            torWindow.Activate();
            torWindow.ConnectIfAutomatic();
            return;
        }
        torWindow=new TorWindow(this,prefs);
        torWindow.Closed+=(s2,e2)=>{ if(torWindow==s2) torWindow=null; };
        torWindow.Show();
    }

    void PaintOrderPickers() {
        if(emojiPicker!=null) {
            foreach(var b in emojiPicker.Children.OfType<Button>()) {
                bool on=(b.Tag as string)==orderModalEmoji;
                b.Background=on?Gold:Clear;
            }
        }
        if(colorPicker!=null) {
            foreach(var b in colorPicker.Children.OfType<Border>()) {
                bool on=(b.Tag as string)==orderModalColor;
                b.BorderBrush=on?Ink:Clear;
                b.BorderThickness=new Thickness(on?2.5:2);
            }
        }
    }

    Border BuildSpaceCard(SpaceDef sp,int hotkey) {
        bool current=sp.Id==prefs.CurrentSpaceId;
        var card=new Border{Width=196,Height=150,Margin=new Thickness(0,0,12,12),Cursor=Cursors.Hand,
            BorderBrush=current?Gold:Quiet,BorderThickness=new Thickness(current?2:1),
            CornerRadius=new CornerRadius(R(14)),Background=Surface,SnapsToDevicePixels=true};
        var col=new StackPanel();
        var vis=new Grid{Height=64};
        var visBg=new Border{CornerRadius=new CornerRadius(R(13),R(13),0,0),
            Background=new LinearGradientBrush(HexColor(sp.Color),HexColor("#20201D"),new Point(0,0),new Point(1,1))};
        vis.Children.Add(visBg);
        var emoji=Txt(string.IsNullOrEmpty(sp.Emoji)?"✨":sp.Emoji,30,ColorOf("#FFFFFF"),400);emoji.Margin=new Thickness(14,6,0,0);emoji.HorizontalAlignment=H.Left;emoji.VerticalAlignment=V.Center;
        vis.Children.Add(emoji);
        if(hotkey>0 && hotkey<=9) {
            var kbd=new Border{Width=22,Height=22,CornerRadius=new CornerRadius(6),Background=ColorOf("#2EFFFFFF"),HorizontalAlignment=H.Right,VerticalAlignment=V.Top,Margin=new Thickness(0,9,9,0)};
            var kt=Txt(hotkey.ToString(),11,ColorOf("#FFFFFF"),700);kt.HorizontalAlignment=H.Center;kt.VerticalAlignment=V.Center;kbd.Child=kt;
            vis.Children.Add(kbd);
        }
        col.Children.Add(vis);
        var body=new StackPanel{Margin=new Thickness(12,8,12,8)};
        var nameRow=Row();
        var nm=Txt(sp.Name,13,Ink,700);nm.VerticalAlignment=V.Center;nm.TextTrimming=TextTrimming.CharacterEllipsis;nm.MaxWidth=140;
        nameRow.Children.Add(nm);
        if(current){var tag=Txt("  · "+Loc.T("order_space_current"),10.5,Ink,700);tag.VerticalAlignment=V.Center;nameRow.Children.Add(tag);}
        body.Children.Add(nameRow);
        int openTabs=tabs.Count(t=>!t.Closed && t.SpaceId==sp.Id && t.FolderId==0);
        int folders=tabs.Where(t=>!t.Closed && t.SpaceId==sp.Id && t.FolderId!=0).Select(t=>t.FolderId).Distinct().Count()
            + prefs.OrderFolders.Count(f=>f.SpaceId==sp.Id && f.Urls.Count>0 && FolderMembers(f).Count==0);
        var meta=Txt(openTabs+" · "+folders+"  📁",11,HintInk,400);meta.Margin=new Thickness(0,3,0,0);
        body.Children.Add(meta);
        if(sp.KidsMode){var kb=Txt(Loc.T("order_kid_toggle"),9.5,Gray,600);kb.TextTrimming=TextTrimming.CharacterEllipsis;kb.Margin=new Thickness(0,4,0,0);kb.MaxWidth=170;body.Children.Add(kb);}
        col.Children.Add(body);
        card.Child=col;
        var spaceId=sp.Id;
        card.MouseLeftButtonUp+=(s,e)=>SwitchSpace(spaceId);
        return card;
    }

    FrameworkElement BuildOrderSpacesCard() {
        var col=new StackPanel();
        var head=Columns(36,-1,32);
        var iconDot=new Border{Width=34,Height=34,CornerRadius=new CornerRadius(17),Background=Gold,VerticalAlignment=V.Center};
        iconDot.Child=Ico("planet",18,AccentInk,1.7);
        Place(head,iconDot,0);
        var tt=new StackPanel{VerticalAlignment=V.Center,Margin=new Thickness(12,0,12,0)};
        var h=Txt(Loc.T("order_modal_title"),21,Ink,800);tt.Children.Add(h);
        var s2=Txt(Loc.T("order_modal_sub"),12,HintInk,400);s2.Margin=new Thickness(0,2,0,0);tt.Children.Add(s2);
        Place(head,tt,1);
        var x=Btn(Ico("close",15,Ink,2),Loc.T("close_app"),CloseOrderSpaces,30,30,10,Clear,Clear);
        Place(head,x,2);
        col.Children.Add(head);
        if(prefs.Spaces.Count>0) {
            var wrap=new WrapPanel{Margin=new Thickness(0,18,0,0)};
            int hotkey=0;
            foreach(var sp in prefs.Spaces) { hotkey++; wrap.Children.Add(BuildSpaceCard(sp,hotkey)); }
            col.Children.Add(new ScrollViewer{Content=wrap,MaxHeight=320,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        } else {
            var empty=new StackPanel{Margin=new Thickness(0,26,0,16),HorizontalAlignment=H.Center};
            var planetBig=new Border{Width=84,Height=84,CornerRadius=new CornerRadius(42),Background=Gold,HorizontalAlignment=H.Center};
            planetBig.Child=Ico("planet",40,AccentInk,1.6);
            empty.Children.Add(planetBig);
            var eh=Txt(Loc.T("order_spaces_empty"),17,Ink,700);eh.HorizontalAlignment=H.Center;eh.Margin=new Thickness(0,14,0,4);empty.Children.Add(eh);
            var es=Txt(Loc.T("order_spaces_empty_sub"),12.5,Gray,400);es.TextWrapping=TextWrapping.Wrap;es.MaxWidth=420;es.TextAlignment=TextAlignment.Center;es.HorizontalAlignment=H.Center;empty.Children.Add(es);
            col.Children.Add(empty);
        }
        var namePlate=InputBox(Loc.T("order_space_new"),out var spaceNameBox);
        namePlate.Margin=new Thickness(0,18,0,0);
        spaceNameBox.Text=orderModalSpaceName??"";
        spaceNameBox.TextChanged+=(s,e)=>orderModalSpaceName=spaceNameBox.Text;
        col.Children.Add(namePlate);
        var iconLbl=Txt(Loc.T("order_space_icon").ToUpperInvariant(),11,HintInk,700);iconLbl.Margin=new Thickness(2,12,0,5);col.Children.Add(iconLbl);
        emojiPicker=new WrapPanel{Margin=new Thickness(0,0,0,2)};
        foreach(var em in SpaceEmojis) {
            var e3=em;
            var btn=Btn(Txt(e3,20,Ink,400),e3,()=>{orderModalEmoji=e3;PaintOrderPickers();},42,40,10,Clear,QuietHover);
            btn.Tag=e3;
            emojiPicker.Children.Add(btn);
        }
        col.Children.Add(emojiPicker);
        var colorLbl=Txt(Loc.T("order_space_color").ToUpperInvariant(),11,HintInk,700);colorLbl.Margin=new Thickness(2,10,0,5);col.Children.Add(colorLbl);
        colorPicker=new WrapPanel{Margin=new Thickness(0,0,0,4)};
        foreach(var c in SpaceColors) {
            var c2=c;
            var sw=new Border{Width=30,Height=30,CornerRadius=new CornerRadius(15),Background=ColorOf(c2),Margin=new Thickness(0,0,10,8),Cursor=Cursors.Hand,Tag=c2,BorderBrush=Clear,BorderThickness=new Thickness(2)};
            sw.MouseLeftButtonUp+=(s,e)=>{orderModalColor=c2;PaintOrderPickers();};
            colorPicker.Children.Add(sw);
        }
        col.Children.Add(colorPicker);
        var create=Btn(Txt("＋  "+Loc.T("order_space_create"),13.5,Ink,600),Loc.T("order_space_create"),CreateSpace,double.NaN,42,12,Surface,QuietHover);
        create.HorizontalAlignment=H.Stretch;create.HorizontalContentAlignment=H.Center;create.Margin=new Thickness(0,2,0,0);
        col.Children.Add(create);
        var saved=prefs.OrderFolders.Where(f=>f.SpaceId==prefs.CurrentSpaceId && FolderMembers(f).Count==0 && f.Urls.Count>0).ToList();
        if(saved.Count>0) {
            var lbl=Txt(Loc.T("order_saved_folders").ToUpperInvariant(),11,HintInk,700);lbl.Margin=new Thickness(2,14,0,6);col.Children.Add(lbl);
            foreach(var f in saved) {
                var folder=f;
                var row=Columns(24,-1,30,30);row.Margin=new Thickness(0,0,0,6);
                var fv=new Border{Width=20,Height=20,CornerRadius=new CornerRadius(6),Background=ColorOf(folder.Color),VerticalAlignment=V.Center};
                var fg=Ico("folder",12,ColorOf("#FFFFFF"),1.6);fv.Child=fg;Place(row,fv,0);
                var nm=Txt(folder.Name+"  ·  "+folder.Urls.Count,12.5,Ink,500);nm.VerticalAlignment=V.Center;nm.Margin=new Thickness(8,0,8,0);nm.TextTrimming=TextTrimming.CharacterEllipsis;nm.MaxWidth=360;
                Place(row,nm,1);
                var open=Btn(Ico("play",13,Ink,1.6),Loc.T("order_folder_all"),()=>{OpenSavedFolder(folder);CloseOrderSpaces();},30,26,7,Clear,Clear);
                Place(row,open,2);
                var del=Btn(Ico("trash",13,Ink,1.6),Loc.T("order_folder_del"),()=>{prefs.OrderFolders.Remove(folder);prefs.OrderRules.RemoveAll(r=>r.FolderId==folder.Id);Dirty();ReshowOrderSpaces();},30,26,7,Clear,Clear);
                Place(row,del,3);
                col.Children.Add(row);
            }
        }
        var hint=Txt(Loc.T("order_hint"),10.5,HintInk,400);hint.Margin=new Thickness(0,14,0,0);hint.HorizontalAlignment=H.Center;col.Children.Add(hint);
        PaintOrderPickers();
        var card=new Border{Background=Paper,Padding=new Thickness(22)};
        card.Child=new ScrollViewer{Content=col,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        return card;
    }

    void ShowOrderSpaces() {
        CloseOrderSpaces();
        var card=BuildOrderSpacesCard();
        spacesWindow=new OrderSpacesWindow(this,card);
        spacesWindow.Closed+=OrderSpacesClosed;
        spacesWindow.Show();
    }

    void Split() {
        if(right!=null){left=right=null;ShowPages();return;}
        var otherPool=tabs.Where(t=>!t.Closed && t.SpaceId==prefs.CurrentSpaceId && t.FolderId==0).ToList();
        var other=otherPool.Count>1?otherPool[(otherPool.IndexOf(current)+otherPool.Count-1)%otherPool.Count]:NewTab(null,current.Private,false);
        SetSplit(current,other);
    }
    void SetSplit(Tab a,Tab b) {
        if(a==b)return;
        if(screen!="")PanelFor("");
        left=a;right=b;
        pages.ColumnDefinitions[0].Width=new GridLength(1,GridUnitType.Star);
        pages.ColumnDefinitions[2].Width=new GridLength(1,GridUnitType.Star);
        Select(b);
    }
    void Select(Tab t,bool takeFocus=true) {
        if(t==null||t.Closed||closing)return;
        if(t.FolderId!=0 && !expandedFolders.Contains(t.FolderId)) { t.FolderId=0; RebuildStrip(); }
        bool changedTab=t!=current;
        if(right!=null && t!=left && t!=right)left=right=null;
        if(changedTab && mediaScreen) {mediaScreen=false;Full(false);}
        if(changedTab)HideMatches();
        current=t;typing=false;
        t.LastActive=DateTime.UtcNow.Ticks;
        if(t.Sleeping && t.Core!=null) { try { t.Core.Resume(); } catch {} t.Sleeping=false; }
        if(prefs.MuteBackgroundTabs) {
            foreach(var other in tabs) if(other.Core!=null) other.Core.IsMuted=(other!=t && other!=left && other!=right) || other.Muted;
        }
        if(screen=="tabs")PanelFor("");
        ShowPages();LoadPending(t);FitTabs();
        if(screen=="devtools") SyncDevToolsHost();
        if(changedTab && IsLoaded && !t.IsHome && !t.IsSettings && t.Web==null) UI.FadeIn(t.Host,150);
        t.Header?.BringIntoView();Dirty();
        if(takeFocus && !t.Host.IsKeyboardFocusWithin && t.Host.IsVisible)ContentFocus();
    }
    void ShowPages() {
        bool both=right!=null;
        pages.ColumnDefinitions[1].Width=new GridLength(both?5:0);
        if(!both) {pages.ColumnDefinitions[0].Width=new GridLength(1,GridUnitType.Star);pages.ColumnDefinitions[2].Width=new GridLength(0);}
        pages.ColumnDefinitions[0].MinWidth=pages.ColumnDefinitions[2].MinWidth=both?Math.Min(280,Math.Max(100,(body.ActualWidth-(screen==""?0:sidebar.Width)-16)*.45)):0;
        foreach(var tab in tabs) {
            bool show=tab==current || (both && (tab==left||tab==right));
            Grid.SetColumn(tab.Host,tab==right?2:0);
            if(show && tab.IsHome && tab.Home==null) BuildHome(tab);
            tab.Host.Visibility=show?Vis.Visible:Vis.Collapsed;
            if(show && tab.Pending!=null)LoadPending(tab);
            PaintTab(tab);
        }
        split.Background=both?Gold:Clear;
        split.Content=Ico("split",19,both?AccentInk:Ink);
        split.ToolTip=both?Loc.T("exit_split")+"  ·  Ctrl+Shift+S":Loc.T("split")+"  ·  Ctrl+Shift+S";
        Sync();
    }
    void Sync() {
        var t=current;if(t==null||t.Closed)return;
        string displayTitle=t.IsHome?(t.Private?Loc.T("private_tab"):Loc.T("new_tab")):t.IsSettings?Loc.T("settings"):t.Title;
        Title=displayTitle+" — StenBrowser";
        if(!typing)address.Text=DisplayUrl(t);
        bool valid=!t.IsSettings && Addresses.Web(t.Url)!=null;
        bool marked=valid && prefs.Marks.Any(m=>m.Url==t.Url);
        star.IsEnabled=valid;star.Content=marked?Vector(Shapes["star"],20,ColorOf("#E7A700")):Ico("star",19,Ink);
        star.ToolTip=marked?Loc.T("bookmark_rm_tip")+"  ·  Ctrl+D":Loc.T("bookmark_tip")+"  ·  Ctrl+D";
        bool isFile=t.Url.StartsWith("file://",StringComparison.OrdinalIgnoreCase);
        indicator.Content=Ico(t.IsSettings?"tune":t.Private?"private":t.IsHome?"search":isFile?"file":t.Url.StartsWith("https://")?"lock":"info",17,Gray);
        indicator.ToolTip=t.IsSettings?Loc.T("settings_tip"):t.Private?Loc.T("private_tab"):t.IsHome?Loc.T("search_tip"):isFile?Loc.T("local_file_tip"):t.Url.StartsWith("https://")?Loc.T("https_tip"):Loc.T("check_url_tip");
        back.IsEnabled=t.Core?.CanGoBack==true || (!t.IsHome && !t.IsSettings);
        forward.IsEnabled=t.Core?.CanGoForward==true||t.BackFromHome!=null;
        reload.Content=Ico(t.Busy?"close":"reload",19,Ink);
        reload.ToolTip=t.Busy?Loc.T("stop"):Loc.T("reload")+"  ·  Ctrl+R";
        UpdateLoadingBar(t.Busy);
        PaintTab(t);
    }

    // --- Navigation & Local Files ---
    void Back() {
        if(current.Core?.CanGoBack==true)current.Core.GoBack();
        else if(current.IsSettings){current.IsSettings=false;SetHome(current);}
        else if(!current.IsHome){string old=current.Url;ResetWeb(current);SetHome(current);current.BackFromHome=old;Sync();}
    }
    void Forward() {
        if(current.Core?.CanGoForward==true)current.Core.GoForward();
        else if(current.BackFromHome!=null)GoUser(current,current.BackFromHome);
    }
    void Reload() {
        var t=current;
        if(t.Busy){t.Core?.Stop();return;}
        if(t.IsSettings){BuildSettingsPage(t);return;}
        if(t.IsHome){ContentFocus();return;}
        if(t.AllowLocal && Addresses.LocalPath(t.Url)!=null) OpenLocalFile(Addresses.LocalPath(t.Url),false,t);
        else if(t.Core!=null)t.Core.Reload();
        else Go(t,t.Url);
    }
    void GoHome(Tab t) {
        var custom=Addresses.Web(prefs.HomeUrl);
        if(custom!=null) { Go(t,custom); return; }
        Home(t);
    }
    void Home(Tab t) {
        if(t.IsHome){ContentFocus();return;}
        t.AllowLocal=false;t.IsSettings=false;
        if(t.Core!=null){t.Core.Stop();t.Core.Navigate("about:blank");}
        else {ResetWeb(t);SetHome(t);}
    }
    void ResetWeb(Tab t) {
        CloseTabDevTools(t);
        if(t.Web!=null){var old=t.Web;t.Web=null;t.Host.Children.Remove(old);old.Dispose();}
        t.Host.Children.Clear();t.Home=null;t.Time=t.Date=t.Greeting=null;t.Query=null;t.Busy=t.Audio=t.Sleeping=false;
    }
    void SetHome(Tab t) {
        t.IsHome=true;t.IsSettings=false;t.AllowLocal=false;t.Busy=false;t.Sleeping=false;
        t.Title=t.Private?"Приватная вкладка":"Новая вкладка";t.Url="";t.Icon=null;
        if(t.Web!=null)t.Web.Visibility=Vis.Collapsed;
        BuildHome(t);t.Home.Visibility=Vis.Visible;t.Query.Clear();
        Update(t);if(current==t){typing=false;Sync();ContentFocus();}
    }
    void Update(Tab t) {if(t.Closed||closing)return;if(t==current)Sync();else PaintTab(t);Dirty();}
    void ShowWeb(Tab t) {
        t.IsHome=false;t.IsSettings=false;
        if(t.Home!=null) {t.Host.Children.Remove(t.Home);t.Home=null;t.Query=null;t.Time=t.Date=t.Greeting=null;}
        if(t.Web!=null)t.Web.Visibility=Vis.Visible;
    }

    void PickAndOpenFiles() {
        var dlg=new OpenFileDialog {
            Title="Открыть файл в StenBrowser",
            Multiselect=true,
            CheckFileExists=true,
            Filter="Все поддерживаемые|*.html;*.htm;*.xhtml;*.mhtml;*.pdf;*.txt;*.md;*.csv;*.log;*.json;*.xml;*.svg;*.png;*.jpg;*.jpeg;*.gif;*.webp;*.bmp;*.ico;*.avif;*.mp4;*.webm;*.ogg;*.mp3;*.wav;*.m4a|"
                  +"Веб-страницы (*.html;*.htm)|*.html;*.htm;*.xhtml;*.mhtml|"
                  +"Документы PDF (*.pdf)|*.pdf|"
                  +"Изображения|*.png;*.jpg;*.jpeg;*.gif;*.webp;*.bmp;*.svg;*.ico;*.avif|"
                  +"Видео и аудио|*.mp4;*.webm;*.ogg;*.ogv;*.mp3;*.wav;*.m4a;*.aac;*.flac|"
                  +"Текст и данные|*.txt;*.md;*.csv;*.log;*.json;*.xml|"
                  +"Все файлы (*.*)|*.*"
        };
        if(dlg.ShowDialog(this)!=true)return;
        bool openInNew=prefs.OpenFilesInNewTab || dlg.FileNames.Length>1 || (!current.IsHome && !current.IsSettings);
        for(int i=0;i<dlg.FileNames.Length;i++) {
            OpenLocalFile(dlg.FileNames[i],openInNew || i>0,openInNew?null:current);
        }
    }

    Tab OpenStartupArgs(string[] args) {
        if(args==null || args.Length==0) return null;
        Tab last=null;
        foreach(var rawArg in args) {
            string arg=(rawArg??"").Trim().Trim('"');
            if(arg.Length==0 || arg.StartsWith("-")) continue;

            // 1. file:// URI or absolute/UNC local path
            string localUri=Addresses.LocalFile(arg);
            string localPath=localUri!=null?Addresses.LocalPath(localUri):null;

            // 2. Relative file path (e.g. ".\index.html" or "doc.pdf")
            if(localPath==null) {
                try {
                    string full=Path.GetFullPath(arg);
                    if(File.Exists(full)) localPath=full;
                } catch {}
            }

            if(localPath!=null) {
                // Support Windows .url Internet Shortcut files
                if(string.Equals(Path.GetExtension(localPath),".url",StringComparison.OrdinalIgnoreCase)) {
                    try {
                        foreach(var line in File.ReadAllLines(localPath)) {
                            if(line.StartsWith("URL=",StringComparison.OrdinalIgnoreCase)) {
                                var target=Addresses.Web(line.Substring(4).Trim());
                                if(target!=null) { last=NewTab(target,false,true); break; }
                            }
                        }
                        continue;
                    } catch {}
                }
                var opened=OpenLocalFile(localPath,true);
                if(opened!=null) last=opened;
                continue;
            }

            // 3. Direct web URL (http://, https://, etc.)
            string webUrl=Addresses.Web(arg);
            if(webUrl!=null) {
                last=NewTab(webUrl,false,true);
            }
        }
        return last;
    }

    Tab OpenLocalFile(string path,bool inNewTab=true,Tab target=null,int insertAt=-1) {
        if(string.IsNullOrWhiteSpace(path))return null;
        try { path=Path.GetFullPath(path); } catch { return null; }
        if(!File.Exists(path)) {
            MessageBox.Show(this,"Файл не найден:\n"+path,Loc.T("open_file"),MessageBoxButton.OK,MessageBoxImage.Warning);
            return null;
        }
        var t=inNewTab?NewTab(null,current?.Private??false,true,false,insertAt):(target??current);
        if(t==null || t.Closed)return null;
        string uri=new Uri(path).AbsoluteUri;
        t.BackFromHome=null;t.AllowLocal=true;t.IsHome=false;t.IsSettings=false;t.Url=uri;t.Title=Path.GetFileName(path);t.Icon=null;
        if(t==current) {HideMatches();typing=false;Keyboard.ClearFocus();}
        if(!Addresses.IsBrowserFile(path)) {
            FileCardPage(t,path);
            return t;
        }
        NavigateLocalUri(t,uri);
        return t;
    }

    async void NavigateLocalUri(Tab t,string uri) {
        t.Busy=true;ShowWeb(t);Update(t);
        try {
            if(t.Web!=null && t.Core==null) return;
            if(t.Web==null)t.Host.Children.Clear();
            var w=await Init(t);
            if(w==null || t.Closed || t.Web!=w || closing)return;
            w.CoreWebView2.Navigate(uri);
            if(t==current && !typing)w.Focus();
        } catch(Exception ex){
            if(WebView2Gate.IsWebView2Error(ex)) { environment=null; if(!closing&&!t.Closed&&!t.IsHome) ErrorPage(t,"Не найден или повреждён Microsoft Edge WebView2 Runtime (0x80070002).",true); }
            else if(!closing&&!t.Closed&&!t.IsHome) ErrorPage(t,ex.GetBaseException().Message);
        }
    }

    void FileCardPage(Tab t,string path) {
        ResetWeb(t);t.IsHome=false;t.IsSettings=false;t.AllowLocal=true;t.Url=new Uri(path).AbsoluteUri;t.Title=Path.GetFileName(path);t.Icon=null;
        var info=new FileInfo(path);
        var card=new StackPanel{Width=460,VerticalAlignment=V.Center,HorizontalAlignment=H.Center};
        card.Children.Add(Box(Ico("file",38,AccentInk,1.8),Gold,20,18));
        ((Border)card.Children[0]).HorizontalAlignment=H.Center;
        var title=TxtCentered(info.Name,22,Ink);title.Margin=new Thickness(0,18,0,6);title.TextWrapping=TextWrapping.Wrap;title.TextAlignment=TextAlignment.Center;card.Children.Add(title);
        var meta=Txt(Addresses.FormatSize(info.Length)+"  ·  изменён "+info.LastWriteTime.ToString("dd.MM.yyyy HH:mm"),13.5,Gray);meta.HorizontalAlignment=H.Center;card.Children.Add(meta);
        var full=Txt(path,12.5,HintInk);full.TextWrapping=TextWrapping.Wrap;full.TextAlignment=TextAlignment.Center;full.Margin=new Thickness(0,10,0,22);card.Children.Add(full);
        var row=Row();row.HorizontalAlignment=H.Center;
        row.Children.Add(Pill(Loc.T("open_in_app"),()=>{
            try {Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
            catch(Exception ex){MessageBox.Show(this,ex.Message,"StenBrowser");}
        },true));
        var showBtn=Pill(Loc.T("show_folder"),()=>{
            try {Process.Start(new ProcessStartInfo("explorer.exe","/select,\""+path+"\""){UseShellExecute=false});}catch{}
        });
        showBtn.Margin=new Thickness(8,0,0,0);row.Children.Add(showBtn);
        card.Children.Add(row);
        var asText=Btn(Txt(Loc.T("try_open_in_browser"),13,Gray,500),Loc.T("open_in_new_tab"),()=>NavigateLocalUri(t,new Uri(path).AbsoluteUri),double.NaN,32,8);
        asText.HorizontalAlignment=H.Center;asText.Margin=new Thickness(0,12,0,0);card.Children.Add(asText);
        t.Host.Children.Add(Box(card,Paper));
        UI.FadeIn(card,220,12);
        Update(t);
    }

    void GoUser(Tab t,string input) {
        if(t==null || t.Closed)return;
        string trimmed=(input??"").Trim();
        if(trimmed.Equals("sten://settings",StringComparison.OrdinalIgnoreCase) || trimmed.Equals("about:preferences",StringComparison.OrdinalIgnoreCase) || trimmed.Equals("chrome://settings",StringComparison.OrdinalIgnoreCase)) {
            OpenSettingsTab();return;
        }
        string local=Addresses.LocalFile(trimmed);
        if(local!=null) { OpenLocalFile(Addresses.LocalPath(local),false,t); return; }
        Go(t,trimmed);
    }

    Task<CoreWebView2Environment> GetEnvironment() {
        if(environment==null || environment.IsFaulted) {
            var argsList=new List<string>();
            if(!prefs.HardwareAcceleration) argsList.Add("--disable-gpu");
            if(prefs.DiskCacheMb>0) argsList.Add("--disk-cache-size="+(prefs.DiskCacheMb*1024L*1024L));
            var options=new CoreWebView2EnvironmentOptions {
                Language=Loc.CultureFor(prefs.Language),
                AdditionalBrowserArguments=argsList.Count>0?string.Join(" ",argsList):null
            };
            try { options.AreBrowserExtensionsEnabled=true; } catch {}
            environment=CoreWebView2Environment.CreateAsync(null,Path.Combine(Boot.Root,"Sites"),options);
        }
        return environment;
    }

    async Task<WebView2> Init(Tab t) {
        if(t.Web!=null)return t.Web;
        var w=new WebView2{DefaultBackgroundColor=UI.IsDark?System.Drawing.Color.FromArgb(23,24,21):System.Drawing.Color.White};
        t.Web=w;t.Host.Children.Add(w);
        var env=await GetEnvironment();
        if(t.Closed || t.Web!=w || closing)return null;
        var opts=env.CreateCoreWebView2ControllerOptions();opts.IsInPrivateModeEnabled=t.Private;
        opts.ProfileName=t.Private?"Private":"Default";
        await w.EnsureCoreWebView2Async(env,opts);
        if(t.Closed || t.Web!=w || closing)return null;
        if(t.Zoom!=1) w.ZoomFactor=t.Zoom;
        Wire(t,w);return w;
    }

    void ApplyWebSettings(Tab t) {
        if(t?.Web==null)return;
        t.Web.DefaultBackgroundColor=UI.IsDark?System.Drawing.Color.FromArgb(23,24,21):System.Drawing.Color.White;
        var c=t.Core;if(c==null)return;
        c.Settings.IsWebMessageEnabled=false;c.Settings.AreHostObjectsAllowed=false;
        c.Settings.IsStatusBarEnabled=prefs.StatusBar;
        c.Settings.IsZoomControlEnabled=true;
        c.Settings.IsScriptEnabled=prefs.EnableScripts;
        // Keep Chromium's native shortcut/menu trigger disabled so F12 / Ctrl+Shift+I / Inspect
        // open the REAL Edge DevTools inside our docked Win32 SetParent side panel instead of a stray popup.
        c.Settings.AreDevToolsEnabled=false;
        c.Settings.IsGeneralAutofillEnabled=!t.Private && prefs.Autofill;
        c.Settings.IsPasswordAutosaveEnabled=!t.Private && prefs.SavePasswords;
        c.IsMuted=t.Muted || (prefs.MuteBackgroundTabs && t!=current && t!=left && t!=right);
        try {
            c.Profile.PreferredColorScheme=prefs.AppTheme==1?CoreWebView2PreferredColorScheme.Dark:
                prefs.AppTheme==2?CoreWebView2PreferredColorScheme.Auto:CoreWebView2PreferredColorScheme.Light;
        } catch {}
        try {
            c.Profile.PreferredTrackingPreventionLevel=(CoreWebView2TrackingPreventionLevel)prefs.TrackingLevel;
        } catch {}
    }

    void ApplyAllWebSettings() {
        foreach(var win in OpenWindows.ToArray())
            foreach(var t in win.tabs) win.ApplyWebSettings(t);
    }

    async void Go(Tab t,string input) {
        if(t==null || t.Closed)return;
        string url=Addresses.Resolve(input,prefs.Engine,prefs.CustomSearchUrl);if(url==null)return;
        t.BackFromHome=null;t.AllowLocal=false;t.IsSettings=false;t.Sleeping=false;t.Title="Загрузка…";t.Url=url;t.Busy=true;t.Icon=null;
        if(t==current) {HideMatches();typing=false;Keyboard.ClearFocus();}
        ShowWeb(t);Update(t);
        try {
            if(t.Web!=null && t.Core==null) return;
            if(t.Web==null)t.Host.Children.Clear();
            var w=await Init(t);
            if(w==null || t.Closed || t.Web!=w || closing)return;
            w.CoreWebView2.Navigate(t.Url);
            if(t==current && !typing)w.Focus();
        } catch(Exception ex){
            if(WebView2Gate.IsWebView2Error(ex)) { environment=null; if(!closing&&!t.Closed&&!t.IsHome) ErrorPage(t,"Не найден или повреждён Microsoft Edge WebView2 Runtime (0x80070002).",true); }
            else if(!closing&&!t.Closed&&!t.IsHome) ErrorPage(t,ex.GetBaseException().Message);
        }
    }

    void ErrorPage(Tab t,string details,bool offerWebView2Install=false) {
        ResetWeb(t);t.Title=Loc.T("error_open_page");t.IsHome=false;t.IsSettings=false;t.Icon=null;
        var list=new StackPanel{Width=460,VerticalAlignment=V.Center,HorizontalAlignment=H.Center};
        list.Children.Add(Brand(50));
        var title=TxtCentered(t.Title,22,Ink);title.Margin=new Thickness(0,16,0,6);list.Children.Add(title);
        var hint=Txt(details,14,Gray);hint.TextWrapping=TextWrapping.Wrap;hint.TextAlignment=TextAlignment.Center;list.Children.Add(hint);
        var row=Row();row.Margin=new Thickness(0,20,0,0);row.HorizontalAlignment=H.Center;
        row.Children.Add(Pill(Loc.T("home"),()=>Home(t)));
        if(offerWebView2Install) {
            var fix=Pill("Установить WebView2",()=>{
                if(WebView2Gate.ShowSetupDialog(true,this)) { environment=null; GoUser(t,t.Url); }
            },true);
            fix.Margin=new Thickness(8,0,0,0);row.Children.Add(fix);
        } else {
            var retry=Pill(Loc.T("retry"),()=>GoUser(t,t.Url),true);
            retry.Margin=new Thickness(8,0,0,0);row.Children.Add(retry);
        }
        list.Children.Add(row);t.Host.Children.Add(Box(list,Paper));
        UI.FadeIn(list,220,10);
        Update(t);
    }

    void Wire(Tab t,WebView2 w) {
        var c=w.CoreWebView2;
        bool Alive() => !closing && !t.Closed && t.Web==w;
        ApplyWebSettings(t);
        // Intercept F12 / Ctrl+Shift+I / Ctrl+Shift+J / Ctrl+Shift+C while focus is inside WebView2
        w.PreviewKeyDown+=(s,e)=>{
            if(!Alive() || !prefs.DevTools) return;
            var mod=Keyboard.Modifiers;
            Key key=e.Key==Key.System?e.SystemKey:e.Key;
            if((mod==ModifierKeys.None && key==Key.F12) ||
               (mod==(ModifierKeys.Control|ModifierKeys.Shift) && (key==Key.I || key==Key.J || key==Key.C))) {
                e.Handled=true;
                BeginInvoke(()=>{if(Alive()){if(current!=t)Select(t,false);ToggleDockedDevTools(t);}});
            }
        };
        // Replace Chromium's context menu "Inspect" item so it opens the real DevTools docked inside the side panel
        try {
            c.ContextMenuRequested+=(s,e)=>{
                if(!Alive()) return;
                for(int i=e.MenuItems.Count-1;i>=0;i--) {
                    if(string.Equals(e.MenuItems[i].Name,"inspectElement",StringComparison.OrdinalIgnoreCase))
                        e.MenuItems.RemoveAt(i);
                }
                if(!prefs.DevTools) return;
                var custom=c.Environment.CreateContextMenuItem(Loc.T("inspect_side"),null,CoreWebView2ContextMenuItemKind.Command);
                custom.CustomItemSelected+=(ms,me)=>{
                    BeginInvoke(()=>{if(Alive()){if(current!=t)Select(t,false);OpenDockedDevTools(t);}});
                };
                e.MenuItems.Add(custom);
            };
        } catch {}
        w.AddHandler(FocusManager.GotFocusEvent,new RoutedEventHandler((s,e)=>{
            if(Alive() && current!=t && w.IsVisible && right!=null)Select(t,false);
        }),true);
        w.ZoomFactorChanged+=(s,e)=>{if(Alive())t.Zoom=w.ZoomFactor;};
        c.NavigationStarting+=(s,e)=>{
            if(!Alive())return;
            string url=e.Uri;
            bool isWeb=url.StartsWith("http://",StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://",StringComparison.OrdinalIgnoreCase) || url.StartsWith("blob:https://",StringComparison.OrdinalIgnoreCase);
            bool isFile=url.StartsWith("file://",StringComparison.OrdinalIgnoreCase);
            if(url!="about:blank" && !isWeb && !(isFile && t.AllowLocal)) {
                e.Cancel=true;t.Busy=false;Update(t);return;
            }
            if(isWeb && !KidsAllows(url)) { e.Cancel=true; t.Busy=false; ShowKidsBlocked(t,url); return; }
            if(isWeb) MaybeApplyRule(t,url);
            if(isWeb) t.AllowLocal=false;
            t.Busy=true;t.Sleeping=false;
            if(url!="about:blank") {ShowWeb(t);t.Url=url;t.Title=isFile?(Path.GetFileName(Addresses.LocalPath(url)??url)):"Загрузка…";t.Icon=null;}
            Update(t);
        };
        c.SourceChanged+=(s,e)=>{
            if(!Alive())return;
            if(c.Source=="about:blank"){SetHome(t);return;}
            ShowWeb(t);t.Url=c.Source;Update(t);
        };
        c.DocumentTitleChanged+=(s,e)=>{
            if(!Alive()||t.IsHome||t.IsSettings)return;
            t.Title=PrettyTitle(c);Update(t);
            if(!t.Private && prefs.SaveHistory && prefs.History.Count>0 && prefs.History[0].Url==c.Source)prefs.History[0].Name=t.Title;
        };
        c.HistoryChanged+=(s,e)=>{if(Alive())Update(t);};
        c.NavigationCompleted+=(s,e)=>{
            if(!Alive())return;
            t.Busy=false;t.Translated=false;
            if(c.Source=="about:blank") {SetHome(t);return;}
            if(t.IsHome||t.IsSettings)return;
            t.Url=c.Source;t.Title=PrettyTitle(c);
            if(e.IsSuccess && !t.Private && prefs.SaveHistory && Addresses.Web(t.Url)!=null && t.Url.Length<4096) {
                if(prefs.History.Count>0 && prefs.History[0].Url==t.Url)prefs.History.RemoveAt(0);
                prefs.History.Insert(0,new Link(t.Title,t.Url));
                if(prefs.History.Count>1800)prefs.History.RemoveRange(1800,prefs.History.Count-1800);
                if(screen=="history")RefreshList();
            }
            ApplyPluginsToDocumentNow(t);
            Update(t);
            if(t.Icon==null) FetchTabFavicon(t,c,t.Url);
        };
        c.FaviconChanged+=(s,e)=>{
            if(!Alive()||t.IsHome||t.IsSettings)return;
            FetchTabFavicon(t,c,c.Source);
        };
        c.NewWindowRequested+=(s,e)=>{
            e.Handled=true;if(!Alive())return;
            if(prefs.BlockPopups && !e.IsUserInitiated)return;
            var target=Addresses.Web(e.Uri);
            if(target!=null)BeginInvoke(()=>{if(Alive())NewTab(target,t.Private);});
        };
        c.WindowCloseRequested+=(s,e)=>{if(Alive())BeginInvoke(()=>{if(Alive() && tabs.Count>1)CloseTab(t);});};
        c.IsDocumentPlayingAudioChanged+=(s,e)=>{if(Alive()){t.Audio=c.IsDocumentPlayingAudio;PaintTab(t);}};
        c.ContainsFullScreenElementChanged+=(s,e)=>{
            if(!Alive()||current!=t)return;
            if(c.ContainsFullScreenElement && !fullscreen){mediaScreen=true;if(right!=null)Split();Full(true);}
            else if(!c.ContainsFullScreenElement && mediaScreen){mediaScreen=false;Full(false);}
        };
        c.DownloadStarting+=(s,e)=>{
            if(!Alive())return;
            // Suppress duplicate Edge floating downloads popup so StenBrowser handles downloads cleanly.
            e.Handled=true;
            try {
                if(!string.IsNullOrWhiteSpace(prefs.DownloadDir)) {
                    Directory.CreateDirectory(prefs.DownloadDir);
                    string fileName=Path.GetFileName(e.ResultFilePath);
                    string dest=Path.Combine(prefs.DownloadDir,fileName);
                    int n=1;
                    string stem=Path.GetFileNameWithoutExtension(fileName);
                    string ext=Path.GetExtension(fileName);
                    while(File.Exists(dest) && n<500) { dest=Path.Combine(prefs.DownloadDir,stem+" ("+n+")"+ext); n++; }
                    e.ResultFilePath=dest;
                }
            } catch {}
            if(prefs.AskDownloadPath) {
                var def=e.GetDeferral();
                string suggested=e.ResultFilePath;
                BeginInvoke(()=>{
                    try {
                        var dlg=new SaveFileDialog {
                            Title=Loc.T("save_file"),
                            FileName=Path.GetFileName(suggested),
                            InitialDirectory=Directory.Exists(Path.GetDirectoryName(suggested))?Path.GetDirectoryName(suggested):null
                        };
                        if(dlg.ShowDialog(this)==true) e.ResultFilePath=dlg.FileName;
                        else e.Cancel=true;
                    } finally {
                        bool canceled=e.Cancel;
                        def.Complete();
                        if(!canceled) {
                            Track(e.DownloadOperation,t);
                            if(prefs.OpenDownloadsOnStart && screen!="downloads" && Alive()) PanelFor("downloads",true);
                        }
                    }
                });
            } else {
                Track(e.DownloadOperation,t);
                if(prefs.OpenDownloadsOnStart && screen!="downloads") BeginInvoke(()=>{if(Alive())PanelFor("downloads",true);});
            }
        };
        WirePlugins(t,c);
        c.ProcessFailed+=(s,e)=>{
            if(!Alive())return;
            if(e.ProcessFailedKind==CoreWebView2ProcessFailedKind.BrowserProcessExited || e.ProcessFailedKind==CoreWebView2ProcessFailedKind.RenderProcessExited) {
                BeginInvoke(()=>{if(Alive()){environment=null;ErrorPage(t,"Процесс WebView2 завершился. Откройте страницу ещё раз.");}});
            }
        };
    }

    string PrettyTitle(CoreWebView2 c) {
        string title=c.DocumentTitle.Trim();
        if(title.Length==0) {
            var lp=Addresses.LocalPath(c.Source);
            title=lp!=null?Path.GetFileName(lp):c.Source;
        }
        return title.Substring(0,Math.Min(240,title.Length));
    }

    // --- Live Download Badge ---
    void UpdateDownloadBadge() {
        if(dlDot==null) return;
        bool active=transfers.Any(x=>x.Operation!=null && x.Operation.State==CoreWebView2DownloadState.InProgress);
        dlDot.Visibility=active?Vis.Visible:Vis.Collapsed;
        dlDot.Background=Gold;
    }

    // --- Built-in Translator Bar & In-Place DOM Translation ---
    void ToggleTranslateBar() {
        translateBarOpen=!translateBarOpen;
        if(translateBarOpen) {
            BuildTranslateBar();
            translateBar.Visibility=Vis.Visible;
            if(prefs.Animations) UI.FadeIn(translateBar,170,4);
        } else {
            translateBar.Visibility=Vis.Collapsed;
        }
    }

    void BuildTranslateBar() {
        var row=Columns(0,0,-1,0);row.Height=44;row.Margin=new Thickness(14,0,10,0);
        var lead=Row();lead.VerticalAlignment=V.Center;
        lead.Children.Add(Ico("translate",17,Gold,1.9));
        lead.Children.Add(Txt("  "+Loc.T("translate_to")+" ",13,Ink,600));
        Place(row,lead,0);

        var langPick=new ComboBox{Width=150,Height=30,Margin=new Thickness(4,0,10,0),VerticalAlignment=V.Center,FontSize=12.5};
        int selIdx=0;
        for(int i=0;i<Loc.TranslateLanguages.Length;i++) {
            langPick.Items.Add(Loc.TranslateLanguages[i].Name);
            if(Loc.TranslateLanguages[i].Code==prefs.TranslateTarget) selIdx=i;
        }
        langPick.SelectedIndex=selIdx;
        langPick.SelectionChanged+=(s,e)=>{
            int ix=langPick.SelectedIndex;
            if(ix>=0 && ix<Loc.TranslateLanguages.Length) { prefs.TranslateTarget=Loc.TranslateLanguages[ix].Code; Dirty(); }
        };
        Place(row,langPick,1);

        var mid=Row();mid.VerticalAlignment=V.Center;
        var statusTxt=Txt(translatingPage?Loc.T("translating"):(current?.Translated==true?Loc.T("translated_ok"):""),12.5,Gray);
        statusTxt.Margin=new Thickness(10,0,0,0);statusTxt.VerticalAlignment=V.Center;
        var translateAction=Pill(translatingPage?Loc.T("translating"):Loc.T("translate_now"),async()=>{
            if(current==null || current.IsHome || current.IsSettings || current.Core==null) { PanelFor("translator",true); return; }
            await TranslateCurrentPageAsync(current,prefs.TranslateTarget,statusTxt);
        },true);
        translateAction.Height=30;translateAction.Padding=new Thickness(14,0,14,0);
        mid.Children.Add(translateAction);
        if(current?.Translated==true) {
            var restore=Pill(Loc.T("show_original"),()=>{ RestoreOriginalPage(current); BuildTranslateBar(); });
            restore.Height=30;restore.Padding=new Thickness(12,0,12,0);restore.Margin=new Thickness(8,0,0,0);
            mid.Children.Add(restore);
        }
        var openPanel=Btn(Txt(Loc.T("text_translator"),12.5,Gray,600),Loc.T("text_translator"),()=>PanelFor("translator"),double.NaN,30,15);
        openPanel.Margin=new Thickness(10,0,0,0);openPanel.Padding=new Thickness(10,0,10,0);
        mid.Children.Add(openPanel);
        mid.Children.Add(statusTxt);
        Place(row,mid,2);

        Place(row,Tool("close",Loc.T("close"),()=>{translateBarOpen=false;translateBar.Visibility=Vis.Collapsed;},15),3);
        translateBar.Child=row;
        translateBar.Background=Paper;
        translateBar.BorderBrush=NavBorder;
    }

    static readonly System.Net.Http.HttpClient TransClient=CreateTransClient();
    static System.Net.Http.HttpClient CreateTransClient() {
        var c=new System.Net.Http.HttpClient{Timeout=TimeSpan.FromSeconds(12)};
        try {
            c.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/128.0.0.0 Safari/537.36");
            c.DefaultRequestHeaders.Accept.ParseAdd("application/json,text/plain,*/*");
        } catch {}
        return c;
    }

    async Task<string> TranslateTextAsync(string text,string targetLang) {
        if(string.IsNullOrWhiteSpace(text)) return "";
        var ser=new JavaScriptSerializer{MaxJsonLength=4*1024*1024};

        // 1. Primary: Google Translate single endpoint
        try {
            string json=await TransClient.GetStringAsync(Addresses.TranslateUrl(text,targetLang));
            var root=ser.DeserializeObject(json) as object[];
            if(root!=null && root.Length>0 && root[0] is object[] parts) {
                var sb=new StringBuilder();
                foreach(var part in parts) if(part is object[] seg && seg.Length>0 && seg[0]!=null) sb.Append(seg[0].ToString());
                if(sb.Length>0) return sb.ToString();
            }
        } catch {}

        // 2. Fallback: Google clients5 dict-chrome-ex endpoint
        try {
            string json=await TransClient.GetStringAsync(Addresses.TranslateUrlClients5(text,targetLang));
            var root=ser.DeserializeObject(json) as object[];
            if(root!=null && root.Length>0) {
                var sb=new StringBuilder();
                foreach(var item in root) {
                    if(item is object[] pair && pair.Length>0 && pair[0]!=null) sb.Append(pair[0].ToString());
                    else if(item is string s) sb.Append(s);
                }
                if(sb.Length>0) return sb.ToString();
            }
        } catch {}

        // 3. Fallback: MyMemory API (only for <= 450 chars per call)
        if(text.Length<=450) {
            try {
                string json=await TransClient.GetStringAsync(Addresses.TranslateUrlMyMemory(text,targetLang));
                var dict=ser.DeserializeObject(json) as Dictionary<string,object>;
                if(dict!=null && dict.ContainsKey("responseData") && dict["responseData"] is Dictionary<string,object> rd &&
                   rd.ContainsKey("translatedText") && rd["translatedText"]!=null) {
                    string tOut=rd["translatedText"].ToString();
                    if(!string.IsNullOrWhiteSpace(tOut)) return tOut;
                }
            } catch {}
        }
        return null;
    }

    async Task TranslateCurrentPageAsync(Tab t,string targetLang,TextBlock status=null) {
        if(t?.Core==null || translatingPage) return;
        translatingPage=true;
        if(status!=null) status.Text=Loc.T("translating");
        try {
            string collectJs=@"(function(){
                if(!window.__stenOrig){
                    window.__stenOrig=[];window.__stenNodes=[];
                    if(!document.body)return [];
                    var w=document.createTreeWalker(document.body,NodeFilter.SHOW_TEXT,{
                        acceptNode:function(n){
                            var p=n.parentElement;if(!p)return NodeFilter.FILTER_REJECT;
                            var tag=p.tagName;
                            if(tag==='SCRIPT'||tag==='STYLE'||tag==='NOSCRIPT'||tag==='CODE'||tag==='PRE'||tag==='TEXTAREA'||tag==='INPUT')return NodeFilter.FILTER_REJECT;
                            if(!n.nodeValue||n.nodeValue.trim().length<2)return NodeFilter.FILTER_REJECT;
                            return NodeFilter.FILTER_ACCEPT;
                        }
                    });
                    var n;while((n=w.nextNode()) && window.__stenNodes.length<280){
                        window.__stenNodes.push(n);window.__stenOrig.push(n.nodeValue);
                    }
                }
                return window.__stenOrig;
            })()";
            string raw=await t.Core.ExecuteScriptAsync(collectJs);
            if(string.IsNullOrWhiteSpace(raw) || raw=="null") {
                if(status!=null) status.Text=Loc.T("nothing_to_translate");
                return;
            }
            var ser=new JavaScriptSerializer{MaxJsonLength=4*1024*1024};
            var arr=ser.DeserializeObject(raw) as object[];
            if(arr==null || arr.Length==0) {
                if(status!=null) status.Text=Loc.T("nothing_to_translate");
                return;
            }
            const string SEP="\n|||\n";
            int idx=0,translatedCount=0;
            while(idx<arr.Length && !t.Closed && t.Core!=null) {
                var batch=new List<string>();
                int chars=0;
                int start=idx;
                while(idx<arr.Length && batch.Count<18 && chars<900) {
                    string s=(arr[idx]?.ToString()??"").Trim();
                    batch.Add(s);chars+=s.Length+SEP.Length;idx++;
                }
                string joined=string.Join(SEP,batch);
                string tr=await TranslateTextAsync(joined,targetLang);
                if(string.IsNullOrEmpty(tr)) continue;
                var split=tr.Split(new[]{"|||"},StringSplitOptions.None);
                if(split.Length!=batch.Count) split=tr.Split('\n');
                // NOTE: JavaScriptSerializer on .NET Framework 4.8 REQUIRES string keys (Dictionary<int,string> throws ArgumentException!)
                var mapped=new Dictionary<string,string>();
                for(int j=0;j<batch.Count && j<split.Length;j++) {
                    string val=split[j].Trim();
                    if(val.Length>0) mapped[(start+j).ToString()]=val;
                }
                if(mapped.Count==0) continue;
                string applyJs="(function(m){if(!window.__stenNodes)return;for(var k in m){var i=parseInt(k,10);if(window.__stenNodes[i])window.__stenNodes[i].nodeValue=m[k];}})("+ser.Serialize(mapped)+")";
                await t.Core.ExecuteScriptAsync(applyJs);
                translatedCount+=mapped.Count;
            }
            if(translatedCount>0) {
                t.Translated=true;
                if(status!=null) status.Text=Loc.T("translated_ok");
                if(translateBarOpen && current==t) BuildTranslateBar();
            } else {
                if(status!=null) status.Text=Loc.T("translate_failed");
            }
        } catch {
            if(status!=null) status.Text=Loc.T("translate_failed");
        } finally {
            translatingPage=false;
        }
    }

    async void RestoreOriginalPage(Tab t) {
        if(t?.Core==null) return;
        try {
            await t.Core.ExecuteScriptAsync("if(window.__stenNodes&&window.__stenOrig){for(let i=0;i<window.__stenNodes.length;i++){window.__stenNodes[i].nodeValue=window.__stenOrig[i];}}");
            t.Translated=false;
        } catch {}
    }

    // --- Built-in Plugins, Custom JS/CSS & Native Chromium Extensions ---
    static readonly string[] AdHosts={
        "doubleclick.net","googlesyndication.com","googleadservices.com","adservice.google.",
        "pagead2.googlesyndication.com","taboola.com","outbrain.com","adnxs.com","mc.yandex.ru/watch",
        "connect.facebook.net/en_US/fbevents","scorecardresearch.com","criteo.com","pubmatic.com",
        "rubiconproject.com","adsafeprotected.com","moatads.com","popads.net","propellerads.com","amazon-adsystem.com"
    };

    static string PluginsFolder {
        get {
            string p=Path.Combine(Boot.Root,"Plugins");
            try { Directory.CreateDirectory(p); } catch {}
            return p;
        }
    }

    void WirePlugins(Tab t,CoreWebView2 c) {
        try {
            c.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
            c.WebResourceRequested+=(s,e)=>{
                if(t.Closed) return;
                var tabSpace=prefs.Spaces.FirstOrDefault(s=>s.Id==t.SpaceId);
                bool kids=tabSpace!=null && tabSpace.KidsMode;
                if(!kids && !prefs.EnabledPlugins.Contains("adblock")) return;
                string uri=e.Request.Uri??"";
                if(uri.Length<12) return;
                for(int i=0;i<AdHosts.Length;i++) {
                    if(uri.IndexOf(AdHosts[i],StringComparison.OrdinalIgnoreCase)>=0) {
                        try { e.Response=c.Environment.CreateWebResourceResponse(null,403,"Blocked","Content-Type: text/plain"); } catch {}
                        return;
                    }
                }
            };
        } catch {}
    }

    async void ApplyPluginsToDocumentNow(Tab t) {
        if(t?.Core==null || t.Closed || t.IsHome || t.IsSettings) return;
        string js=BuildCombinedPluginScript();
        if(string.IsNullOrEmpty(js)) return;
        try { await t.Core.ExecuteScriptAsync(js); } catch {}
    }

    void ApplyPluginsToAllOpenTabs() {
        foreach(var win in OpenWindows.ToArray())
            foreach(var t in win.tabs) if(!t.IsHome && !t.IsSettings && t.Core!=null) win.ApplyPluginsToDocumentNow(t);
    }

    string BuildCombinedPluginScript() {
        var sb=new StringBuilder();
        var en=prefs.EnabledPlugins??new List<string>();
        sb.Append("(()=>{const inject=(id,css)=>{let s=document.getElementById(id);if(!s){s=document.createElement('style');s.id=id;(document.head||document.documentElement).appendChild(s);}s.textContent=css;};");
        if(en.Contains("cookie_hide"))
            sb.Append("inject('sten-cookie',\"[id*='cookie' i]:not(body):not(html),[class*='cookie-banner' i],[class*='cookie-consent' i],[class*='cc-banner' i],[id*='gdpr' i]{display:none!important;visibility:hidden!important;pointer-events:none!important;}\");");
        if(en.Contains("dark_sites"))
            sb.Append("inject('sten-dark',\"html{filter:invert(0.92) hue-rotate(180deg)!important;background:#111!important;}img,video,picture,canvas,svg,iframe{filter:invert(1) hue-rotate(180deg)!important;}\");");
        if(en.Contains("reader_css"))
            sb.Append("inject('sten-reader',\"body{max-width:920px!important;margin:0 auto!important;line-height:1.72!important;font-size:17px!important;}aside,[role='complementary']{display:none!important;}\");");
        if(en.Contains("anti_copy"))
            sb.Append("inject('sten-copy',\"*{user-select:text!important;-webkit-user-select:text!important;}\");['copy','cut','contextmenu','selectstart'].forEach(ev=>window.addEventListener(ev,e=>e.stopPropagation(),true));");
        if(prefs.CustomPlugins!=null) {
            foreach(var cp in prefs.CustomPlugins) {
                if(!cp.Enabled || string.IsNullOrWhiteSpace(cp.FilePath) || !File.Exists(cp.FilePath)) continue;
                try {
                    string content=File.ReadAllText(cp.FilePath);
                    if(cp.IsCss) {
                        var ser=new JavaScriptSerializer();
                        sb.Append("inject('sten-custom-"+cp.Id+"',"+ser.Serialize(content)+");");
                    } else {
                        sb.Append("\ntry{"+content+"}catch(e){console.warn('StenBrowser plugin "+cp.Name+":',e);}\n");
                    }
                } catch {}
            }
        }
        sb.Append("})();");
        return sb.ToString();
    }

    async Task<string> InstallNativeExtensionAsync(string folderPath) {
        try {
            var target=tabs.FirstOrDefault(x=>x.Core!=null);
            if(target?.Core==null) return "Сначала откройте любую веб-страницу, чтобы инициализировать движок расширений.";
            await target.Core.Profile.AddBrowserExtensionAsync(folderPath);
            return null;
        } catch(Exception ex) { return ex.GetBaseException().Message; }
    }

    // --- Real Chromium/Edge DevTools embedded via Win32 SetParent ---
    void ToggleDockedDevTools(Tab t) {
        if(t==null || t.Closed || !prefs.DevTools) return;
        if(screen=="devtools" && current==t && t.DevToolsDocked && t.DevToolsHwnd!=IntPtr.Zero && DevToolsWin32.IsWindow(t.DevToolsHwnd)) {
            PanelFor("");
            return;
        }
        OpenDockedDevTools(t);
    }

    async void OpenDockedDevTools(Tab t) {
        if(t==null || t.Closed || closing || !prefs.DevTools) return;
        if(t!=current) Select(t,false);
        if(screen!="devtools") PanelFor("devtools",true);
        if(t.IsHome || t.IsSettings || t.Core==null) {
            SyncDevToolsHost();
            return;
        }
        if(t.DevToolsHwnd!=IntPtr.Zero && !DevToolsWin32.IsWindow(t.DevToolsHwnd)) {
            t.DevToolsHwnd=IntPtr.Zero;
            t.DevToolsDocked=false;
        }
        if(t.DevToolsHwnd!=IntPtr.Zero) {
            AttachDevToolsHwnd(t,t.DevToolsHwnd);
            return;
        }
        if(t.DevToolsOpening) {
            SyncDevToolsHost();
            return;
        }
        t.DevToolsOpening=true;
        SyncDevToolsHost();
        try {
            var c=t.Core;
            uint pid=c.BrowserProcessId;
            var known=DevToolsWin32.SnapshotChromiumWindows(pid);
            foreach(var win in OpenWindows)
                foreach(var ot in win.tabs)
                    if(ot.DevToolsHwnd!=IntPtr.Zero) known.Add(ot.DevToolsHwnd);

            // OpenDevToolsWindow() works even when AreDevToolsEnabled=false; briefly fall back to true only if nothing spawns.
            c.OpenDevToolsWindow();
            IntPtr found=IntPtr.Zero;
            for(int i=0;i<55;i++) {
                await Task.Delay(40);
                if(closing || t.Closed || t.Core!=c) return;
                found=DevToolsWin32.FindNewDevToolsWindow(pid,known);
                if(found!=IntPtr.Zero) break;
                if(i==22) {
                    try {
                        c.Settings.AreDevToolsEnabled=true;
                        c.OpenDevToolsWindow();
                        c.Settings.AreDevToolsEnabled=false;
                    } catch {}
                }
            }
            if(found!=IntPtr.Zero && !closing && !t.Closed) {
                t.DevToolsHwnd=found;
                DevToolsWin32.GetWindowRect(found,out t.DevToolsOrigRect);
                t.DevToolsOrigStyle=DevToolsWin32.GetWindowLongPtr(found,DevToolsWin32.GWL_STYLE).ToInt64();
                t.DevToolsOrigExStyle=DevToolsWin32.GetWindowLongPtr(found,DevToolsWin32.GWL_EXSTYLE).ToInt64();
                if(screen=="devtools" && current==t) {
                    AttachDevToolsHwnd(t,found);
                } else {
                    // User closed panel or switched tabs before DevTools finished creating: keep it docked/hidden cleanly.
                    t.DevToolsDocked=true;
                    DevToolsWin32.ShowWindow(found,DevToolsWin32.SW_HIDE);
                }
            } else if(screen=="devtools" && current==t) {
                ShowDevToolsStatus(Loc.T("devtools_embed_failed"),true,t);
            }
        } catch(Exception ex) {
            if(screen=="devtools" && current==t)
                ShowDevToolsStatus(Loc.T("devtools_embed_failed")+" "+ex.GetBaseException().Message,true,t);
        } finally {
            t.DevToolsOpening=false;
        }
    }

    void AttachDevToolsHwnd(Tab t,IntPtr hwnd) {
        if(t==null || hwnd==IntPtr.Zero || !DevToolsWin32.IsWindow(hwnd)) return;
        EnsureDevToolsHost();
        t.DevToolsHwnd=hwnd;
        t.DevToolsDocked=true;
        if(devToolsStatus!=null) devToolsStatus.Visibility=Vis.Collapsed;
        devToolsHost.Visibility=Vis.Visible;
        devToolsHost.EmbedWindow(hwnd);
        devToolsWatch.Start();
        BeginInvoke(()=>{
            if(!closing && screen=="devtools" && current==t && t.DevToolsDocked) devToolsHost?.Fit();
        });
    }

    void DetachDevTools(Tab t) {
        if(t==null) return;
        IntPtr hwnd=t.DevToolsHwnd;
        if(hwnd!=IntPtr.Zero && DevToolsWin32.IsWindow(hwnd)) {
            if(devToolsHost!=null && devToolsHost.ActiveChild==hwnd) devToolsHost.ClearActive();
            DevToolsWin32.SetParent(hwnd,IntPtr.Zero);
            if(t.DevToolsOrigStyle!=0)
                DevToolsWin32.SetWindowLongPtr(hwnd,DevToolsWin32.GWL_STYLE,new IntPtr(t.DevToolsOrigStyle));
            if(t.DevToolsOrigExStyle!=0)
                DevToolsWin32.SetWindowLongPtr(hwnd,DevToolsWin32.GWL_EXSTYLE,new IntPtr(t.DevToolsOrigExStyle));
            int w=t.DevToolsOrigRect.Right-t.DevToolsOrigRect.Left;
            int h=t.DevToolsOrigRect.Bottom-t.DevToolsOrigRect.Top;
            if(w<300 || h<240) { w=960; h=680; }
            int x=Math.Max(0,t.DevToolsOrigRect.Left), y=Math.Max(0,t.DevToolsOrigRect.Top);
            DevToolsWin32.SetWindowPos(hwnd,IntPtr.Zero,x,y,w,h,
                DevToolsWin32.SWP_FRAMECHANGED|DevToolsWin32.SWP_SHOWWINDOW);
            DevToolsWin32.ShowWindow(hwnd,DevToolsWin32.SW_SHOW);
            DevToolsWin32.SetForegroundWindow(hwnd);
            t.DevToolsDocked=false;
            if(screen=="devtools" && current==t) PanelFor("");
            return;
        }
        // Fallback: no captured HWND yet — open native standalone window directly.
        if(t.Core!=null && !t.IsHome && !t.IsSettings) {
            try {
                t.Core.Settings.AreDevToolsEnabled=true;
                t.Core.OpenDevToolsWindow();
                t.Core.Settings.AreDevToolsEnabled=false;
            } catch {}
            if(screen=="devtools") PanelFor("");
        }
    }

    void CloseTabDevTools(Tab t) {
        if(t==null) return;
        IntPtr hwnd=t.DevToolsHwnd;
        t.DevToolsHwnd=IntPtr.Zero;
        t.DevToolsDocked=false;
        t.DevToolsOpening=false;
        if(devToolsHost!=null && devToolsHost.ActiveChild==hwnd) devToolsHost.ClearActive();
        DevToolsWin32.CloseHwnd(hwnd);
        if(screen=="devtools" && current==t) SyncDevToolsHost();
    }

    void EnsureDevToolsHost() {
        if(devToolsHost==null) {
            devToolsHost=new DevToolsHost{HorizontalAlignment=H.Stretch,VerticalAlignment=V.Stretch};
        }
    }

    void ShowDevToolsStatus(string message,bool offerOpen,Tab t) {
        if(devToolsHost!=null) {
            devToolsHost.ClearActive();
            devToolsHost.Visibility=Vis.Collapsed;
        }
        if(devToolsStatus==null || devToolsStatusText==null || devToolsStatusActions==null) return;
        devToolsStatus.Visibility=Vis.Visible;
        devToolsStatusText.Text=message;
        devToolsStatusActions.Children.Clear();
        if(offerOpen && t!=null && !t.IsHome && !t.IsSettings && t.Core!=null) {
            var dockBtn=Pill(Loc.T("devtools_open_tab"),()=>OpenDockedDevTools(t),true);
            dockBtn.Margin=new Thickness(0,0,0,8);
            devToolsStatusActions.Children.Add(dockBtn);
            var popBtn=Pill(Loc.T("devtools_detach"),()=>DetachDevTools(t));
            devToolsStatusActions.Children.Add(popBtn);
        }
    }

    void SyncDevToolsHost() {
        if(screen!="devtools") {
            devToolsWatch.Stop();
            devToolsHost?.ClearActive();
            return;
        }
        var t=current;
        if(t==null || t.IsHome || t.IsSettings || t.Core==null) {
            ShowDevToolsStatus(Loc.T("devtools_need_page"),false,null);
            return;
        }
        if(t.DevToolsHwnd!=IntPtr.Zero && !DevToolsWin32.IsWindow(t.DevToolsHwnd)) {
            t.DevToolsHwnd=IntPtr.Zero;
            t.DevToolsDocked=false;
        }
        if(t.DevToolsDocked && t.DevToolsHwnd!=IntPtr.Zero) {
            AttachDevToolsHwnd(t,t.DevToolsHwnd);
            return;
        }
        if(t.DevToolsOpening) {
            ShowDevToolsStatus(Loc.T("devtools_loading"),false,null);
            return;
        }
        ShowDevToolsStatus(Loc.T("devtools_open_prompt"),true,t);
    }

    void DevToolsWatchTick() {
        if(closing || screen!="devtools") { devToolsWatch.Stop(); return; }
        var t=current;
        if(t!=null && t.DevToolsDocked && t.DevToolsHwnd!=IntPtr.Zero && !DevToolsWin32.IsWindow(t.DevToolsHwnd)) {
            t.DevToolsHwnd=IntPtr.Zero;
            t.DevToolsDocked=false;
            devToolsHost?.ClearActive();
            PanelFor("");
        }
    }

    // --- Robust Favicon Loading (WebView2 stream copy + FaviconUri + Google s2 fallback) ---
    static FrameworkElement MakeFaviconImage(ImageSource src,double size) {
        var img=new Image{Source=src,Width=size,Height=size,Stretch=Stretch.Uniform};
        RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
        return img;
    }

    static bool SameHost(string a,string b) {
        if(string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
        if(!Uri.TryCreate(a,UriKind.Absolute,out var ua) || !Uri.TryCreate(b,UriKind.Absolute,out var ub)) return false;
        return string.Equals(ua.Host,ub.Host,StringComparison.OrdinalIgnoreCase);
    }

    async void FetchTabFavicon(Tab t,CoreWebView2 c,string expectedUrl) {
        if(closing || t==null || t.Closed || t.IsHome || t.IsSettings || t.Core!=c) return;
        byte[] rawBytes=null;
        try {
            using(var data=await c.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png)) {
                if(data!=null) {
                    using(var ms=new MemoryStream()) {
                        try { if(data.CanSeek) data.Position=0; } catch {}
                        data.CopyTo(ms);
                        if(ms.Length>0) rawBytes=ms.ToArray();
                    }
                }
            }
        } catch {}

        ImageSource img=rawBytes!=null?BitmapBytes(rawBytes,32):null;
        if(img!=null && !t.Private && !string.IsNullOrEmpty(expectedUrl)) {
            FaviconCache.SaveBytes(expectedUrl,rawBytes);
        }

        if(img==null && !t.Private) {
            string uri=null;
            try { uri=c.FaviconUri; } catch {}
            if(!string.IsNullOrWhiteSpace(uri)) {
                img=await FaviconCache.FetchDirectAsync(uri);
            }
            if(img==null) {
                img=await FaviconCache.GetOrFetchAsync(expectedUrl,uri);
            }
        }

        if(img!=null && !closing && !t.Closed && !t.IsHome && !t.IsSettings && t.Core==c && (c.Source==expectedUrl || SameHost(c.Source,expectedUrl))) {
            t.Icon=img;
            PaintTab(t);
        }
    }

    // --- Auto-Update Banner & One-Click Self-Updater ---
    void BuildUpdateBar() {
        updateBar.Child=null;
        bool show=!string.IsNullOrEmpty(updateAvailableVersion) && !updateDismissed && !fullscreen;
        updateBar.Visibility=show?Vis.Visible:Vis.Collapsed;
        updateBar.Background=UI.IsDark?ColorOf("#2A2616"):ColorOf("#FFF8DC");
        updateBar.BorderBrush=Gold;
        updateBar.BorderThickness=new Thickness(0,0,0,1);
        if(!show) return;

        var bar=Columns(0,-1,0,0);
        bar.Margin=new Thickness(14,7,10,7);

        var icon=Ico("download",17,UI.IsDark?Gold:ColorOf("#7A5D00"),2);
        icon.Margin=new Thickness(0,0,10,0);
        Place(bar,icon,0);

        var textCol=new StackPanel{VerticalAlignment=V.Center,Margin=new Thickness(0,0,12,0)};
        string msg=!string.IsNullOrEmpty(updateStatusText)?updateStatusText:
            string.Format(Loc.T("update_available"),updateAvailableVersion,Boot.CurrentVersion);
        updateText=Txt(msg,13,Ink,600);
        updateText.TextTrimming=TextTrimming.CharacterEllipsis;
        textCol.Children.Add(updateText);

        updateProgress=new ProgressBar{
            Height=4,Minimum=0,Maximum=100,Value=updatePercent,
            Margin=new Thickness(0,5,0,0),
            Foreground=Gold,
            Background=UI.IsDark?ColorOf("#3D3929"):ColorOf("#ECE2B8"),
            BorderThickness=new Thickness(0),
            Visibility=updateInstalling?Vis.Visible:Vis.Collapsed
        };
        textCol.Children.Add(updateProgress);
        Place(bar,textCol,1);

        updateBtn=Pill(Loc.T("update_now"),()=>_=InstallUpdateAsync(),true);
        updateBtn.IsEnabled=!updateInstalling;
        updateBtn.Margin=new Thickness(0,0,6,0);
        Place(bar,updateBtn,2);

        var dismiss=Tool("close",Loc.T("close"),()=>{
            updateDismissed=true;
            foreach(var win in OpenWindows.ToArray()) win.BuildUpdateBar();
        },15);
        dismiss.IsEnabled=!updateInstalling;
        Place(bar,dismiss,3);

        updateBar.Child=bar;
    }

    static string ParseRemoteVersion(string raw) {
        if(string.IsNullOrWhiteSpace(raw)) return null;
        string cleaned=raw.TrimStart('\uFEFF').Trim();
        var lines=cleaned.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
        if(lines.Length==0) return null;
        string v=lines[0].Trim().TrimStart('v','V').Trim();
        return VersionPattern.IsMatch(v)?v:null;
    }

    static async Task<string> CheckForUpdatesAsync(bool manual) {
        try {
            string url=Boot.UpdateVersionUrl+"?t="+DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            using(var req=new HttpRequestMessage(HttpMethod.Get,url)) {
                req.Headers.TryAddWithoutValidation("Cache-Control","no-cache");
                req.Headers.TryAddWithoutValidation("User-Agent","StenBrowser/"+Boot.CurrentVersion);
                using(var cts=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(8)))
                using(var resp=await UpdateClient.SendAsync(req,cts.Token).ConfigureAwait(false)) {
                    if(!resp.IsSuccessStatusCode) return manual?"HTTP "+(int)resp.StatusCode:null;
                    string body=await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    string remote=ParseRemoteVersion(body);
                    if(remote==null) return manual?"Invalid version format":null;
                    if(!string.Equals(remote,Boot.CurrentVersion,StringComparison.OrdinalIgnoreCase)) {
                        updateAvailableVersion=remote;
                        updateDismissed=false;
                        updateStatusText=null;
                        updatePercent=0;
                        Application.Current?.Dispatcher?.BeginInvoke(new Action(()=>{
                            foreach(var win in OpenWindows.ToArray()) win.BuildUpdateBar();
                        }),DispatcherPriority.Background);
                        return remote;
                    } else {
                        updateAvailableVersion=null;
                        Application.Current?.Dispatcher?.BeginInvoke(new Action(()=>{
                            foreach(var win in OpenWindows.ToArray()) win.BuildUpdateBar();
                        }),DispatcherPriority.Background);
                        return null;
                    }
                }
            }
        } catch(Exception ex) {
            return manual?"ERR:"+ex.GetBaseException().Message:null;
        }
    }

    async Task InstallUpdateAsync() {
        if(updateInstalling || string.IsNullOrEmpty(updateAvailableVersion)) return;
        string exePath=null;
        try { exePath=Process.GetCurrentProcess().MainModule?.FileName; } catch {}
        if(string.IsNullOrEmpty(exePath)) {
            try { exePath=System.Reflection.Assembly.GetEntryAssembly()?.Location; } catch {}
        }
        if(string.IsNullOrEmpty(exePath) || !File.Exists(exePath)) {
            MessageBox.Show(this,string.Format(Loc.T("update_error"),"exe path not found"),"StenBrowser",MessageBoxButton.OK,MessageBoxImage.Warning);
            return;
        }

        // Verify target directory is writable before downloading.
        string exeDir=Path.GetDirectoryName(exePath);
        try {
            string probe=Path.Combine(exeDir,".sten_write_"+Guid.NewGuid().ToString("N")+".tmp");
            File.WriteAllText(probe,"1");
            File.Delete(probe);
        } catch {
            MessageBox.Show(this,Loc.T("update_readonly"),"StenBrowser",MessageBoxButton.OK,MessageBoxImage.Warning);
            return;
        }

        updateInstalling=true;
        updatePercent=0;
        updateStatusText=string.Format(Loc.T("update_downloading"),0);
        foreach(var win in OpenWindows.ToArray()) win.BuildUpdateBar();

        string tmpDir=Path.Combine(Boot.Root,"update-tmp");
        string newExe=Path.Combine(tmpDir,"StenBrowser-new.exe");
        try {
            Directory.CreateDirectory(tmpDir);
            if(File.Exists(newExe)) File.Delete(newExe);

            string dlUrl=Boot.UpdateExeUrl+"?t="+DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            using(var resp=await UpdateClient.GetAsync(dlUrl,HttpCompletionOption.ResponseHeadersRead)) {
                resp.EnsureSuccessStatusCode();
                long total=resp.Content.Headers.ContentLength??0;
                long received=0;
                int lastReported=-1;
                using(var src=await resp.Content.ReadAsStreamAsync())
                using(var dst=File.Create(newExe)) {
                    var buf=new byte[65536];
                    int read;
                    while((read=await src.ReadAsync(buf,0,buf.Length))>0) {
                        await dst.WriteAsync(buf,0,read);
                        received+=read;
                        int pct=total>0?(int)Math.Min(100,received*100L/total):0;
                        if(pct!=lastReported && (pct%2==0 || pct==100)) {
                            lastReported=pct;
                            updatePercent=pct;
                            updateStatusText=string.Format(Loc.T("update_downloading"),pct);
                            foreach(var win in OpenWindows.ToArray()) {
                                if(win.updateText!=null) win.updateText.Text=updateStatusText;
                                if(win.updateProgress!=null) {
                                    win.updateProgress.IsIndeterminate=total<=0;
                                    win.updateProgress.Value=pct;
                                }
                            }
                        }
                    }
                }
            }

            // Sanity-check downloaded file is a real Windows PE executable (MZ header, >=200 KB).
            var fi=new FileInfo(newExe);
            if(!fi.Exists || fi.Length<200*1024) throw new InvalidDataException("Downloaded file is too small.");
            using(var fs=File.OpenRead(newExe)) {
                int b0=fs.ReadByte(), b1=fs.ReadByte();
                if(b0!=0x4D || b1!=0x5A) throw new InvalidDataException("Downloaded file is not a valid Windows executable.");
            }

            updatePercent=100;
            updateStatusText=Loc.T("update_installing");
            foreach(var win in OpenWindows.ToArray()) {
                if(win.updateText!=null) win.updateText.Text=updateStatusText;
                if(win.updateProgress!=null) { win.updateProgress.IsIndeterminate=false; win.updateProgress.Value=100; }
            }

            // Save prefs cleanly before exiting.
            Save();

            int pid=Process.GetCurrentProcess().Id;
            string bat=Path.Combine(Path.GetTempPath(),"stenbrowser_update_"+Guid.NewGuid().ToString("N")+".cmd");
            string script=
                "@echo off\r\n"+
                "chcp 65001 >nul\r\n"+
                "setlocal\r\n"+
                "set \"PID="+pid+"\"\r\n"+
                "set \"SRC="+newExe.Replace("%","%%")+"\"\r\n"+
                "set \"DST="+exePath.Replace("%","%%")+"\"\r\n"+
                "set /a TRIES=0\r\n"+
                ":wait\r\n"+
                "tasklist /FI \"PID eq %PID%\" 2>nul | find \"%PID%\" >nul\r\n"+
                "if not errorlevel 1 (\r\n"+
                "  set /a TRIES+=1\r\n"+
                "  if %TRIES% GEQ 25 goto apply\r\n"+
                "  ping -n 2 127.0.0.1 >nul\r\n"+
                "  goto wait\r\n"+
                ")\r\n"+
                ":apply\r\n"+
                "move /y \"%SRC%\" \"%DST%\" >nul 2>nul\r\n"+
                "if errorlevel 1 (\r\n"+
                "  copy /y \"%SRC%\" \"%DST%\" >nul 2>nul\r\n"+
                "  del /f /q \"%SRC%\" >nul 2>nul\r\n"+
                ")\r\n"+
                "start \"\" \"%DST%\"\r\n"+
                "del /f /q \"%~f0\" >nul 2>nul\r\n";
            File.WriteAllText(bat,script,new UTF8Encoding(false));

            Process.Start(new ProcessStartInfo {
                FileName="cmd.exe",
                Arguments="/c \""+bat+"\"",
                CreateNoWindow=true,
                UseShellExecute=false,
                WindowStyle=ProcessWindowStyle.Hidden
            });

            foreach(var win in OpenWindows.ToArray()) {
                win.closing=true;
                try { win.Close(); } catch {}
            }
            Application.Current?.Shutdown();
        } catch(Exception ex) {
            updateInstalling=false;
            updatePercent=0;
            updateStatusText=null;
            foreach(var win in OpenWindows.ToArray()) win.BuildUpdateBar();
            try { if(File.Exists(newExe)) File.Delete(newExe); } catch {}
            MessageBox.Show(this,string.Format(Loc.T("update_error"),ex.GetBaseException().Message),"StenBrowser",MessageBoxButton.OK,MessageBoxImage.Warning);
        }
    }
 }

 sealed class TorLauncher {
    public event Action<int> Progress;
    public event Action<string> Exited;
    public int Percent {get;private set;}
    public bool Running {get{ try{return proc!=null && !proc.HasExited;}catch{return false;} }}
    public string DataDir {get{return dataDir;}}
    public int Socks {get;private set;}
    public int Control {get;private set;}
    Process proc;
    string dataDir;

    static readonly object runtimeLock=new object();
    public static string FindTorExe(string configured) {
        var c=(configured??"").Trim().Trim('"');
        if(c.Length>0)return File.Exists(c)?Path.GetFullPath(c):null;
        // Extract only the bundled binaries and public data. Each build uses
        // a separate directory so an upgrade cannot overwrite an active Tor.
        lock(runtimeLock) {
            var module=typeof(Boot).Module;
            var dir=Path.Combine(Boot.Root,"Runtime","Tor-"+module.ModuleVersionId.ToString("N"));
            Directory.CreateDirectory(dir);
            using(var stream=module.Assembly.GetManifestResourceStream("tor-runtime"))
            using(var zip=new System.IO.Compression.ZipArchive(stream)) {
                foreach(var item in zip.Entries) {
                    if(item.Name!=item.FullName || string.IsNullOrEmpty(item.Name))throw new InvalidDataException();
                    var path=Path.Combine(dir,item.Name);
                    using(var src=item.Open())
                    using(var buf=new MemoryStream()) {
                        src.CopyTo(buf);
                        var bytes=buf.ToArray();
                        if(File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(bytes))continue;
                        var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                        try {
                            File.WriteAllBytes(temp,bytes);
                            if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
                        } finally {if(File.Exists(temp))File.Delete(temp);}
                    }
                }
            }
            return Path.Combine(dir,"tor.exe");
        }
    }

    public static string FindLyrebird(string torExe) {
        if(string.IsNullOrEmpty(torExe)) return null;
        foreach(var name in new[]{"lyrebird.exe","obfs4proxy.exe"}) {
            try {
                var dir=Path.GetDirectoryName(torExe);
                if(dir!=null) {
                    var c=Path.Combine(dir,name); if(File.Exists(c)) return c;
                    c=Path.Combine(dir,"PluggableTransports",name);if(File.Exists(c))return c;
                    var up=Path.GetDirectoryName(dir);
                    if(up!=null) { c=Path.Combine(up,name); if(File.Exists(c)) return c; }
                }
            } catch {}
        }
        return null;
    }

    public static string LocalBridges() {
        foreach(var root in new[]{Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86}) {
            var path=Path.Combine(Environment.GetFolderPath(root),"Tor Browser","Browser","TorBrowser","Data","Tor","torrc");
            try {
                if(!File.Exists(path))continue;
                var lines=File.ReadAllLines(path).Select(l=>l.Trim()).ToList();
                if(lines.Contains("UseBridges 1"))return string.Join("\n",lines.Where(l=>l.StartsWith("Bridge obfs4 ",StringComparison.OrdinalIgnoreCase)));
            } catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
        return "";
    }

    public static List<string> ParseBridges(string raw) {
        var list=new List<string>();
        foreach(var line in (raw??"").Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)) {
            var l=line.Trim().Trim('"');
            if(l.Length==0 || l.StartsWith("#")) continue;
            if(l.StartsWith("Bridge ",StringComparison.OrdinalIgnoreCase)) l=l.Substring(7).Trim();
            if(l.Length>0) list.Add(l.Replace("\"",""));
        }
        return list;
    }

    static string Quote(string s) => "\""+(s??"").Replace("\"","")+"\"";

    public bool TryStart(string configuredExe,string bridgesRaw,int socksPort,int controlPort,string torDataDir,out string error) {
        error=null;
        if(Running) return true;
        var exe=configuredExe;
        if(exe==null){ error=Loc.T("tor_not_found"); return false; }
        var bridges=ParseBridges(bridgesRaw);
        var tr=FindLyrebird(exe);
        if(bridges.Any(b=>b.StartsWith("obfs4",StringComparison.OrdinalIgnoreCase)) && tr==null) { error=Loc.T("tor_lyrebird"); return false; }
        if(bridges.Any(b=>b.StartsWith("snowflake",StringComparison.OrdinalIgnoreCase) || b.StartsWith("meek",StringComparison.OrdinalIgnoreCase))) { error=Loc.T("tor_bridge_type"); return false; }
        this.Socks=socksPort; this.Control=controlPort; this.dataDir=torDataDir; this.Percent=0;
        var config=Path.Combine(torDataDir,"torrc");
        try {
            Directory.CreateDirectory(torDataDir);
            File.WriteAllLines(config,bridges.Select(b=>"Bridge "+b),new UTF8Encoding(false));
        } catch(Exception ex){error=ex.Message;return false;}
        var a=new List<string>();
        void Add(string k,string v){ a.Add(k); a.Add(v); }
        Add("-f",Quote(config));
        Add("--SocksPort",socksPort.ToString(CultureInfo.InvariantCulture));
        Add("--ControlPort",controlPort.ToString(CultureInfo.InvariantCulture));
        Add("--DataDirectory",Quote(torDataDir));
        Add("--ClientOnly","1");
        var bin=Path.GetDirectoryName(exe);
        foreach(var name in new[]{"geoip","geoip6"}) {
            var path=Path.Combine(bin,name);
            if(File.Exists(path))Add(name=="geoip"?"--GeoIPFile":"--GeoIPv6File",Quote(path));
        }
        Add("--CookieAuthentication","1");
        Add("--Log",Quote("notice stdout"));
        if(bridges.Count>0) Add("--UseBridges","1");
        if(tr!=null && bridges.Any(b=>b.StartsWith("obfs4",StringComparison.OrdinalIgnoreCase)))
            Add("--ClientTransportPlugin",Quote("obfs4 exec "+Path.GetFileName(tr)));
        try {
            proc=new Process {
                StartInfo=new ProcessStartInfo(exe) {
                    UseShellExecute=false, CreateNoWindow=true, WindowStyle=ProcessWindowStyle.Hidden,
                    RedirectStandardOutput=true, RedirectStandardError=true,
                    Arguments=string.Join(" ",a),
                    WorkingDirectory=Path.GetDirectoryName(tr??exe)??Boot.Root,
                },
                EnableRaisingEvents=true,
            };
            proc.OutputDataReceived+=(s2,e2)=>ParseLog(e2.Data);
            proc.ErrorDataReceived+=(s2,e2)=>ParseLog(e2.Data);
            proc.Exited+=(s2,e2)=>{ int c; try{c=proc?.ExitCode??-1;}catch{c=-1;} Exited?.Invoke(string.Format(Loc.T("tor_exited"),c)); };
            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            return true;
        } catch(Exception ex){ error=ex.Message; Stop(); return false; }
    }

    void ParseLog(string line) {
        if(string.IsNullOrEmpty(line)) return;
        var m=Regex.Match(line,@"Bootstrapped (\d+)%");
        if(m.Success) {
            int p;
            if(int.TryParse(m.Groups[1].Value,NumberStyles.Integer,CultureInfo.InvariantCulture,out p)) {
                Percent=Math.Max(Percent,p);
                Progress?.Invoke(Percent);
            }
        }
    }

    public void Stop() {
        try { if(proc!=null && !proc.HasExited) { proc.Kill(); proc.WaitForExit(2500); } } catch {}
        proc?.Dispose();
        proc=null;
    }

    public bool NewIdentity() {
        if(string.IsNullOrEmpty(dataDir)) return false;
        try {
            var cookie=Path.Combine(dataDir,"control_auth_cookie");
            if(!Running || !File.Exists(cookie)) return false;
            var hex=string.Concat(File.ReadAllBytes(cookie).Select(b=>b.ToString("x2")));
            using(var tcp=new TcpClient()) {
                tcp.ReceiveTimeout=4000; tcp.SendTimeout=4000;
                tcp.Connect("127.0.0.1",Control);
                var st=tcp.GetStream();
                Write(st,"AUTHENTICATE "+hex+"\r\n");
                var r1=ReadLine(st);
                if(!r1.StartsWith("250")) return false;
                Write(st,"SIGNAL NEWNYM\r\n");
                var r2=ReadLine(st);
                Write(st,"QUIT\r\n");
                return r2.StartsWith("250");
            }
        } catch { return false; }
    }

    static void Write(NetworkStream s,string cmd) { var b=Encoding.ASCII.GetBytes(cmd); s.Write(b,0,b.Length); s.Flush(); }

    static string ReadLine(NetworkStream s) {
        var sb=new StringBuilder();
        int by;
        while((by=s.ReadByte())!=-1) {
            if(by=='\n') break;
            sb.Append((char)by);
            if(sb.Length>512) break;
        }
        return sb.ToString().Trim();
    }
 }

 sealed class OrderSpacesWindow : Window {
    readonly Browser owner;
    readonly Grid contentHost=new Grid();
    readonly Border frame;
    readonly Grid root;
    readonly RectangleGeometry clipGeometry=new RectangleGeometry();
    readonly Viewbox maxNormalIcon=Ico("max",15,Ink,1.8);
    readonly Viewbox maxRestoredIcon=Ico("restore",15,Ink,1.8);
    bool maximized;
    public OrderSpacesWindow(Browser owner,FrameworkElement card) {
        this.owner=owner;
        Title=Loc.T("order_modal_title");
        Owner=owner;
        FontFamily=UI.Font;
        WindowStyle=WindowStyle.None;
        ResizeMode=ResizeMode.CanResize;
        AllowsTransparency=true;
        Background=new SolidColorBrush(Colors.Transparent);
        ShowInTaskbar=true;
        MinWidth=680;MinHeight=470;
        Width=800;Height=550;
        Left=Math.Max(0,owner.Left+Math.Max(0,(owner.ActualWidth-Width)/2));
        Top=Math.Max(0,owner.Top+Math.Max(0,(owner.ActualHeight-Height)/2));
        WindowStartupLocation=WindowStartupLocation.Manual;
        var chrome=new WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(9),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false};
        WindowChrome.SetWindowChrome(this,chrome);
        UseLayoutRounding=true;
        frame=new Border{CornerRadius=new CornerRadius(R(18)),Background=Paper,BorderBrush=Quiet,BorderThickness=new Thickness(1),Margin=new Thickness(9),SnapsToDevicePixels=true,
            Effect=new DropShadowEffect{BlurRadius=44,ShadowDepth=0,Opacity=.45,Direction=90,Color=Colors.Black}};
        root=new Grid();
        root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(46)});
        root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        var captionGrid=new Grid{Background=Surface};
        captionGrid.ColumnDefinitions.Add(new ColumnDefinition());
        captionGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(42)});
        captionGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(42)});
        captionGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(50)});
        var dragArea=new Border{Background=Clear,HorizontalAlignment=H.Stretch,Cursor=Cursors.SizeAll};
        dragArea.MouseLeftButtonDown+=CaptionMouseDown;
        var brand=Row();brand.Margin=new Thickness(12,0,0,0);brand.VerticalAlignment=V.Center;
        var tile=new Border{Width=24,Height=24,CornerRadius=new CornerRadius(12),Background=Gold};
        tile.Child=Ico("planet",15,AccentInk,2);
        brand.Children.Add(tile);
        var title=Txt(Loc.T("order_modal_title"),13,Ink,600);title.Margin=new Thickness(10,0,0,0);title.VerticalAlignment=V.Center;
        brand.Children.Add(title);
        var hint=Txt("Ctrl+Space",10.5,Gray,600);hint.VerticalAlignment=V.Center;hint.Margin=new Thickness(12,0,0,0);
        hint.Opacity=.85;
        var pill=new Border{Background=Clear,BorderBrush=Quiet,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(8,2,8,2),Child=hint,VerticalAlignment=V.Center,Margin=new Thickness(12,0,0,0)};
        brand.Children.Add(pill);
        dragArea.Child=brand;
        Grid.SetColumn(dragArea,0);captionGrid.Children.Add(dragArea);
        var minBtn=CaptionBtn(Ico("min",14,Ink,2.2),()=>WindowState=WindowState.Minimized,Hot);
        Grid.SetColumn(minBtn,1);captionGrid.Children.Add(minBtn);
        maxRestoredIcon.Visibility=Vis.Collapsed;
        var maxHost=new Grid{Width=42,Height=46};
        maxHost.Children.Add(maxNormalIcon);maxHost.Children.Add(maxRestoredIcon);
        var maxBtn=CaptionBtnHost(maxHost,()=>ToggleMaximized(),Hot);
        Grid.SetColumn(maxBtn,2);captionGrid.Children.Add(maxBtn);
        var closeIconA=Ico("close",15,Ink,2.2);
        var closeIconB=Ico("close",15,new SolidColorBrush(Colors.White),2.2);
        closeIconB.Visibility=Vis.Collapsed;
        var closeHost=new Grid{Width=50,Height=46};closeHost.Children.Add(closeIconA);closeHost.Children.Add(closeIconB);
        var closeBtn=CaptionBtnHost(closeHost,Close,Danger);
        closeBtn.MouseEnter+=(s,e)=>{closeIconA.Visibility=Vis.Collapsed;closeIconB.Visibility=Vis.Visible;};
        closeBtn.MouseLeave+=(s,e)=>{closeIconA.Visibility=Vis.Visible;closeIconB.Visibility=Vis.Collapsed;};
        Grid.SetColumn(closeBtn,3);captionGrid.Children.Add(closeBtn);
        var caption=new Border{Background=Surface,BorderBrush=Quiet,BorderThickness=new Thickness(0,0,0,1),Child=captionGrid};
        Grid.SetRow(caption,0);root.Children.Add(caption);
        contentHost.Background=Paper;
        Grid.SetRow(contentHost,1);root.Children.Add(contentHost);
        contentHost.Children.Add(card);
        root.Clip=clipGeometry;
        frame.Child=root;
        Content=frame;
        frame.SizeChanged+=(s2,e2)=>UpdateClip();
        StateChanged+=(s2,e2)=>OnWindowState();
        KeyDown+=WindowKeyDown;
        Loaded+=(s2,e2)=>{ Focus(); UpdateClip(); PlayOpenAnimation(); };
    }
    public void UpdateCard(FrameworkElement card) {
        contentHost.Children.Clear();
        contentHost.Children.Add(card);
    }
    void CaptionMouseDown(object s,MouseButtonEventArgs e) {
        if(e.ChangedButton!=MouseButton.Left) return;
        if(e.ClickCount==2){ToggleMaximized();return;}
        if(WindowState==WindowState.Normal) DragMove();
    }
    void ToggleMaximized() => WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
    void OnWindowState() {
        maximized=WindowState==WindowState.Maximized;
        frame.Margin=new Thickness(maximized?0:9);
        frame.BorderThickness=new Thickness(maximized?0:1);
        frame.CornerRadius=new CornerRadius(maximized?0:R(18));
        frame.Effect=maximized?null:new DropShadowEffect{BlurRadius=44,ShadowDepth=0,Opacity=.45,Direction=90,Color=Colors.Black};
        maxNormalIcon.Visibility=maximized?Vis.Collapsed:Vis.Visible;
        maxRestoredIcon.Visibility=maximized?Vis.Visible:Vis.Collapsed;
        UpdateClip();
    }
    void UpdateClip() {
        double r=maximized?0:R(18);
        if(frame.ActualWidth>1 && frame.ActualHeight>1) clipGeometry.Rect=new Rect(0,0,frame.ActualWidth,frame.ActualHeight);
        clipGeometry.RadiusX=r;clipGeometry.RadiusY=r;
    }
    void PlayOpenAnimation() {
        Opacity=0;
        var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
        frame.RenderTransform=new ScaleTransform(.965,.965);
        frame.RenderTransformOrigin=new Point(.5,.5);
        BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(170)){EasingFunction=ease});
        ((ScaleTransform)frame.RenderTransform).BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(.965,1,TimeSpan.FromMilliseconds(240)){EasingFunction=ease});
        ((ScaleTransform)frame.RenderTransform).BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(.965,1,TimeSpan.FromMilliseconds(240)){EasingFunction=ease});
    }
    Button CaptionBtn(UIElement icon,Action action,Brush hover) {
        return CaptionBtnHost(new Grid{Width=42,Height=46,Children={icon}},action,hover);
    }
    Button CaptionBtnHost(Grid content,Action action,Brush hover) {
        var b=new Button{Content=content,Background=Clear,BorderThickness=new Thickness(0),Cursor=Cursors.Hand,Padding=new Thickness(0),HorizontalContentAlignment=H.Stretch,VerticalContentAlignment=V.Stretch,Focusable=false};
        b.Click+=(s,e)=>action();
        var tpl=new ControlTemplate(typeof(Button));
        var border=new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Button.BackgroundProperty));
        var cp=new FrameworkElementFactory(typeof(ContentPresenter));
        border.AppendChild(cp);
        tpl.VisualTree=border;
        b.Template=tpl;
        b.MouseEnter+=(s,e)=>b.Background=hover;
        b.MouseLeave+=(s,e)=>b.Background=Clear;
        return b;
    }
    void WindowKeyDown(object s,KeyEventArgs e) {
        var mod=Keyboard.Modifiers;Key key=e.Key==Key.System?e.SystemKey:e.Key;
        if(key==Key.Escape){Close();e.Handled=true;return;}
        if(mod==ModifierKeys.Control && key==Key.Space){owner.CycleSpace(1);e.Handled=true;return;}
        bool editing=e.OriginalSource is TextBox;
        if(mod==ModifierKeys.None && !editing && key>=Key.D1 && key<=Key.D9) {
            int idx=key-Key.D1;
            if(idx<owner.OrderSpaceCount) owner.SwitchSpace(owner.OrderSpaceId(idx));
            e.Handled=true;
        }
    }
 }
}
