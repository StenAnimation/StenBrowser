using System;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Collections.Generic;
using Microsoft.Win32;
using Path=System.Windows.Shapes.Path;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;

namespace StenBrowser {
 static class UI {
    public static SolidColorBrush ColorOf(string value) {
        try { var b=(SolidColorBrush)new BrushConverter().ConvertFromString(value); b.Freeze(); return b; }
        catch { var fallback=new SolidColorBrush(Colors.SlateGray); fallback.Freeze(); return fallback; }
    }
    public static readonly Brush Clear=Brushes.Transparent, White=Brushes.White;

    public static readonly (string Name,string Hex,string HotHex,string InkHex,string LightBg,string DarkBg)[] Accents = {
        ("Золото","#FFCF36","#FFBD14","#20201D","#FFF3BD","#3B3418"),
        ("Янтарь","#FF9F2E","#F08A14","#20201D","#FFE8C7","#3D2B14"),
        ("Коралл","#FF6B5A","#EB5442","#FFFFFF","#FFE2DE","#3E201C"),
        ("Небо","#3B8FF5","#2577DB","#FFFFFF","#DCEBFF","#192A40"),
        ("Изумруд","#2EC27E","#21A86A","#20201D","#D6F6E7","#163527"),
        ("Лаванда","#8E6CEF","#7855DB","#FFFFFF","#E9E1FF","#2B2142"),
        ("Графит","#4A4C46","#363833","#FFFFFF","#E6E5E0","#323430"),
    };
    public static readonly string[] FontNames = { "Onest", "Segoe UI", "Calibri", "Georgia", "Consolas" };

    public static bool IsDark { get; private set; }
    public static bool AnimationsEnabled { get; set; } = true;
    public static int CornerStyle { get; private set; } = 1;
    public static double UiScale { get; private set; } = 1.0;

    public static Brush Gold { get; private set; }=ColorOf("#FFCF36");
    public static Brush GoldHot { get; private set; }=ColorOf("#FFBD14");
    public static Brush AccentInk { get; private set; }=ColorOf("#20201D");
    public static Color GoldColor { get; private set; }=(Color)ColorConverter.ConvertFromString("#FFCF36");
    public static Color TrackOffColor { get; private set; }=(Color)ColorConverter.ConvertFromString("#BFBFB7");

    public static Brush Ink { get; private set; }=ColorOf("#20201D");
    public static Brush Paper { get; private set; }=ColorOf("#FFFCF2");
    public static Brush Surface { get; private set; }=ColorOf("#FFFFFF");
    public static Brush BarBg { get; private set; }=ColorOf("#FFCF36");
    public static Brush BarInk { get; private set; }=ColorOf("#20201D");
    public static Brush TabHover { get; private set; }=ColorOf("#65FFFFFF");
    public static Brush TabSplit { get; private set; }=ColorOf("#83FFFFFF");
    public static Brush NavBorder { get; private set; }=ColorOf("#1C554917");
    public static Brush Gray { get; private set; }=ColorOf("#686862");
    public static Brush HintInk { get; private set; }=ColorOf("#73736E");
    public static Brush Quiet { get; private set; }=ColorOf("#E8E6DD");
    public static Brush QuietHover { get; private set; }=ColorOf("#DEDCD1");
    public static Brush Hot { get; private set; }=ColorOf("#15000000");
    public static Brush Light { get; private set; }=ColorOf("#FFF3BD");
    public static Brush TrackOff { get; private set; }=ColorOf("#BFBFB7");
    public static Brush Danger { get; private set; }=ColorOf("#B32219");
    public static Brush PageBg { get; private set; }=ColorOf("#FFFFFF");
    public static Brush CardBg { get; private set; }=ColorOf("#F7F5EC");
    public static Brush ScrollThumb { get; private set; }=ColorOf("#45686862");
    public static Brush ScrollThumbHot { get; private set; }=ColorOf("#80686862");

    public static FontFamily Font { get; private set; }=LoadFont("Onest");
    static FontFamily LoadFont(string name) {
        if(name=="Onest") {
            try {
                if(!string.IsNullOrEmpty(Boot.FontsDir) && Directory.Exists(Boot.FontsDir)) {
                    var dir=Boot.FontsDir.TrimEnd(System.IO.Path.DirectorySeparatorChar,System.IO.Path.AltDirectorySeparatorChar)+System.IO.Path.DirectorySeparatorChar;
                    return new FontFamily(new Uri(dir,UriKind.Absolute),"./#Onest");
                }
            } catch {}
            return new FontFamily("Segoe UI");
        }
        return new FontFamily(name);
    }

    public static double R(double baseRadius) {
        if(baseRadius<=0) return 0;
        double mult=CornerStyle==0?0.45:CornerStyle==2?1.45:1.0;
        return Math.Round(baseRadius*mult,1);
    }
    public static double FS(double size) => Math.Round(size*UiScale,1);

    public static readonly IEasingFunction EaseOut = new CubicEase { EasingMode = EasingMode.EaseOut };

