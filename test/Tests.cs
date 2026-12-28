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
    async Task Capture(string name) {
        await Task.Delay(250);
        frame.UpdateLayout();double w=frame.ActualWidth,h=frame.ActualHeight;
        var image=new RenderTargetBitmap((int)w,(int)h,96,96,PixelFormats.Pbgra32);
        image.Render(frame);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(image));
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
            Note("ALL PASSED");
        } catch(Exception ex){Note("FAIL "+ex);}
        finally{Close();}
    }
 }
}
