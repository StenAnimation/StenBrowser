using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using static StenBrowser.UI;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;

namespace StenBrowser {
 partial class Browser {
    static readonly string[] WallpaperKeys={"wall_valley","wall_honey","wall_graphite","wall_custom","wall_dusk","wall_north"};
    static readonly Lazy<BitmapSource> Dusk=new Lazy<BitmapSource>(()=>NightValley(false));
    static readonly Lazy<BitmapSource> North=new Lazy<BitmapSource>(()=>NightValley(true));

    // Apply a palette to the bundled valley once per theme. The sky changes
    // colour with altitude, while the trees and mountains retain their detail.
    static BitmapSource NightValley(bool north) {
        var source=new FormatConvertedBitmap((BitmapSource)Valley,PixelFormats.Bgra32,null,0);
        int w=source.PixelWidth,h=source.PixelHeight;
        var pixels=new byte[w*h*4];
        source.CopyPixels(pixels,w*4,0);
        var colors=north
            ? new[]{"#071528","#123951","#208482","#A4EFC9","#091624","#246275"}
            : new[]{"#11112D","#3A3179","#9761A7","#FFAB80","#100F26","#744275"};
        Color C(int i)=>(Color)ColorConverter.ConvertFromString(colors[i]);
        Color top=C(0),middle=C(1),low=C(2),horizon=C(3),shade=C(4),ridge=C(5);
        Color Mix(Color a,Color b,double t) {
            t=Math.Max(0,Math.Min(1,t));
            return Color.FromRgb((byte)(a.R+(b.R-a.R)*t),(byte)(a.G+(b.G-a.G)*t),(byte)(a.B+(b.B-a.B)*t));
        }
        var palette=new Color[256];
        for(int y=0;y<h;y++) {
            double v=(double)y/h;
            Color sky=v<.34?Mix(top,middle,v/.34):v<.55?Mix(middle,low,(v-.34)/.21):Mix(low,horizon,(v-.55)/.13);
            for(int i=0;i<256;i++) {
                var land=i<159?Mix(shade,ridge,(i-32)/127.0):Mix(ridge,horizon,(i-159)/67.0);
                var air=Mix(sky,Colors.White,(i-219)/40.0);
                palette[i]=Mix(land,air,(i-186)/30.0);
            }
            for(int p=y*w*4;p<(y+1)*w*4;p+=4) {
                Color c=palette[pixels[p+1]];
                pixels[p]=c.B;pixels[p+1]=c.G;pixels[p+2]=c.R;
            }
        }
        var image=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,w*4);
        image.Freeze();return image;
    }

    static void Sky(Grid home,bool night,bool motion) {
        var random=new Random(41);
        if(night) {
            var stars=new DrawingGroup();
            using(var dc=stars.Open()) {
                dc.DrawRectangle(Clear,null,new Rect(0,0,1500,800));
                for(int i=0;i<205;i++) {
                    double x=150+random.NextDouble()*1290,y=random.NextDouble()*365;
                    double radius=.45+random.NextDouble()*.95;
                    dc.PushOpacity((1-y/460)*(.3+.7*random.NextDouble()));
                    dc.DrawEllipse(White,null,new Point(x,y),radius,radius);
                    dc.Pop();
                }
            }
            stars.Freeze();
            home.Children.Add(new Border{Background=new DrawingBrush(stars),IsHitTestVisible=false});
        }
        if(!motion) return;
        // Only the small glints move. Stop animation clocks on hidden tabs.
        var layer=new Canvas{IsHitTestVisible=false};
        home.Children.Add(layer);
        for(int i=0;i<12;i++) {
            double x=.11+random.NextDouble()*.82,y=.04+random.NextDouble()*(night?.37:.66);
            double size=night?4+random.Next(6):3+random.Next(4);
            var spark=night?Vector("M12 0 Q13 11 24 12 Q13 13 12 24 Q11 13 0 12 Q11 11 12 0Z",size,White)
                           :Vector("M12 1 A11 11 0 1 1 11.99 1",size,ColorOf("#FFF5C6"));
            spark.Opacity=0;
            var drift=new TranslateTransform();
            spark.RenderTransform=drift;
            layer.Children.Add(spark);
            layer.SizeChanged+=(s,e)=>{Canvas.SetLeft(spark,x*e.NewSize.Width);Canvas.SetTop(spark,y*e.NewSize.Height);};
            var span=TimeSpan.FromSeconds((night?1.4:3.2)+random.NextDouble()*2);
            var delay=TimeSpan.FromSeconds(random.NextDouble()*3);
            spark.IsVisibleChanged+=(s,e)=>{
                bool run=spark.IsVisible && AnimationsEnabled;
                spark.BeginAnimation(OpacityProperty,run?new DoubleAnimation(0,night?.85:.55,span){
                    BeginTime=delay,AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,AccelerationRatio=.4,DecelerationRatio=.4
                }:null);
                if(!night) drift.BeginAnimation(TranslateTransform.YProperty,run?new DoubleAnimation(0,-65,span+span){
                    BeginTime=delay,RepeatBehavior=RepeatBehavior.Forever
                }:null);
            };
        }
    }

