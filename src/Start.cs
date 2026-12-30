using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using static StenBrowser.UI;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;
using Shape=System.Windows.Shapes.Path;

namespace StenBrowser {
 partial class Browser {
    static readonly ImageSource Valley=Bitmap(new MemoryStream(Boot.Bytes("valley")));
    static ImageSource customWallCache;
    static string customWallKey="";
    static ImageSource LoadCustomWallpaper(string path) {
        if(string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
        if(path==customWallKey && customWallCache!=null) return customWallCache;
        customWallKey=path;
        customWallCache=BitmapFile(path,1920);
        return customWallCache;
    }
    static Brush Wallpaper(int theme,string customPath=null) {
        if(theme==1)return new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#FFF5CA"),(Color)ColorConverter.ConvertFromString("#FFCE3B"),63);
        if(theme==2)return new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#373935"),(Color)ColorConverter.ConvertFromString("#171916"),73);
        if(theme==3) {
            var img=LoadCustomWallpaper(customPath);
            if(img!=null) return new ImageBrush(img){Stretch=Stretch.UniformToFill};
        }
        var valley=theme==4?Dusk.Value:theme==5?North.Value:Valley;
        return new ImageBrush(valley){Stretch=Stretch.Fill,AlignmentY=AlignmentY.Bottom};
    }
    static FrameworkElement Wordmark(bool dark,bool tor=false,bool white=false) {
        var row=Row();row.HorizontalAlignment=H.Center;
        row.Children.Add(Brand(74,true,!dark));
        // Custom geometric lettering for the start screen.
        var letters=new Shape {Fill=white?White:dark?Gold:ColorOf("#20201D"),Data=Geometry.Parse(
            "F0 M51 18 L37.5 21 C36 15 32 12 25 12 C19 12 15.5 14.7 15.5 18.5 C15.5 22.5 18.4 24 28.5 26.5 C44.5 30 52 35 52 47 C52 60.5 40.5 68 25.5 68 C11.5 68 2 61 0 48 L13.8 45 C15 52 20 55 27 55 C34 55 37 52.5 37 48.5 C37 44 33.5 42.3 23 40 C9 37 1 32 1 20 C1 7 11.3 0 25.7 0 C39.7 0 48.5 6 51 18 Z "+
            "M62 6H76V18H89V30H76V49Q76 57 89 54V66Q62 72 62 51V30H54V18H62Z "+
            "M142 46H106C107 53 112 56.5 118.5 56.5 Q126 56.5 130 50.8 L141 56 Q134 68 118 68 C102 68 91.5 58 91.5 42 C91.5 27 102.5 16.6 117 16.6 C134 16.6 144 28 142 46 Z M106 37H128 Q126.5 28 117 28 Q108.5 28 106 37Z "+
            "M148 18H162V24 Q167 16.5 177.2 16.5 C190 16.5 196 24.8 196 37V66.5H181.5V39 C181.5 32 178.4 29.5 172.7 29.5 C166.5 29.5 162.5 33.8 162.5 40V66.5H148Z "+
            "M205 1.5 H233.5 C246.5 1.5 254 7.8 254 18 C254 25 250 29.8 244 31.8 C251.8 33.5 257 39.2 257 47.5 C257 59.5 248.2 66.5 234.5 66.5 H205 Z M219.5 13 V27.5 H231 C236.5 27.5 239.8 24.8 239.8 20.2 C239.8 15.6 236.5 13 231 13 Z M219.5 38.5 V55 H232.5 C238.5 55 242.3 52 242.3 46.7 C242.3 41.5 238.5 38.5 232.5 38.5 Z "+
            "M263 18 H277 V25.5 C279.4 19.8 283.8 16.6 289.8 16.6 C291.2 16.6 292.4 16.8 293.2 17.1 V30.8 C292 30.4 290.6 30.2 289 30.2 C281.8 30.2 277.5 34.5 277.5 42.5 V66.5 H263 Z "+
            "M320.5 16.6 C336.2 16.6 346 27.2 346 42.3 C346 57.4 336.2 68 320.5 68 C304.8 68 295 57.4 295 42.3 C295 27.2 304.8 16.6 320.5 16.6 Z M320.5 28.2 C313.2 28.2 309.5 33.8 309.5 42.3 C309.5 50.8 313.2 56.4 320.5 56.4 C327.8 56.4 331.5 50.8 331.5 42.3 C331.5 33.8 327.8 28.2 320.5 28.2 Z "+
            "M349 18 H364 L370.8 48 L378.2 18 H391.8 L399.2 48 L406 18 H421 L407 66.5 H392.2 L385 37.5 L377.8 66.5 H363 Z "+
            "M465.5 30.2 L453.2 32.8 C452.4 28.8 449.5 26.8 444.8 26.8 C440.6 26.8 438 28.6 438 31.3 C438 34 440.2 35.1 446.8 36.4 C459.5 38.9 466.5 42.7 466.5 51.8 C466.5 62.2 457.8 68 445.5 68 C433.6 68 425.8 63 424 53.5 L436.5 50.7 C437.5 55.2 440.8 57.5 446 57.5 C450.6 57.5 453.2 55.6 453.2 52.8 C453.2 49.9 450.7 48.7 443.6 47.2 C431.8 44.8 425.1 40.9 425.1 32 C425.1 22.4 433.2 16.6 444.9 16.6 C456 16.6 463.4 21.2 465.5 30.2 Z "+
            "M521 46 H485 C486 53 491 56.5 497.5 56.5 Q505 56.5 509 50.8 L520 56 Q513 68 497 68 C481 68 470.5 58 470.5 42 C470.5 27 481.5 16.6 496 16.6 C513 16.6 523 28 521 46 Z M485 37 H507 Q505.5 28 496 28 Q487.5 28 485 37 Z "+
            "M527 18 H541 V25.5 C543.4 19.8 547.8 16.6 553.8 16.6 C555.2 16.6 556.4 16.8 557.2 17.1 V30.8 C556 30.4 554.6 30.2 553 30.2 C545.8 30.2 541.5 34.5 541.5 42.5 V66.5 H527 Z"),
            Stretch=Stretch.Uniform,Height=64,Width=525,Margin=new Thickness(15,0,0,1),VerticalAlignment=V.Center};
        row.Children.Add(letters);
        if(tor) {
            var suffix=new Shape {Fill=dark?Gold:ColorOf("#513483"),Stretch=Stretch.Uniform,Height=64,Width=140,
                VerticalAlignment=V.Center,Margin=new Thickness(19,0,0,1),Data=Geometry.Parse(
                "F0 M0 1H54V14H34V66H20V14H0Z "+
                "M69 16C85 16 95 27 95 42C95 57 85 68 69 68C53 68 43 57 43 42C43 27 53 16 69 16Z "+
                "M69 28C61 28 57 34 57 42C57 50 61 56 69 56C77 56 81 50 81 42C81 34 77 28 69 28Z "+
                "M101 18H115V26Q119 15 132 17V31Q117 29 115 42V66H101Z")};
            row.Children.Add(suffix);
        }
        System.Windows.Automation.AutomationProperties.SetName(row,tor?Loc.T("tor_home_title"):"StenBrowser");
        return row;
    }
    static bool IsCustomPinKind(string kind) {
        if(string.IsNullOrEmpty(kind)) return true;
        switch(kind) {
            case "google": case "youtube": case "ya": case "vk": case "tg":
            case "github": case "duck": case "bing": case "brave": case "add":
                return false;
            default:
                return true;
        }
    }
    static FrameworkElement SiteIcon(string type,double n,string name="") {
        var g=new Grid {Width=n,Height=n,VerticalAlignment=V.Center,HorizontalAlignment=H.Center};
        void Add(string path,string hex) => g.Children.Add(Vector(path,n,ColorOf(hex)));
        switch(type) {
            case "google":
                Add("M23.5 12.2Q23.5 11 23.3 10H12V14.5H18.4Q18 16.7 16 18.1L19.8 21Q23.5 17.6 23.5 12.2","#4285F4");
                Add("M12 24Q16.9 24 19.8 21L16 18.1Q14.5 19.2 12 19.2Q7 19.1 5.2 14.3L1.15 17.3Q4.7 24 12 24","#34A853");
                Add("M5.2 14.3Q4.4 12 5.2 9.7L1.15 6.7Q-1.2 12 1.15 17.3Z","#FBBC05");
                Add("M12 4.8Q14.9 4.8 17 6.8L20.6 3.3Q17 0 12 0Q4.7 0 1.15 6.7L5.2 9.7Q7 4.8 12 4.8","#EA4335");break;
            case "youtube":
                Add("M1 6Q2 3.6 5 3.6Q12 3.2 19 3.6Q23 3.6 23.6 7.1Q24.4 12 23.6 17Q23 20.2 19 20.4Q12 20.8 5 20.4Q1 20.2 .4 17Q-.5 10 1 6Z","#FF0033");
                Add("M9.6 8.4L16.2 12 9.6 15.6Z","#FFFFFF");break;
            case "ya":
                Add("M18.6 1H12.8Q4.2 1 4.2 8.5Q4.2 12.7 8.9 15.5L3.7 23H8.6L14.1 14.7C10 12.3 8.5 11.1 8.5 8.2Q8.5 4.5 12.8 4.5H14.5V23H18.6Z","#F13419");break;
            case "vk":
                g.Children.Add(Box(null,ColorOf("#0077FF"),n*.3));
                Add("M1.9 6.3H5.1Q5.3 13 9.9 14.6V6.3H13V11Q16.1 10.2 17.7 6.3H21Q20.1 10 16.3 12.2Q20 13.2 22 18H18.3Q16.5 14.5 13 14V18Q2.7 18 1.9 6.3Z","#FFFFFF");break;
            case "tg":
                g.Children.Add(Box(null,ColorOf("#27A8E9"),n));
                Add("M4 11L18.3 5.6Q19.5 5.2 19.2 6.9L17 18Q16.7 19.4 15.3 18.6L10.5 15.1Q9.6 14.5 10.5 13.6L16 8.6Q16.2 8.3 15.7 8.5L8.1 13.1Q7.6 13.4 6.7 13.1L3.7 12.2Q2.6 11.9 4 11Z","#FFFFFF");break;
            case "github":
                Add("M12 .3C5.4 .3 0 5.7 0 12.3C0 17.6 3.4 22 8.2 23.6Q9.1 23.8 9 23V20.6C5 21.6 5 18.7 3.5 17.8Q2.3 16.8 3.8 17C6 17.3 5.4 20.3 9 19Q9.1 17.9 9.9 17.3C5.9 16.9 4.5 15.2 4.5 11.6Q4.5 9.5 6 8Q5.5 6.5 6.1 4.9Q7.4 4.7 9.5 6Q12 5.3 14.7 6Q16.7 4.7 18 4.9Q18.6 6.6 18 8Q19.6 9.5 19.5 11.7Q19.5 16.9 14.1 17.4Q15 18.2 15 19.6V23Q15 23.9 16 23.5C20.8 21.8 24 17.4 24 12.3C24 5.7 18.6 .3 12 .3Z",UI.IsDark?"#F3F1E8":"#1E1F23");break;
            case "duck": g.Children.Add(Box(TxtCentered("D",n*.62,White),ColorOf("#DE5833"),n));break;
            case "bing": g.Children.Add(Box(TxtCentered("B",n*.62,White),ColorOf("#008373"),n*.28));break;
            case "brave": g.Children.Add(Box(TxtCentered("B",n*.62,White),ColorOf("#FB542B"),n));break;
            case "add": g.Children.Add(Ico("plus",n,Ink,1.65)); break;
            default:g.Children.Add(TxtCentered(String.IsNullOrWhiteSpace(name)?"•":StringInfo.GetNextTextElement(name).ToUpper(),n*.78,Ink));break;
        }
        return g;
    }
    static TextBlock TxtCentered(string text,double size,Brush color) {
        var t=Txt(text,size,color,700);t.HorizontalAlignment=H.Center;return t;
    }
    string GreetingText() {
        if(!string.IsNullOrWhiteSpace(prefs.CustomGreeting)) return prefs.CustomGreeting.Trim();
        int h=DateTime.Now.Hour;
        if(h>=5 && h<12) return Loc.T("greeting_morning");
        if(h>=12 && h<18) return Loc.T("greeting_day");
        if(h>=18 && h<23) return Loc.T("greeting_evening");
        return Loc.T("greeting_night");
    }
    void UpdateClocks() {
        var now=DateTime.Now;
        var ci=CultureInfo.GetCultureInfo(Loc.CultureFor(prefs.Language));
        var day=now.ToString("dddd, d MMMM",ci);
        string fmt=prefs.Clock24?(prefs.ShowSeconds?"HH:mm:ss":"HH:mm"):(prefs.ShowSeconds?"h:mm:ss tt":"h:mm tt");
        foreach(var tab in tabs) {
            if(tab.Time!=null) {
                tab.Time.Text=now.ToString(fmt,ci);
                tab.Date.Text=char.ToUpperInvariant(day[0])+day.Substring(1);
            }
            if(tab.Greeting!=null) tab.Greeting.Text=GreetingText();
        }
    }
    void RefreshHomes() {
        foreach(var t in tabs) {
            string input=t.Query?.Text;
            if(t.Home!=null) {t.Host.Children.Remove(t.Home);t.Home=null;}
            if(t.IsHome && !t.IsSettings) { BuildHome(t);t.Query.Text=input??"";}
        }
        torWindow?.RefreshHome();
        UpdateClocks();Dirty();
    }
    void BuildHome(Tab t) {
        if(t.Home!=null || t.IsSettings)return;
        int theme=t.Private?2:prefs.Theme;
        bool hasCustom=theme==3 && LoadCustomWallpaper(prefs.CustomWallpaper)!=null;
        if(theme==3 && !hasCustom) theme=0;
        bool dark=theme==2 || theme>=4 || hasCustom || (theme==0 && (UI.IsDark || prefs.WallpaperDim>=45));
        var home=t.Home=HomeSurface(theme);
        t.Host.Children.Insert(0,home);
        var stack=new StackPanel {HorizontalAlignment=H.Center,VerticalAlignment=V.Top};
        var title=Wordmark(dark,false,theme>=4 || hasCustom || (theme==0 && dark));
        bool showTitle=t.Private || prefs.ShowHomeLogo;
        if(showTitle) stack.Children.Add(title);
        if(theme==0 || hasCustom)title.Effect=Shadow(18,dark?.24:.10,4);
        if(prefs.ShowGreeting && !t.Private) {
            t.Greeting=TxtCentered(GreetingText(),20,dark?White:AccentInk);
            t.Greeting.FontWeight=FontWeights.SemiBold;
            t.Greeting.Margin=new Thickness(0,12,0,0);
            if(theme==0 || theme==3) t.Greeting.Effect=Shadow(8,.55,2);
            stack.Children.Add(t.Greeting);
        } else t.Greeting=null;
        var bar=HomeSearch(prefs.Engine,false,n=>{prefs.Engine=n;RefreshHomes();t.Query.Focus();},
            text=>{Select(t);GoUser(t,text);},out var query);
        t.Query=query;
        query.GotKeyboardFocus+=(s,e)=>{if(current!=t)Select(t);};
        stack.Children.Add(bar);ConnectSearch(query,bar);
        var shortcuts=new WrapPanel{HorizontalAlignment=H.Center,Margin=new Thickness(0,25,0,0)};
        if(prefs.Shortcuts && !t.Private) {
            foreach(var pin in prefs.Pins)shortcuts.Children.Add(PinButton(t,pin,dark));
            if(prefs.Pins.Count<12) shortcuts.Children.Add(PinButton(t,null,dark));
            stack.Children.Add(shortcuts);
        }
        if(t.Private) {
            var hint=Row();hint.HorizontalAlignment=H.Center;hint.Margin=new Thickness(0,25,0,0);
            hint.Children.Add(Ico("private",23,Gold));hint.Children.Add(Txt("  "+Loc.T("private_tab"),16,White,600));stack.Children.Add(hint);
            var subtitle=Txt(Loc.T("private_hint"),14,ColorOf("#E8E6DD"));
            subtitle.Margin=new Thickness(8,8,8,0);subtitle.TextAlignment=TextAlignment.Center;subtitle.TextWrapping=TextWrapping.Wrap;
            stack.Children.Add(subtitle);
        }
        home.Children.Add(stack);
        var clock=new StackPanel {HorizontalAlignment=H.Left,VerticalAlignment=V.Bottom,Margin=new Thickness(34,0,0,28)};
        t.Time=Txt("",43,theme==1?AccentInk:White,600);clock.Children.Add(t.Time);
        t.Date=Txt("",15,theme==1?AccentInk:White,500);t.Date.Margin=new Thickness(2,-1,0,0);clock.Children.Add(t.Date);
        if(theme==0 || theme==3)clock.Effect=Shadow(8,.65,2);
        t.Date.Visibility=prefs.ShowDate?Visibility.Visible:Visibility.Collapsed;
        if(prefs.Clock)home.Children.Add(clock);

        var bottomRight=Row();bottomRight.HorizontalAlignment=H.Right;bottomRight.VerticalAlignment=V.Bottom;bottomRight.Margin=new Thickness(0,0,30,28);
        var pillBg=theme==1?ColorOf("#88FFFFFF"):ColorOf("#B3232421");
        var pillHover=theme==1?White:ColorOf("#E6232421");
        var pillFg=theme==1?AccentInk:White;
        var openFileRow=Row();openFileRow.Children.Add(Ico("folder",15,pillFg,1.9));openFileRow.Children.Add(Txt("  "+Loc.T("open_file"),13.5,pillFg,600));
        var openFileBtn=Btn(openFileRow,Loc.T("open_file")+"  ·  Ctrl+O",()=>PickAndOpenFiles(),142,40,22,pillBg,pillHover);
        openFileBtn.Margin=new Thickness(0,0,10,0);
        var content=Row();content.Children.Add(Ico("edit",15,pillFg,1.9));content.Children.Add(Txt("  "+Loc.T("customize"),13.5,pillFg,600));
        var customize=Btn(content,Loc.T("settings"),()=>OpenSettingsTab("appearance"),132,40,22,pillBg,pillHover);
        bottomRight.Children.Add(openFileBtn);
        if(!t.Private)bottomRight.Children.Add(customize);
        home.Children.Add(bottomRight);
        void Resize() {
            double w=home.ActualWidth,h=home.ActualHeight;if(w<1||h<1)return;
            bool small=w<660 || h<540;
            double scale=Math.Max(1,Math.Min(1.27,Math.Min(w/1620.0,h/915.0)));
            stack.LayoutTransform=new ScaleTransform(scale,scale);
            stack.Width=Math.Max(185,Math.Min(692,w*(w<820?.88:.62)));
            if(w<1030&&w>=820) stack.Width=Math.Min(w*.75,636);
            title.Height=74;
            double titleScale=Math.Min(small?.78:1,stack.Width/615);
            title.LayoutTransform=new ScaleTransform(titleScale,titleScale);
            bar.Margin=new Thickness(0,small?18:(prefs.ShowGreeting&&!t.Private?22:32),0,0);
            bar.Height=small?54:64;
            shortcuts.Margin=new Thickness(0,small?15:25,0,0);
            int count=shortcuts.Children.Count;
            int perRow=Math.Max(1,Math.Min(Math.Min(count,6),(int)(stack.Width/68)));
            if(count==6 && perRow<6 && perRow>=3)perRow=3;
            double sw=Math.Floor(Math.Min(Math.Min(98,w*.093+13),stack.Width/perRow));
            if(w<650)sw=Math.Floor(Math.Min(95,stack.Width/perRow));
            shortcuts.Width=sw*perRow;
            foreach(FrameworkElement btn in shortcuts.Children)btn.Width=sw;
            query.FontSize=UI.FS(w<480?14:17);
            int rows=(int)Math.Ceiling((double)count/perRow);
            double desired=h*(small?.14:h>900?.23:.20);
            if(!showTitle)desired+=Math.Min(74,h*.1);
            double top=Math.Max(11,Math.Min(desired,h*.63-(small?136:172)-rows*90));
            if(h>650 && rows<=1)top=desired;
            if(h<600 && rows>1)shortcuts.LayoutTransform=new ScaleTransform(.83,.83);
            else shortcuts.LayoutTransform=Transform.Identity;
            stack.Margin=new Thickness(0,top,0,0);
            clock.Visibility=w>=485 && h>=465?Visibility.Visible:Visibility.Collapsed;
            openFileBtn.Visibility=w>430 && h>420?Visibility.Visible:Visibility.Collapsed;
            bottomRight.Visibility=w>285 && h>420?Visibility.Visible:Visibility.Collapsed;
        }
        home.SizeChanged+=(s,e)=>Resize();UpdateClocks();
        home.MouseDown+=(s,e)=>{if(e.OriginalSource==home) {Select(t);Keyboard.ClearFocus();}};
        if(t==current && AnimationsEnabled) {
            FadeIn(title,250,10);
            if(t.Greeting!=null) FadeIn(t.Greeting,230,8,30);
            FadeIn(bar,230,12,48);
            int index=0;
            foreach(UIElement pin in shortcuts.Children) FadeIn(pin,215,10,74+18*index++);
            FadeIn(clock,260,8,90);
            FadeIn(bottomRight,260,8,105);
        }
    }
    Button PinButton(Tab t,Link pin,bool dark) {
        bool add=pin==null;
        string label=add?Loc.T("add"):pin.Name;
        var sp=new StackPanel();
        var icon=SiteIcon(add?"add":pin.Kind,add?27:30,label);
        var disc=Box(icon,add?(UI.IsDark?ColorOf("#CC282A25"):ColorOf("#BFFFFFFF")):Surface,28);disc.Width=disc.Height=54;
        disc.HorizontalAlignment=H.Center;disc.Effect=Shadow(9,UI.IsDark?.35:.10,3);sp.Children.Add(disc);
        if(!add && !t.Private && IsCustomPinKind(pin.Kind)) {
            var cached=FaviconCache.TryGet(pin.Url);
            if(cached!=null) {
                var img=new Image{Source=cached,Width=30,Height=30,Stretch=Stretch.Uniform};
                RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
                disc.Child=img;
            } else {
                string pinUrl=pin.Url;
                Task.Run(async()=>{
                    var fetched=await FaviconCache.GetOrFetchAsync(pinUrl);
                    if(fetched==null) return;
                    _=Dispatcher.BeginInvoke(new Action(()=>{
                        if(closing || t.Closed) return;
                        var img=new Image{Source=fetched,Width=30,Height=30,Stretch=Stretch.Uniform};
                        RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
                        disc.Child=img;
                    }),DispatcherPriority.Background);
                });
            }
        }
        var text=TxtCentered(label,13.5,dark?White:AccentInk);text.FontWeight=FontWeights.SemiBold;text.Margin=new Thickness(3,8,3,0);
        if(dark)text.Effect=Shadow(6,.48,1);
        if(prefs.ShowShortcutLabels)sp.Children.Add(text);
        var btn=Btn(sp,add?Loc.T("add_shortcut"):pin.Url,()=>{if(add)EditPin(null);else { Select(t);Go(t,pin.Url); }},98,prefs.ShowShortcutLabels?96:72,18,Clear,ColorOf(UI.IsDark?"#33FFFFFF":"#46FFFFFF"));
        btn.MouseEnter+=(s,e)=>UI.AnimateY(disc,-5,160);
        btn.MouseLeave+=(s,e)=>UI.AnimateY(disc,0,160);
        if(!add) {
            var menu=Menu();
            Option(menu,Loc.T("open_in_new_tab"),()=>NewTab(pin.Url),"plus");
            Option(menu,Loc.T("copy_url"),()=>CopyText(pin.Url),"copy");
            Option(menu,Loc.T("edit"),()=>EditPin(pin),"edit");
            Option(menu,Loc.T("remove"),()=>{prefs.Pins.Remove(pin);RefreshHomes();},"trash");btn.ContextMenu=menu;
            btn.PreviewMouseDown+=(s,e)=>{if(e.ChangedButton==MouseButton.Middle)NewTab(pin.Url,false,false);};

            // Drag & drop: reorder pins OR drag any pin onto tab strip / bookmarks bar!
            Point pStart=default(Point);bool pArmed=false;
            btn.PreviewMouseLeftButtonDown+=(s,e)=>{pStart=e.GetPosition(btn);pArmed=true;};
            btn.PreviewMouseMove+=(s,e)=>{
                if(!pArmed || e.LeftButton!=MouseButtonState.Pressed)return;
                var cur=e.GetPosition(btn);
                if(Math.Abs(cur.X-pStart.X)>10 || Math.Abs(cur.Y-pStart.Y)>10) {
                    pArmed=false;
                    var data=new DataObject();
                    data.SetData("StenBrowser.Link",pin);
                    data.SetData("StenBrowser.Pin",pin);
                    data.SetData(DataFormats.UnicodeText,pin.Url);
                    data.SetData(DataFormats.Text,pin.Url);
                    DragDrop.DoDragDrop(btn,data,DragDropEffects.Move|DragDropEffects.Copy|DragDropEffects.Link);
                }
            };
            btn.PreviewMouseLeftButtonUp+=(s,e)=>pArmed=false;
            btn.AllowDrop=true;
            btn.DragOver+=(s,e)=>{
                if(e.Data.GetDataPresent("StenBrowser.Pin")) { e.Effects=DragDropEffects.Move; e.Handled=true; }
            };
            btn.Drop+=(s,e)=>{
                if(e.Data.GetData("StenBrowser.Pin") is Link srcPin && srcPin!=pin && prefs.Pins.Contains(srcPin)) {
                    int targetIx=prefs.Pins.IndexOf(pin);
                    prefs.Pins.Remove(srcPin);
                    prefs.Pins.Insert(targetIx,srcPin);
                    RefreshHomes();
                    e.Handled=true;
                }
            };
        }
        return btn;
    }
 }
}
