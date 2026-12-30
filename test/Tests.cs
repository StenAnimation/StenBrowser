using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Microsoft.Web.WebView2.Core;

namespace StenBrowser {
 partial class Browser {
    string logdir=AppDomain.CurrentDomain.BaseDirectory;
    void Note(string msg) => File.AppendAllText(Path.Combine(logdir,"checks.txt"),DateTime.Now.ToString("HH:mm:ss")+" "+msg+"\n");
    void Require(bool condition,string msg) {
        if(!condition)throw new Exception("FAIL "+msg); Note("OK  "+msg);
    }
    async Task Capture(string name,FrameworkElement frame=null) {
        frame=frame??this.frame;
        await Task.Delay(450);
        frame.UpdateLayout();double w=frame.ActualWidth,h=frame.ActualHeight;
        var image=new RenderTargetBitmap((int)w,(int)h,96,96,PixelFormats.Pbgra32);
        if(frame==sidebar) {
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen())dc.DrawRectangle(new VisualBrush(frame),null,new Rect(0,0,w,h));
            image.Render(visual);
        } else image.Render(frame);
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(image));
        using(var file=File.Create(Path.Combine(logdir,name+".png")))enc.Save(file);
        Note(name+" "+w+"x"+h+" margin "+frame.Margin);
    }
    async Task Until(Func<bool> predicate,int ms=6000) {
        for(int i=0;i<ms/100;i++){if(predicate())return;await Task.Delay(100);}
        if(!predicate())throw new Exception("Timeout "+current.Title+" "+current.Url);
    }
    string Serve() {
        var server=new TcpListener(IPAddress.Loopback,0);server.Start();
        Task.Run(async ()=>{
            while(true) {
                var sock=await server.AcceptTcpClientAsync();
                _=Task.Run(async ()=>{
                    try{
                        using(sock)using(var stream=sock.GetStream()) {
                            var buffer=new byte[4096];var count=await stream.ReadAsync(buffer,0,4096);
                            string path=Encoding.UTF8.GetString(buffer,0,count).Split(' ')[1];
                            string body="<meta charset='UTF-8'><title>StenBrowser "+path+"</title><h1>Тест страницы "+path+"</h1><a href='/next'>Дальше</a>";
                            var bytes=Encoding.UTF8.GetBytes(body);
                            var header=Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: "+bytes.Length+"\r\nConnection: close\r\n\r\n");
                            await stream.WriteAsync(header,0,header.Length);await stream.WriteAsync(bytes,0,bytes.Length);
                        }
                    }catch{}
                });
            }
        });
        return "http://127.0.0.1:"+((IPEndPoint)server.LocalEndpoint).Port;
    }
    static System.Collections.Generic.IEnumerable<T> ChildrenOf<T>(DependencyObject root) where T:DependencyObject {
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++) {
            var child=VisualTreeHelper.GetChild(root,i);
            if(child is T match)yield return match;
            foreach(var item in ChildrenOf<T>(child))yield return item;
        }
    }
    async Task TestHomeAndTor() {
        var page=current;
        var saved=new Preferences();
        var malformed=new Preferences{Theme=99,TorEngine=999,TorWallpaper=3};
        malformed.Normalize();
        Require(malformed.Theme==0 && malformed.TorEngine==-1 && malformed.TorWallpaper==4,"wallpaper and engine validation");
        Require(Addresses.ResolveTor("test & пример",-1).Contains(".onion/?q=test%20%26%20%D0") &&
            Addresses.ResolveTor("example.com/path?q=a",2)=="https://example.com/path?q=a" &&
            Addresses.ResolveTor("test",4)==Addresses.Resolve("test",4) &&
            Addresses.ResolveTor("site:example.com test",2)==Addresses.Resolve("site:example.com test",2) &&
            Addresses.ResolveTor("javascript:alert(1)",0)==null,"Tor address and search handling");
        string onion="2gzyxa5ihm7nsggfxnu52rck2vv4rvmdlkiu3zzui5du4xyclen53wid.onion/";
        Require(Addresses.ResolveTor(onion,-1)=="http://"+onion &&
            Addresses.ResolveTor("https://"+onion,-1)=="https://"+onion,"onion addresses preserve explicit scheme");
        var bundled=await Task.Run(()=>TorLauncher.FindTorExe(""));
        Require(bundled.StartsWith(Boot.Root,StringComparison.OrdinalIgnoreCase) && File.Exists(bundled) &&
            File.Exists(TorLauncher.FindLyrebird(bundled)),"embedded Tor and lyrebird");
        prefs.TorAutoStart=false;
        prefs.TorExePath=Path.Combine(Boot.Root,"missing","tor.exe");
        OpenTorWindow();
        var torRoot=(FrameworkElement)torWindow.Content;
        await Capture("tor-home",torRoot);
        Require(Icon==torWindow.Icon,"Tor icon matches window on opening");
        bool HasText(string text)=>ChildrenOf<TextBlock>(torRoot).Any(t=>t.IsVisible && t.Text==text);
        Require(torWindow.Title=="StenBrowser Tor" && HasText("Полная анонимность") && !HasText("YouTube") &&
            HasText(Loc.T("tor_status_idle")),"Tor home without ordinary widgets, manual connection");
        var query=ChildrenOf<TextBox>(torRoot).Last();
        query.Focus();query.Text="github";
        await Task.Delay(150);
        Require(!suggestions.IsOpen && prefs.History.Count==0,"no regular suggestions or history in Tor");
        var submit=ChildrenOf<Button>(torRoot).Single(b=>b.ToolTip as string==Loc.T("find_btn"));
        submit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(HasText(Loc.T("tor_connect_first")) && query.Text=="github","no navigation before Tor connects");
        Button TabControl(string key)=>ChildrenOf<Button>(torRoot).Last(b=>(b.ToolTip as string??"").StartsWith(Loc.T(key)+" · Ctrl+"));
        TabControl("new_tab").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Task.Delay(150);
        Require(!query.IsVisible && ChildrenOf<TextBox>(torRoot).Last().Text=="","new Tor tab has its own search field");
        TabControl("close_tab").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(query.IsVisible && query.Text=="github","closing Tor tab restores previous query");
        SetTorEngine(4);
        Require(prefs.Engine==saved.Engine && ChildrenOf<TextBox>(torRoot).Last().Text=="github","independent Tor engine retains typed query");
        var oldIcon=Icon;
        int previousAccent=prefs.AccentIndex;
        prefs.AccentIndex=5;ApplyTheme();
        CheckPalette();
        Require(Icon!=oldIcon && Icon==torWindow.Icon,"accent change updates both window icons");
        prefs.AccentIndex=previousAccent;ApplyTheme();
        prefs.TorAutoStart=true;
        torWindow.ConnectIfAutomatic();
        await Until(()=>HasText(Loc.T("tor_missing")));
        torWindow.Width=760;torWindow.Height=490;
        await Capture("tor-missing",torRoot);
        Require(HasText(Loc.T("tor_missing")) && HasText(Loc.T("tor_configure")),"persistent missing Tor message and setup button");
        prefs.AppTheme=0;prefs.TorWallpaper=-1;prefs.Animations=false;prefs.UiScale=1.25;
        ApplyTheme();await Capture("tor-light",torRoot);
        Require(!UI.AnimationsEnabled && HasText(Loc.T("tor_missing")) &&
            ChildrenOf<TextBox>(torRoot).Any(t=>t.Text=="github"),"live theme change with disabled animations retains status and input");
        prefs.AppTheme=2;prefs.TorWallpaper=4;prefs.Animations=true;prefs.UiScale=1;
        ApplyTheme();
        torWindow.Close();
        prefs.TorExePath="";
        OpenSettingsTab("tor");await Capture("tor-settings");
        Width=760;Height=580;await Capture("tor-settings-small");Width=1360;Height=850;
        OpenSettingsTab("appearance");await Capture("appearance");
        CloseTab(current);
        prefs.Theme=5;prefs.ShowShortcutLabels=false;prefs.ShowDate=false;
        prefs.HomeMotion=false;prefs.TorBlockDownloads=true;prefs.TorWallpaper=-1;
        RefreshHomes();await Capture("north");
        Require(!page.Date.IsVisible && !ChildrenOf<TextBlock>(page.Home).Any(t=>t.Text=="YouTube"),
            "hide shortcut labels and date");
        prefs.ShowHomeLogo=false;RefreshHomes();UpdateLayout();
        Require(!ChildrenOf<StackPanel>(page.Home).Any(p=>System.Windows.Automation.AutomationProperties.GetName(p)=="StenBrowser") &&
            page.Query.IsVisible,"hide logo without hiding search");
        Save();
        var loaded=Preferences.Load();
        Require(loaded.Theme==5 && !loaded.HomeMotion && !loaded.ShowShortcutLabels && !loaded.ShowDate &&
            loaded.TorWallpaper==-1 && loaded.TorEngine==4 && loaded.TorBlockDownloads,"save appearance and Tor preferences");
        prefs.ResetDefaults(true);
        Require(prefs.TorEngine==-1 && prefs.TorWallpaper==4 && prefs.HomeMotion && prefs.ShowShortcutLabels,"reset new preferences");
        RefreshHomes();Select(page);UpdateLayout();
    }
    void CheckPalette() {
        Require(sidebar.Background==UI.Paper && bookmarksBar.Background==UI.Paper &&
            translateBar.Background==UI.Paper && orderBar.Background==UI.Paper &&
            divider.Background==UI.Gold && loadingBar.Background==UI.Gold && dropMarker.Background==UI.Gold,
            "first paint uses current palette for panels and dividers");
        var pixel=new byte[4];
        ((BitmapSource)Icon).CopyPixels(new Int32Rect(32,4,1,1),pixel,4,0);
        Require(Color.FromArgb(pixel[3],pixel[2],pixel[1],pixel[0])==UI.GoldColor,"window icon matches accent");
    }

    async void Tests() {
        if(Environment.GetCommandLineArgs().Contains("--interactive")) {
            await Task.Delay(400);WindowState=WindowState.Normal;Width=1250;Height=820;
            var start=current;
            Go(start,Serve()+"/focus");await Until(()=>!start.Busy);
            var second=NewTab();SetSplit(start,second);
            return;
        }
        try {
            Note("begin "+Boot.Root);
            await Capture("initial");
            WindowState=WindowState.Normal;Width=1360;Height=850;
            await Capture("homepage");
            CheckPalette();
            if(Boot.StartupArgs.Contains("--dark-start")) {
                Require(UI.IsDark && prefs.AccentIndex==3,"saved dark startup before any theme toggles");
                PanelFor("downloads");await Capture("downloads-dark",sidebar);
                PanelFor("tabs");await Capture("tabs-dark",sidebar);
                PanelFor("");
            }
            await TestHomeAndTor();
            if(Boot.StartupArgs.Contains("--home-only")){Note("HOME PASSED");return;}
            var a=current;
            Require(a.IsHome && tabs.Count==1,"new tab");
            a.Query.Focus();a.Query.Text="git";
            await Task.Delay(100);Require(suggestions.IsOpen && matches.Count==1,"home matching");
            a.Query.Clear();HideMatches();
            Split();await Capture("dualhome");CloseTab(current);
            Require(Addresses.Web("example.com")=="https://example.com/" && Addresses.Web("localhost:8080")=="http://localhost:8080/" && Addresses.Resolve("погода сегодня",1).StartsWith("https://yandex.ru/search/?text=%"),"addresses and search");
            Require(Addresses.Web("javascript:alert('1')")==null && Addresses.Web("file:///C:/")==null,"reject local / script URL");
            PanelFor("settings");await Capture("settings");if(current.IsSettings)CloseTab(current);PanelFor("");
            Width=900;Height=620;await Capture("small");Width=1360;Height=850;
            string local=Serve();
            Note("navigate "+local);
            Go(a,local+"/first");
            await Until(()=>!a.Busy,14000);
            Note("page "+a.Title+" "+a.Url+" init "+(a.Core!=null));
            if(a.Core==null){await Capture("failure");throw new Exception("WebView startup failed");}
            Require(a.Title=="StenBrowser /first" && a.Core.DocumentTitle==a.Title && prefs.History.Count==1,"render page and keep history");
            AddressFocus();address.Text="first";await Task.Delay(100);Require(suggestions.IsOpen && matches.Count==1,"omnibox matching");
            ContentFocus();
            using(var png=File.Create(Path.Combine(logdir,"site.png")))await a.Core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,png);
            Favorite();Require(prefs.Marks.Count==1,"bookmark");Save();Require(Preferences.Load().Marks.Count==1,"saved profile");
            Go(a,local+"/second");await Until(()=>!a.Busy && a.Title=="StenBrowser /second");
            Back();await Until(()=>!a.Busy && a.Title=="StenBrowser /first");Require(forward.IsEnabled,"back");
            Forward();await Until(()=>!a.Busy && a.Title=="StenBrowser /second");Require(back.IsEnabled,"forward");
            Home(a);await Until(()=>a.IsHome && !a.Busy);Require(a.Web.Visibility==Visibility.Collapsed,"home");
            Back();await Until(()=>!a.IsHome && a.Title=="StenBrowser /second");Require(a.Web.Visibility==Visibility.Visible,"back from home");
            var b=NewTab(null,true);
            AddressFocus();address.Text="second";await Task.Delay(100);Require(!suggestions.IsOpen,"no suggestions from regular history in private");
            ContentFocus();await Capture("private");
            int before=prefs.History.Count;Go(b,local+"/private");await Until(()=>!b.Busy);
            Require(b.Title=="StenBrowser /private"&&b.Core.Profile.IsInPrivateModeEnabled&&prefs.History.Count==before,"private navigation");
            Split();await Task.Delay(350);
            Require(a.Web.IsVisible&&b.Web.IsVisible&&a.Web.ActualWidth>300&&b.Web.ActualWidth>300,"split");
            Select(a);Require(address.Text==a.Url,"active address");Split();
            CloseTab(b);Require(tabs.Count==1&&closed.Count==0,"no private undo");
            var c=NewTab(local+"/third");await Until(()=>!c.Busy);
            CloseTab(c);UndoClose();await Until(()=>!current.Busy);
            Require(tabs.Count==2&&current.Title=="StenBrowser /third","undo close");
            NewTab();PanelFor("history");await Capture("history");PanelFor("");
            PanelFor("tabs");filter.Text="third";Require(list.Children.Count==1,"tab search");PanelFor("");
            prefs.Restore=true;Save();Require(Preferences.Load().Session.Count==3,"restore");
            Go(current,"https://example.org/");await Until(()=>!current.Busy,16000);
            Note("HTTPS "+current.Title+" "+current.Url);
            Require(current.Title.Contains("Example Domain"),"outbound HTTPS");
            prefs.Restore=false;prefs.StartupMode=0;
            CreateSpace();
            int firstSpace=prefs.CurrentSpaceId;
            prefs.Pins.Clear();prefs.Pins.Add(new Link("App A",local+"/a"));
            var group=NewFolder(firstSpace,"QA");
            AssignTabToFolder(a,group.Id);
            var pinned=NewTab(local+"/pinned",false,false,true);
            CreateSpace();
            prefs.Pins.Clear();prefs.Pins.Add(new Link("App B",local+"/b"));
            Save();
            var disk=Preferences.Load();
            Require(disk.Pins.Single().Name=="App B" && disk.Spaces.First(x=>x.Id==firstSpace).Pins.Single().Name=="App A","space shortcuts on disk");
            Require(disk.OrderFolders.Single(x=>x.Id==group.Id).Urls.Contains(a.Url) && disk.Spaces.First(x=>x.Id==firstSpace).PinnedSites.Contains(pinned.Url),"space folders and pinned sites without session restore");
            SwitchSpace(firstSpace);
            Require(prefs.Pins.Single().Name=="App A","switch restores shortcuts");
            Note("ALL PASSED");
        } catch(Exception ex){Note("FAIL "+ex);}
        finally{Close();}
    }
 }
}