    public static void FadeIn(UIElement el,double ms=180,double yOffset=0,double delayMs=0) {
        if(el==null) return;
        el.BeginAnimation(UIElement.OpacityProperty,null);
        if(!AnimationsEnabled) { el.Opacity=1; if(yOffset!=0) el.RenderTransform=null; return; }
        var delay=TimeSpan.FromMilliseconds(delayMs);
        el.Opacity=0.0;
        var anim=new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(ms)){BeginTime=delay,EasingFunction=EaseOut};
        el.BeginAnimation(UIElement.OpacityProperty,anim);
        if(yOffset!=0) {
            var tt=new TranslateTransform(0,yOffset);
            el.RenderTransform=tt;
            var yAnim=new DoubleAnimation(yOffset,0,TimeSpan.FromMilliseconds(ms+30)){BeginTime=delay,EasingFunction=EaseOut};
            tt.BeginAnimation(TranslateTransform.YProperty,yAnim);
        }
    }
    public static void SlideInX(UIElement el,double fromX,double ms=210) {
        if(el==null) return;
        if(!AnimationsEnabled) { el.Opacity=1; el.RenderTransform=null; return; }
        var tt=new TranslateTransform(fromX,0);
        el.RenderTransform=tt;
        tt.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(fromX,0,TimeSpan.FromMilliseconds(ms)){EasingFunction=EaseOut});
        el.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0.25,1,TimeSpan.FromMilliseconds(ms)){EasingFunction=EaseOut});
    }
    public static void AnimateY(UIElement el,double toY,double ms=160) {
        if(el==null) return;
        var tt=el.RenderTransform as TranslateTransform;
        if(tt==null) { tt=new TranslateTransform(0,0); el.RenderTransform=tt; }
        if(!AnimationsEnabled) { tt.Y=toY; return; }
        tt.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(toY,TimeSpan.FromMilliseconds(ms)){EasingFunction=EaseOut});
    }

    public static readonly Dictionary<string,string> Shapes=new Dictionary<string,string> {
        ["left"]="M20 12H4 M11 5L4 12 11 19",
        ["right"]="M4 12H20 M13 5L20 12 13 19",
        ["down"]="M6 9L12 15 18 9",
        ["up"]="M6 15L12 9 18 15",
        ["chevright"]="M9 6L15 12 9 18",
        ["home"]="M3 10L12 2.8 21 10V20Q21 21 20 21H15V14H9V21H4Q3 21 3 20Z",
        ["reload"]="M20 10A8.3 8.3 0 1 0 19.4 15 M20 4V10H14",
        ["plus"]="M5 12H19 M12 5V19",
        ["close"]="M6 6L18 18 M6 18L18 6",
        ["split"]="M5 3.5H19Q22 3.5 22 6.5V17.5Q22 20.5 19 20.5H5Q2 20.5 2 17.5V6.5Q2 3.5 5 3.5Z M12 4V20",
        ["star"]="M12 2.4L15.1 8.45 21.9 9.55 17 14.3 18.1 21.2 12 18.05 5.9 21.2 7 14.3 2.1 9.55 8.9 8.45Z",
        ["mark"]="M5 21V5Q5 3 7 3H17Q19 3 19 5V21L12 16.5Z",
        ["search"]="M17.2 10.3A7 7 0 1 1 3.2 10.3A7 7 0 0 1 17.2 10.3 M15.4 15.4L21 21",
        ["menu"]="M3.5 5.5H20.5 M3.5 12H20.5 M3.5 18.5H20.5",
        ["download"]="M12 3V15 M6.6 9.6L12 15 17.4 9.6 M3 15V18Q3 21 6 21H18Q21 21 21 18V15",
        ["export"]="M12 15V3 M7 8L12 3 17 8 M3 15V18Q3 21 6 21H18Q21 21 21 18V15",
        ["history"]="M3 11A9 9 0 1 1 4.3 16.7 M2.5 5.4V11H8 M12 7V12L15.5 14",
        ["edit"]="M4 16L16.5 3.5Q18 2 19.5 3.5L20.5 4.5Q22 6 20.5 7.5L8 20 2.8 21.2Z M14.4 5.6L18.4 9.6",
        ["tune"]="M3 7H7 M11 7H21 M3 17H13 M17 17H21 M7 7A2 2 0 1 0 11 7A2 2 0 1 0 7 7 M13 17A2 2 0 1 0 17 17A2 2 0 1 0 13 17",
        ["min"]="M5 12H19",
        ["max"]="M5 5H19V19H5Z",
        ["restore"]="M5 8H16V19H5Z M8 8V5H19V16H16",
        ["globe"]="M2.5 12A9.5 9.5 0 1 0 21.5 12A9.5 9.5 0 1 0 2.5 12 M3 12H21 M12 2.5C6.5 7 6.5 17 12 21.5C17.5 17 17.5 7 12 2.5",
        ["lock"]="M5 10H19V20Q19 21 18 21H6Q5 21 5 20Z M8 10V7A4 4 0 0 1 16 7V10 M12 14V17",
        ["private"]="M2 12H22 M5 12L8 4 12 5 16 4 19 12 M3 17.5A3 3 0 1 0 9 17.5A3 3 0 1 0 3 17.5 M15 17.5A3 3 0 1 0 21 17.5A3 3 0 1 0 15 17.5 M9 17Q12 15 15 17",
        ["check"]="M4.5 12.5L9.5 17.5 20 6.5",
        ["mute"]="M4 9H7L12 5V19L7 15H4Z M16 10L21 15 M21 10L16 15",
        ["audio"]="M3 9H7L12 5V19L7 15H3Z M16 8Q20 12 16 16 M19 5Q26 12 19 19",
        ["tabs"]="M3 7Q3 4 6 4H15V8 M3 7V16H7 M8 11Q8 9 10 9H19Q21 9 21 11V18Q21 20 19 20H10Q8 20 8 18Z",
        ["trash"]="M3 6H21 M9 6V3H15V6 M5 6L6 21H18L19 6 M10 10V17 M14 10V17",
        ["minus"]="M4 12H20",
        ["full"]="M3 9V4H9 M15 4H21V9 M21 15V20H15 M9 20H3V15",
        ["info"]="M2.5 12A9.5 9.5 0 1 0 21.5 12A9.5 9.5 0 1 0 2.5 12 M12 11V16 M12 7.5V7.6",
        ["copy"]="M8 8H20V21H8Z M4 16V3H15V5",
        ["file"]="M6 2H14L19 7V21Q19 22 18 22H6Q5 22 5 21V3Q5 2 6 2Z M14 2V7H19 M8 13H16 M8 17H13",
        ["folder"]="M3 6Q3 4 5 4H9.5L12 6.5H19Q21 6.5 21 8.5V18.5Q21 20.5 19 20.5H5Q3 20.5 3 18.5Z",
        ["pin"]="M9 3H15L14 9L18 13V14.5H12.8V21L12 22L11.2 21V14.5H6V13L10 9Z",
        ["window"]="M3 5Q3 3.5 4.5 3.5H19.5Q21 3.5 21 5V19Q21 20.5 19.5 20.5H4.5Q3 20.5 3 19Z M3 8.5H21 M13 13H18 M15.5 10.5V15.5",
        ["external"]="M14 4H20V10 M20 4L10 14 M18 14V19Q18 20.5 16.5 20.5H5.5Q4 20.5 4 19V8Q4 6.5 5.5 6.5H10",
        ["sun"]="M12 7A5 5 0 1 0 12 17A5 5 0 1 0 12 7 M12 2V4 M12 20V22 M4.9 4.9L6.3 6.3 M17.7 17.7L19.1 19.1 M2 12H4 M20 12H22 M4.9 19.1L6.3 17.7 M17.7 6.3L19.1 4.9",
        ["moon"]="M20 14.5A8.5 8.5 0 1 1 9.5 4A6.8 6.8 0 0 0 20 14.5Z",
        ["shield"]="M12 2.5L20 6V12C20 16.8 16.6 20.3 12 21.8C7.4 20.3 4 16.8 4 12V6Z M9 12L11.2 14.2 15.5 9.8",
        ["play"]="M7 4.5L19.5 12 7 19.5Z",
        ["code"]="M8 7L3 12 8 17 M16 7L21 12 16 17 M14 4L10 20",
        ["zap"]="M13 2L4 14H11L10 22 20 10H13Z",
        ["palette"]="M12 3A9 9 0 1 0 21 12C21 10 19.5 9 17.8 9H15.5A2 2 0 0 1 13.5 7C13.5 4.8 12.9 3 12 3Z M8 10A1 1 0 1 0 8.1 10 M11 7A1 1 0 1 0 11.1 7 M7.5 14A1 1 0 1 0 7.6 14",
        ["image"]="M4 5H20V19H4Z M4 16L9 11 13 15 16 12 20 16 M15.5 8.5A1.2 1.2 0 1 0 15.6 8.5",
        ["link"]="M10 14L14 10 M8.5 17A4 4 0 0 1 8.5 11.5L10.5 9.5 M15.5 7A4 4 0 0 1 15.5 12.5L13.5 14.5",
        ["cpu"]="M7 7H17V17H7Z M10 10H14V14H10Z M9 3V7 M15 3V7 M9 17V21 M15 17V21 M3 9H7 M3 15H7 M17 9H21 M17 15H21",
        ["translate"]="M3 5H13 M8 3V5 M5 5C5 9 7.5 12 12 14 M11 5C10.5 9.5 7.5 12.5 4 14.5 M13 20L16.5 11 20 20 M14.2 17.2H18.8",
        ["puzzle"]="M10 4A2 2 0 1 1 14 4V6H19V11H17A2 2 0 1 0 17 15H19V20H14V18A2 2 0 1 0 10 18V20H5V15H7A2 2 0 1 0 7 11H5V6H10Z",
        ["pause"]="M7 4H10V20H7Z M14 4H17V20H14Z",
        ["terminal"]="M4 6L10 12 4 18 M12 18H20",
        ["network"]="M12 3A9 9 0 1 0 12 21A9 9 0 1 0 12 3 M3.5 9.5H20.5 M3.5 14.5H20.5 M12 3C9.5 7 9.5 17 12 21 M12 3C14.5 7 14.5 17 12 21",
        ["database"]="M4 6A8 3 0 1 0 20 6A8 3 0 1 0 4 6 M4 6V12A8 3 0 0 0 20 12V6 M4 12V18A8 3 0 0 0 20 18V12",
        ["chevron_down"]="M6 9.5L12 15.5 18 9.5",
        ["chevron_up"]="M6 14.5L12 8.5 18 14.5",
        ["onion"]="M12 3.4c.6 0 1 .5 1.1 1.2 3.2.7 5.4 3.6 5.4 7 0 4.1-3 7.3-6.5 7.3S5.5 15.7 5.5 11.6c0-3.4 2.2-6.3 5.4-7 .1-.7.5-1.2 1.1-1.2Z M12 11.2c-2 1.2-3 2.8-3 4.6 0 2.4 1.3 3.7 3 3.7s3-1.3 3-3.7c0-1.8-1-3.4-3-4.6Z M12 3.4V1.6",
        ["planet"]="M12 6.4A5.6 5.6 0 1 0 12 17.6A5.6 5.6 0 1 0 12 6.4 M2.4 15.7C6.6 19.1 17.4 10.9 21.6 8.3 M3.5 9.2C7.7 6 16.2 13.9 20.5 15.3"
    };

    public static bool SystemPrefersDark() {
        try {
            var v=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1);
            if(v is int i) return i==0;
        } catch {}
        return false;
    }
    public static bool ResolveDark(int appTheme) => appTheme==1 || (appTheme==2 && SystemPrefersDark());

    public static void ApplyPalette(int appTheme,int accentIndex=0,int cornerStyle=1,int fontIndex=0,double uiScale=1.0,bool animations=true) {
        bool dark=ResolveDark(appTheme);
        IsDark=dark;
        AnimationsEnabled=animations;
        CornerStyle=Math.Max(0,Math.Min(2,cornerStyle));
        UiScale=Math.Max(0.85,Math.Min(1.25,uiScale));
        if(accentIndex<0 || accentIndex>=Accents.Length) accentIndex=0;
        if(fontIndex<0 || fontIndex>=FontNames.Length) fontIndex=0;
        var ac=Accents[accentIndex];
        Font=LoadFont(FontNames[fontIndex]);
        Gold=ColorOf(ac.Hex);
        GoldHot=ColorOf(ac.HotHex);
        AccentInk=ColorOf(ac.InkHex);
        GoldColor=(Color)ColorConverter.ConvertFromString(ac.Hex);

        if(dark) {
            Ink=ColorOf("#F3F1E8");
            Paper=ColorOf("#1D1E1B");
            Surface=ColorOf("#282A25");
            BarBg=ColorOf("#141512");
            BarInk=ColorOf("#F3F1E8");
            TabHover=ColorOf("#1FFFFFFF");
            TabSplit=ColorOf("#30FFFFFF");
            NavBorder=ColorOf("#20FFFFFF");
            Gray=ColorOf("#A7A69D");
            HintInk=ColorOf("#8E8D85");
            Quiet=ColorOf("#33352F");
            QuietHover=ColorOf("#40433B");
            Hot=ColorOf("#22FFFFFF");
            Light=ColorOf(ac.DarkBg);
            TrackOff=ColorOf("#4A4D45");
            TrackOffColor=(Color)ColorConverter.ConvertFromString("#4A4D45");
            Danger=ColorOf("#FF7A70");
            PageBg=ColorOf("#171815");
            CardBg=ColorOf("#232520");
            ScrollThumb=ColorOf("#55A7A69D");
            ScrollThumbHot=ColorOf("#99A7A69D");
        } else {
            Ink=ColorOf("#20201D");
            Paper=ColorOf("#FFFCF2");
            Surface=ColorOf("#FFFFFF");
            BarBg=Gold;
            BarInk=AccentInk;
            TabHover=ColorOf("#65FFFFFF");
            TabSplit=ColorOf("#83FFFFFF");
            NavBorder=ColorOf("#1C554917");
            Gray=ColorOf("#686862");
            HintInk=ColorOf("#73736E");
            Quiet=ColorOf("#E8E6DD");
            QuietHover=ColorOf("#DEDCD1");
            Hot=ColorOf("#15000000");
            Light=ColorOf(ac.LightBg);
            TrackOff=ColorOf("#BFBFB7");
            TrackOffColor=(Color)ColorConverter.ConvertFromString("#BFBFB7");
            Danger=ColorOf("#B32219");
            PageBg=ColorOf("#FFFFFF");
            CardBg=ColorOf("#F7F5EC");
            ScrollThumb=ColorOf("#45686862");
            ScrollThumbHot=ColorOf("#80686862");
        }
        Templates.Clear();
        ApplyAppResources();
    }

    static void ApplyAppResources() {
        var app=Application.Current;
        if(app==null) return;
        var res=app.Resources;

        // ContextMenu style
        var cmStyle=new Style(typeof(ContextMenu));
        cmStyle.Setters.Add(new Setter(Control.BackgroundProperty,Surface));
        cmStyle.Setters.Add(new Setter(Control.ForegroundProperty,Ink));
        cmStyle.Setters.Add(new Setter(Control.BorderBrushProperty,Quiet));
        cmStyle.Setters.Add(new Setter(Control.BorderThicknessProperty,new Thickness(1)));
        cmStyle.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(5)));
        cmStyle.Setters.Add(new Setter(Control.FontFamilyProperty,Font));
        cmStyle.Setters.Add(new Setter(Control.FontSizeProperty,FS(13.5)));
        var cmTpl=new ControlTemplate(typeof(ContextMenu));
        var cmBorder=new FrameworkElementFactory(typeof(Border));
        cmBorder.SetValue(Border.BackgroundProperty,Surface);
        cmBorder.SetValue(Border.BorderBrushProperty,Quiet);
        cmBorder.SetValue(Border.BorderThicknessProperty,new Thickness(1));
        cmBorder.SetValue(Border.CornerRadiusProperty,new CornerRadius(R(12)));
        cmBorder.SetValue(Border.PaddingProperty,new Thickness(5));
        cmBorder.SetValue(Border.MarginProperty,new Thickness(6));
        cmBorder.SetValue(UIElement.EffectProperty,Shadow(16,IsDark?.45:.18,4));
        var cmItems=new FrameworkElementFactory(typeof(StackPanel));
        cmItems.SetValue(Panel.IsItemsHostProperty,true);
        cmItems.SetValue(KeyboardNavigation.DirectionalNavigationProperty,KeyboardNavigationMode.Cycle);
        cmBorder.AppendChild(cmItems);
        cmTpl.VisualTree=cmBorder;
        cmStyle.Setters.Add(new Setter(Control.TemplateProperty,cmTpl));
        res[typeof(ContextMenu)]=cmStyle;

        var sepStyle=new Style(typeof(Separator));
        var sepTpl=new ControlTemplate(typeof(Separator));
        var sepLine=new FrameworkElementFactory(typeof(Border));
        sepLine.SetValue(FrameworkElement.HeightProperty,1.0);
        sepLine.SetValue(FrameworkElement.MarginProperty,new Thickness(8,4,8,4));
        sepLine.SetValue(Border.BackgroundProperty,Quiet);
        sepTpl.VisualTree=sepLine;
        sepStyle.Setters.Add(new Setter(Control.TemplateProperty,sepTpl));
        res[typeof(Separator)]=sepStyle;

        var miStyle=new Style(typeof(MenuItem));
        miStyle.Setters.Add(new Setter(Control.ForegroundProperty,Ink));
        miStyle.Setters.Add(new Setter(Control.FontFamilyProperty,Font));
        miStyle.Setters.Add(new Setter(Control.FontSizeProperty,FS(13.5)));
        miStyle.Setters.Add(new Setter(Control.TemplateProperty,BuildMenuItemTemplate()));
        res[typeof(MenuItem)]=miStyle;

        var ttStyle=new Style(typeof(ToolTip));
        ttStyle.Setters.Add(new Setter(Control.BackgroundProperty,Surface));
        ttStyle.Setters.Add(new Setter(Control.ForegroundProperty,Ink));
        ttStyle.Setters.Add(new Setter(Control.BorderBrushProperty,Quiet));
        ttStyle.Setters.Add(new Setter(Control.BorderThicknessProperty,new Thickness(1)));
        ttStyle.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(9,5,9,5)));
        ttStyle.Setters.Add(new Setter(Control.FontFamilyProperty,Font));
        ttStyle.Setters.Add(new Setter(Control.FontSizeProperty,FS(12.5)));
        res[typeof(ToolTip)]=ttStyle;

        var sbStyle=new Style(typeof(ScrollBar));
        sbStyle.Setters.Add(new Setter(Control.BackgroundProperty,Clear));
        var vertTrigger=new Trigger{Property=ScrollBar.OrientationProperty,Value=Orientation.Vertical};
        vertTrigger.Setters.Add(new Setter(FrameworkElement.WidthProperty,9.0));
        vertTrigger.Setters.Add(new Setter(Control.TemplateProperty,BuildVerticalScrollBarTemplate()));
        sbStyle.Triggers.Add(vertTrigger);
        res[typeof(ScrollBar)]=sbStyle;
    }

    static ControlTemplate BuildMenuItemTemplate() {
        var tpl=new ControlTemplate(typeof(MenuItem));
        var root=new FrameworkElementFactory(typeof(Border));
        root.Name="bg";
        root.SetValue(Border.BackgroundProperty,Clear);
        root.SetValue(Border.CornerRadiusProperty,new CornerRadius(R(8)));
        root.SetValue(Border.PaddingProperty,new Thickness(8,5,10,5));
        root.SetValue(FrameworkElement.MinHeightProperty,33.0);
        root.SetValue(FrameworkElement.MarginProperty,new Thickness(0,1,0,1));

        var grid=new FrameworkElementFactory(typeof(Grid));
        var c0=new FrameworkElementFactory(typeof(ColumnDefinition));c0.SetValue(ColumnDefinition.WidthProperty,new GridLength(26));
        var c1=new FrameworkElementFactory(typeof(ColumnDefinition));c1.SetValue(ColumnDefinition.WidthProperty,new GridLength(1,GridUnitType.Star));
        var c2=new FrameworkElementFactory(typeof(ColumnDefinition));c2.SetValue(ColumnDefinition.WidthProperty,GridLength.Auto);
        var c3=new FrameworkElementFactory(typeof(ColumnDefinition));c3.SetValue(ColumnDefinition.WidthProperty,GridLength.Auto);
        grid.AppendChild(c0);grid.AppendChild(c1);grid.AppendChild(c2);grid.AppendChild(c3);

        var icon=new FrameworkElementFactory(typeof(ContentPresenter));
        icon.SetValue(Grid.ColumnProperty,0);
        icon.SetValue(ContentPresenter.ContentSourceProperty,"Icon");
        icon.SetValue(FrameworkElement.HorizontalAlignmentProperty,H.Left);
        icon.SetValue(FrameworkElement.VerticalAlignmentProperty,V.Center);
        grid.AppendChild(icon);

        var header=new FrameworkElementFactory(typeof(ContentPresenter));
        header.SetValue(Grid.ColumnProperty,1);
        header.SetValue(ContentPresenter.ContentSourceProperty,"Header");
        header.SetValue(ContentPresenter.RecognizesAccessKeyProperty,true);
        header.SetValue(FrameworkElement.MarginProperty,new Thickness(2,0,18,0));
        header.SetValue(FrameworkElement.VerticalAlignmentProperty,V.Center);
        grid.AppendChild(header);

        var key=new FrameworkElementFactory(typeof(TextBlock));
        key.SetValue(Grid.ColumnProperty,2);
        key.SetBinding(TextBlock.TextProperty,new Binding("InputGestureText"){RelativeSource=new RelativeSource(RelativeSourceMode.TemplatedParent)});
        key.SetValue(TextBlock.ForegroundProperty,Gray);
        key.SetValue(TextBlock.FontSizeProperty,FS(12.0));
        key.SetValue(FrameworkElement.VerticalAlignmentProperty,V.Center);
        key.SetValue(FrameworkElement.MarginProperty,new Thickness(4,0,0,0));
        grid.AppendChild(key);

        var arrow=new FrameworkElementFactory(typeof(TextBlock));
        arrow.Name="arrow";
        arrow.SetValue(Grid.ColumnProperty,3);
        arrow.SetValue(TextBlock.TextProperty,"▸");
        arrow.SetValue(TextBlock.ForegroundProperty,Gray);
        arrow.SetValue(TextBlock.FontSizeProperty,11.0);
        arrow.SetValue(FrameworkElement.VerticalAlignmentProperty,V.Center);
        arrow.SetValue(FrameworkElement.MarginProperty,new Thickness(8,0,0,0));
        arrow.SetValue(UIElement.VisibilityProperty,Visibility.Collapsed);
        grid.AppendChild(arrow);

        var popup=new FrameworkElementFactory(typeof(Popup));
        popup.Name="PART_Popup";
        popup.SetValue(Popup.AllowsTransparencyProperty,true);
        popup.SetValue(Popup.PlacementProperty,PlacementMode.Right);
        popup.SetValue(Popup.HorizontalOffsetProperty,-2.0);
        popup.SetValue(Popup.VerticalOffsetProperty,-5.0);
        popup.SetValue(Popup.FocusableProperty,false);
        popup.SetBinding(Popup.IsOpenProperty,new Binding("IsSubmenuOpen"){RelativeSource=new RelativeSource(RelativeSourceMode.TemplatedParent)});

        var subBorder=new FrameworkElementFactory(typeof(Border));
        subBorder.SetValue(Border.BackgroundProperty,Surface);
        subBorder.SetValue(Border.BorderBrushProperty,Quiet);
        subBorder.SetValue(Border.BorderThicknessProperty,new Thickness(1));
        subBorder.SetValue(Border.CornerRadiusProperty,new CornerRadius(R(12)));
        subBorder.SetValue(Border.PaddingProperty,new Thickness(5));
        subBorder.SetValue(Border.MarginProperty,new Thickness(6));
        subBorder.SetValue(UIElement.EffectProperty,Shadow(16,IsDark?.45:.18,4));
        var subItems=new FrameworkElementFactory(typeof(StackPanel));
        subItems.SetValue(Panel.IsItemsHostProperty,true);
        subItems.SetValue(KeyboardNavigation.DirectionalNavigationProperty,KeyboardNavigationMode.Cycle);
        subBorder.AppendChild(subItems);
        popup.AppendChild(subBorder);
        grid.AppendChild(popup);

        root.AppendChild(grid);
        tpl.VisualTree=root;

        var hi=new Trigger{Property=MenuItem.IsHighlightedProperty,Value=true};
        hi.Setters.Add(new Setter(Border.BackgroundProperty,Hot,"bg"));
        tpl.Triggers.Add(hi);

        var dis=new Trigger{Property=UIElement.IsEnabledProperty,Value=false};
        dis.Setters.Add(new Setter(UIElement.OpacityProperty,0.4,"bg"));
        tpl.Triggers.Add(dis);

        var hasSub=new Trigger{Property=MenuItem.HasItemsProperty,Value=true};
        hasSub.Setters.Add(new Setter(UIElement.VisibilityProperty,Visibility.Visible,"arrow"));
        tpl.Triggers.Add(hasSub);

        return tpl;
    }

    static ControlTemplate BuildVerticalScrollBarTemplate() {
        var app=Application.Current;
        if(app!=null) {
            app.Resources["StenScrollThumb"]=ScrollThumb;
            app.Resources["StenScrollThumbHot"]=ScrollThumbHot;
        }
        var xaml=@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>
          <Grid Background='Transparent'>
            <Track Name='PART_Track' IsDirectionReversed='True'>
              <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/></Track.DecreaseRepeatButton>
              <Track.Thumb>
                <Thumb>
                  <Thumb.Template>
                    <ControlTemplate TargetType='Thumb'>
                      <Border x:Name='p' CornerRadius='3' Margin='2,1,2,1' Background='{DynamicResource StenScrollThumb}'/>
                      <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='p' Property='Background' Value='{DynamicResource StenScrollThumbHot}'/></Trigger>
                      </ControlTemplate.Triggers>
                    </ControlTemplate>
                  </Thumb.Template>
                </Thumb>
              </Track.Thumb>
              <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/></Track.IncreaseRepeatButton>
            </Track>
          </Grid>
        </ControlTemplate>";
        return (ControlTemplate)System.Windows.Markup.XamlReader.Parse(xaml);
    }

    public static DropShadowEffect Shadow(double blur=20,double opacity=.14,double depth=4) =>
        new DropShadowEffect { BlurRadius=blur,Color=Colors.Black,Opacity=opacity,ShadowDepth=depth,Direction=270 };
    public static TextBlock Txt(string text,double size=14,Brush fg=null,int weight=400) => new TextBlock {
        Text=text,FontSize=FS(size),FontFamily=Font,FontWeight=FontWeight.FromOpenTypeWeight(weight),
        Foreground=fg??Ink,VerticalAlignment=V.Center,TextTrimming=TextTrimming.CharacterEllipsis };
    public static StackPanel Row() => new StackPanel {Orientation=Orientation.Horizontal,VerticalAlignment=V.Center};
    public static Border Box(UIElement content,Brush color,double radius=0,double pad=0) =>
        new Border { Child=content,Background=color,CornerRadius=new CornerRadius(R(radius)),Padding=new Thickness(pad) };
    public static T Place<T>(Panel p,T child,int col=0,int row=0) where T:UIElement {
        Grid.SetColumn(child,col);Grid.SetRow(child,row);p.Children.Add(child);return child;
    }
    public static Grid Columns(params double[] widths) {
        var grid=new Grid();
        foreach(var w in widths) grid.ColumnDefinitions.Add(new ColumnDefinition{Width=w==0?GridLength.Auto:w<0?new GridLength(-w,GridUnitType.Star):new GridLength(w)});
        return grid;
    }
    public static Viewbox Vector(string path,double size,Brush fg,double width=0,double units=24) {
        var c=new Canvas {Width=units,Height=units};
        var shape=new Path {Data=Geometry.Parse(path),StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
        if(width>0) {shape.Stroke=fg;shape.StrokeThickness=width;} else shape.Fill=fg;
        c.Children.Add(shape);
        return new Viewbox{Width=size,Height=size,Child=c,Stretch=Stretch.Uniform,VerticalAlignment=V.Center,HorizontalAlignment=H.Center,IsHitTestVisible=false};
    }
    public static Viewbox Ico(string id,double size=19,Brush color=null,double stroke=1.85) => Vector(Shapes[id],size,color??Ink,stroke);
    static readonly string Mark=Boot.Text("mark");
    static readonly Dictionary<Color,BitmapSource> windowIcons=new Dictionary<Color,BitmapSource>();
    public static BitmapSource AccentIcon() {
        if(windowIcons.TryGetValue(GoldColor,out var cached))return cached;
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()) {
            dc.DrawRoundedRectangle(Gold,null,new Rect(0,0,64,64),16,16);
            dc.PushTransform(new MatrixTransform(.77,0,0,.77,7.36,7.36));
            dc.DrawGeometry(AccentInk,null,Geometry.Parse(Mark));
            dc.Pop();
        }
        var bitmap=new RenderTargetBitmap(64,64,96,96,PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        windowIcons[GoldColor]=bitmap;
        return bitmap;
    }

    public static FrameworkElement Brand(double size,bool tile=true,bool invert=false) {
        var e=Vector(Mark,tile?size*.77:size,invert?Gold:(tile?AccentInk:BarInk),0,64);
        if (!tile) return e;
        return new Border {Width=size,Height=size,CornerRadius=new CornerRadius(size*.26),Background=invert?AccentInk:Gold, Child=e,VerticalAlignment=V.Center};
    }
    static readonly Dictionary<(double,Brush),ControlTemplate> Templates=new Dictionary<(double,Brush),ControlTemplate>();
    static ControlTemplate TemplateFor(double radius,Brush hot) {
        double rr=R(radius);
        if (Templates.TryGetValue((rr,hot),out var val)) return val;
        var t=new ControlTemplate(typeof(Button));
        var b=new FrameworkElementFactory(typeof(Border));b.Name="frame";
        b.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
        b.SetValue(Border.CornerRadiusProperty,new CornerRadius(rr));
        b.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
        var cp=new FrameworkElementFactory(typeof(ContentPresenter));
        cp.SetValue(FrameworkElement.HorizontalAlignmentProperty,new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        cp.SetValue(FrameworkElement.VerticalAlignmentProperty,V.Center);
        b.AppendChild(cp);t.VisualTree=b;
        var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};
        hover.Setters.Add(new Setter(Border.BackgroundProperty,hot,"frame"));t.Triggers.Add(hover);
        var pressed=new Trigger{Property=ButtonBase.IsPressedProperty,Value=true};
        pressed.Setters.Add(new Setter(UIElement.OpacityProperty,.68,"frame"));t.Triggers.Add(pressed);
        var disabled=new Trigger{Property=UIElement.IsEnabledProperty,Value=false};
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty,.34,"frame"));t.Triggers.Add(disabled);
        Templates[(rr,hot)]=t;return t;
    }
    public static Button Btn(UIElement child,string tip,Action action,double w=36,double h=36,double radius=9,Brush bg=null,Brush hover=null) {
        var b=new Button { Width=w,Height=h,Content=child,Background=bg??Clear,Template=TemplateFor(radius,hover??Hot),
            Cursor=Cursors.Hand,ToolTip=tip,HorizontalContentAlignment=H.Center,VerticalContentAlignment=V.Center,Padding=new Thickness(0) };
        if(!string.IsNullOrEmpty(tip)) AutomationProperties.SetName(b,tip);
        if(action!=null)b.Click+=(s,e)=>action();
        return b;
    }
    public static Button Tool(string icon,string label,Action action,double size=20) => Btn(Ico(icon,size),label,action);
    public static Button Pill(string text,Action action,bool accent=false) {
        var b=Btn(Txt(text,13.5,accent?AccentInk:Ink,600),text,action,double.NaN,36,11,accent?Gold:Quiet,accent?GoldHot:QuietHover);
        b.Padding=new Thickness(14,0,14,0);return b;
    }
    public static TextBox Field(string hint,out Grid host,double size=14) {
        host=new Grid();
        var t=Txt(hint,size,HintInk);t.IsHitTestVisible=false;t.Margin=new Thickness(3,0,0,1);
        var edit=new TextBox { FontFamily=Font,FontSize=FS(size),Foreground=Ink,CaretBrush=Ink,Padding=new Thickness(0),VerticalContentAlignment=V.Center, Background=Clear,BorderThickness=new Thickness(0),MaxLength=16000, SelectionBrush=Gold,SelectionOpacity=.55,FocusVisualStyle=null };
        edit.TextChanged+=(s,e)=>t.Visibility=edit.Text.Length==0?Visibility.Visible:Visibility.Hidden;
        AutomationProperties.SetName(edit,hint);
        host.Children.Add(t);host.Children.Add(edit);return edit;
    }
    public static Border InputBox(string label,out TextBox input) {
        input=Field(label,out var host);
        var b=Box(host,Surface,11);b.BorderThickness=new Thickness(1);b.BorderBrush=Quiet;b.Height=39;b.Padding=new Thickness(10,0,10,0);
        input.GotKeyboardFocus+=(s,e)=>b.BorderBrush=Gold;input.LostKeyboardFocus+=(s,e)=>b.BorderBrush=Quiet;return b;
    }
    public static BitmapImage Bitmap(Stream s,int width=0) {
        if(s==null) return null;
        using(var ms=new MemoryStream()) {
            try { if(s.CanSeek) s.Position=0; } catch {}
            s.CopyTo(ms);
            if(ms.Length==0) return null;
            ms.Position=0;
            var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.StreamSource=ms;
            if(width>0)img.DecodePixelWidth=width;img.EndInit();img.Freeze();return img;
        }
    }
    public static BitmapImage BitmapBytes(byte[] data,int width=0) {
        if(data==null || data.Length==0) return null;
        try {
            using(var ms=new MemoryStream(data)) {
                var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.StreamSource=ms;
                if(width>0)img.DecodePixelWidth=width;img.EndInit();img.Freeze();return img;
            }
        } catch { return null; }
    }
    public static BitmapImage BitmapFile(string path,int width=1920) {
        try {
            if(string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            using(var fs=File.OpenRead(path)) return Bitmap(fs,width);
        } catch { return null; }
    }
    public static ContextMenu Menu() => new ContextMenu{Background=Surface,BorderBrush=Quiet,BorderThickness=new Thickness(1),Padding=new Thickness(4),FontFamily=Font,FontSize=FS(13.5),Foreground=Ink};
    public static MenuItem Option(ContextMenu menu,string text,Action action,string icon=null,string key="",bool enabled=true) {
        var item=new MenuItem{Header=text,InputGestureText=key,IsEnabled=enabled,MinHeight=33,Padding=new Thickness(8,4,10,4),Foreground=Ink};
        if(icon!=null)item.Icon=Ico(icon,16,Ink);
        if(action!=null)item.Click+=(s,e)=>action();
        menu.Items.Add(item);
        return item;
    }
    public static MenuItem SubOption(MenuItem parent,string text,Action action,string icon=null,bool enabled=true) {
        var item=new MenuItem{Header=text,IsEnabled=enabled,MinHeight=32,Padding=new Thickness(8,4,10,4),Foreground=Ink};
        if(icon!=null)item.Icon=Ico(icon,16,Ink);
        if(action!=null)item.Click+=(s,e)=>action();
        parent.Items.Add(item);
        return item;
    }
    public static void ShowMenu(FrameworkElement anchor,ContextMenu menu,bool right=false) {
        menu.PlacementTarget=anchor;menu.Placement=PlacementMode.Bottom;
        if(right) {menu.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));menu.HorizontalOffset=anchor.ActualWidth-menu.DesiredSize.Width;}
        menu.IsOpen=true;
    }
 }
}