    Grid HomeSurface(int theme) {
        var home=new Grid{ClipToBounds=true,Background=Wallpaper(theme,prefs.CustomWallpaper)};
        if(theme==0 || theme>=4) {
            home.SizeChanged+=(s,e)=>{
                if(home.Background is ImageBrush image)
                    image.Stretch=e.NewSize.Width<e.NewSize.Height*1.18?Stretch.UniformToFill:Stretch.Fill;
            };
            Sky(home,theme>=4,prefs.HomeMotion && AnimationsEnabled);
        }
        int dim=theme==0 && IsDark?Math.Max(34,prefs.WallpaperDim):prefs.WallpaperDim;
        if(theme!=1 && theme!=2 && dim>0) {
            var scrim=new SolidColorBrush(Color.FromArgb((byte)Math.Min(210,Math.Round(dim*2.55)),13,14,23));
            home.Children.Add(new Border{Background=scrim,IsHitTestVisible=false});
        }
        return home;
    }

    static Border HomeSearch(int engine,bool tor,Action<int> changeEngine,Action<string> navigate,out TextBox input) {
        var inside=Columns(74,-1,64);
        var engineContent=Row();
        engineContent.Children.Add(engine<0?Ico("onion",24,Ink,1.9):SiteIcon(Addresses.EngineIcons[engine],22));
        var chev=Ico("down",14,Gray,2.3);chev.Margin=new Thickness(7,0,0,0);engineContent.Children.Add(chev);
        var engineButton=Place(inside,Btn(engineContent,Loc.T("pick_engine")+" · "+Addresses.EngineName(engine),null,59,43,15));
        engineButton.Margin=new Thickness(5,0,0,0);
        engineButton.Click+=(s,e)=>{
            var menu=Menu();
            for(int i=tor?-1:0;i<Addresses.Engines.Length;i++) {
                int n=i;
                Option(menu,Addresses.EngineName(n),()=>changeEngine(n),engine==n?"check":null);
            }
            ShowMenu(engineButton,menu);
        };
        var query=input=Field(Loc.T(tor?"tor_search_hint":"home_search_placeholder"),out var host,17);
        Place(inside,host,1);
        void Search() {
            if(string.IsNullOrWhiteSpace(query.Text)) {query.Focus();return;}
            navigate(query.Text);
        }
        query.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;Search();}};
        var arrow=Ico("right",23,AccentInk,2.15);
        var go=Place(inside,Btn(arrow,Loc.T("find_btn"),Search,46,46,23,Gold,GoldHot),2);
        var bar=Box(inside,Surface,34);bar.Height=64;
        bar.Effect=Shadow(20,IsDark?.32:.16,5);bar.BorderThickness=new Thickness(1.5);
        var rim=new SolidColorBrush(((SolidColorBrush)(IsDark?Quiet:Surface)).Color);
        var idle=rim.Color;
        bar.BorderBrush=rim;
        void Highlight(Color color) {
            if(AnimationsEnabled)rim.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(color,TimeSpan.FromMilliseconds(180)){EasingFunction=EaseOut});
            else {rim.BeginAnimation(SolidColorBrush.ColorProperty,null);rim.Color=color;}
        }
        query.GotKeyboardFocus+=(s,e)=>Highlight(GoldColor);
        query.LostKeyboardFocus+=(s,e)=>Highlight(idle);
        var shift=new TranslateTransform();
        arrow.RenderTransform=shift;
        void Move(double x) {
            shift.BeginAnimation(TranslateTransform.XProperty,AnimationsEnabled?
                new DoubleAnimation(x,TimeSpan.FromMilliseconds(170)){EasingFunction=EaseOut}:null);
        }
        go.MouseEnter+=(s,e)=>Move(4);
        go.MouseLeave+=(s,e)=>Move(0);
        return bar;
    }
    internal Grid BuildTorHome(Action<string> navigate,out TextBox input) {
        int theme=prefs.TorWallpaper<0?prefs.Theme:prefs.TorWallpaper;
        if(theme==3 && LoadCustomWallpaper(prefs.CustomWallpaper)==null) theme=0;
        bool dark=theme>=2 || (theme==0 && (IsDark || prefs.WallpaperDim>=45));
        var home=HomeSurface(theme);
        var stack=new StackPanel{HorizontalAlignment=H.Center,VerticalAlignment=V.Center};
        var title=Wordmark(dark,true,dark);
        title.Effect=Shadow(18,dark?.26:.1,4);
        stack.Children.Add(title);
        // No ConnectSearch here. This field never consults normal history or autocomplete.
        var bar=HomeSearch(prefs.TorEngine,true,SetTorEngine,navigate,out input);
        stack.Children.Add(bar);

        var copy=new StackPanel();
        var heading=Row();heading.HorizontalAlignment=H.Center;
        heading.Children.Add(Ico("shield",21,ColorOf("#FFDB73"),2));
        var label=Txt(Loc.T("tor_anonymity"),16,White,700);
        label.Margin=new Thickness(8,0,0,0);
        heading.Children.Add(label);
        copy.Children.Add(heading);
        var note=Txt(Loc.T("tor_home_sub"),12.5,ColorOf("#F1EFFA"),500);
        note.TextWrapping=TextWrapping.Wrap;note.TextAlignment=TextAlignment.Center;
        note.Margin=new Thickness(0,4,0,0);
        copy.Children.Add(note);
        var privacy=Box(copy,ColorOf("#BD141423"),19);
        privacy.HorizontalAlignment=H.Center;privacy.MaxWidth=560;
        privacy.Padding=new Thickness(20,12,20,13);
        privacy.BorderBrush=ColorOf("#36FFFFFF");privacy.BorderThickness=new Thickness(1);
        privacy.ToolTip=Loc.T("tor_disclaimer");
        stack.Children.Add(privacy);
        home.Children.Add(stack);
        home.SizeChanged+=(s,e)=>{
            double width=e.NewSize.Width,height=e.NewSize.Height;
            bool small=height<455;
            double scale=Math.Min(1.22,Math.Max(1,Math.Min(width/1620,height/915)));
            stack.LayoutTransform=new ScaleTransform(scale,scale);
            stack.Width=Math.Min(700,width*.8);
            stack.Margin=new Thickness(0,0,0,Math.Min(96,height*.15));
            double fit=Math.Min(small?.66:.84,stack.Width/785);
            title.LayoutTransform=new ScaleTransform(fit,fit);
            bar.Margin=new Thickness(0,small?18:31,0,0);
            bar.Height=small?54:64;
            privacy.MaxWidth=Math.Min(560,width*.58);
            privacy.Margin=new Thickness(0,small?15:24,0,0);
        };
        home.IsVisibleChanged+=(s,e)=>{
            if(!home.IsVisible)return;
            FadeIn(title,270,12);
            FadeIn(bar,245,12,50);
            FadeIn(privacy,255,9,105);
        };
        return home;
    }
 }
}
