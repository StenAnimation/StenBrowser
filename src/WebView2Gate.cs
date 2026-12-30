using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using H = System.Windows.HorizontalAlignment;
using V = System.Windows.VerticalAlignment;
using IOPath = System.IO.Path;
using ShapePath = System.Windows.Shapes.Path;

namespace StenBrowser {
 static class WebView2Gate {
    public const string BootstrapperUrl = "https://go.microsoft.com/fwlink/p/?LinkId=2124703";
    public const string DownloadPageUrl = "https://developer.microsoft.com/ru-ru/microsoft-edge/webview2/";

    public static bool IsInstalled(out string version, out bool isBroken) {
        version = null;
        isBroken = false;
        try {
            string v = CoreWebView2Environment.GetAvailableBrowserVersionString();
            if (string.IsNullOrWhiteSpace(v)) return false;
            string cleanVer = v.Trim().Split(' ')[0];
            const string clientKey = @"SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}";
            const string wowKey = @"SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}";
            if (IsBrokenClient(Registry.LocalMachine, wowKey, cleanVer) ||
                IsBrokenClient(Registry.LocalMachine, clientKey, cleanVer) ||
                IsBrokenClient(Registry.CurrentUser, clientKey, cleanVer) ||
                IsBrokenClient(Registry.CurrentUser, wowKey, cleanVer)) {
                isBroken = true;
                return false;
            }
            version = v;
            return true;
        } catch (WebView2RuntimeNotFoundException) {
            return false;
        } catch (FileNotFoundException) {
            isBroken = true;
            return false;
        } catch {
            return false;
        }
    }

    static bool IsBrokenClient(RegistryKey root, string subKey, string cleanVer) {
        try {
            using (var k = root.OpenSubKey(subKey)) {
                if (k == null) return false;
                string pv = Convert.ToString(k.GetValue("pv"))?.Trim();
                string loc = Convert.ToString(k.GetValue("location"))?.Trim();
                if (string.IsNullOrEmpty(pv) || string.IsNullOrEmpty(loc)) return false;
                if (!string.Equals(pv, cleanVer, StringComparison.OrdinalIgnoreCase)) return false;
                return !File.Exists(IOPath.Combine(loc, pv, "msedgewebview2.exe")) &&
                       !File.Exists(IOPath.Combine(loc, "msedgewebview2.exe"));
            }
        } catch {
            return false;
        }
    }

    public static bool IsWebView2Error(Exception ex) {
        if (ex == null) return false;
        if (ex is WebView2RuntimeNotFoundException) return true;
        var b = ex.GetBaseException();
        if (b is WebView2RuntimeNotFoundException) return true;
        // HRESULT 0x80070002 = ERROR_FILE_NOT_FOUND
        if (b.HResult == unchecked((int)0x80070002) || ex.HResult == unchecked((int)0x80070002)) return true;
        return false;
    }

    public static bool ShowSetupDialog(bool isBroken = false, Window owner = null) {
        var win = new WebView2SetupWindow(isBroken);
        if (owner != null && owner.IsLoaded) win.Owner = owner;
        return win.ShowDialog() == true;
    }
 }

 sealed class WebView2SetupWindow : Window {
    static Brush Br(string hex) {
        var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
        b.Freeze();
        return b;
    }

    readonly bool isBroken;
    readonly CancellationTokenSource cts = new CancellationTokenSource();
    readonly TextBlock statusValue;
    readonly TextBlock badgeText;
    readonly Border badgeBorder;
    readonly TextBlock detailText;
    readonly Grid progressWrap;
    readonly Border progressFill;
    readonly Button installBtn;
    readonly TextBlock installBtnText;
    readonly Button closeBtn;
    readonly Button xBtn;
    bool busy;

    static readonly Brush CardBg = Br("#171815");
    static readonly Brush CardBorder = Br("#2D2E28");
    static readonly Brush PanelBg = Br("#20211D");
    static readonly Brush PanelBorder = Br("#2E2F29");
    static readonly Brush InkLight = Br("#F4F2E8");
    static readonly Brush InkSoft = Br("#B8B6A9");
    static readonly Brush InkMuted = Br("#8A887C");
    static readonly Brush Gold = Br("#FFCF36");
    static readonly Brush GoldHot = Br("#FFD95A");
    static readonly Brush GoldInk = Br("#20201D");
    static readonly Brush DangerBg = Br("#33FF6B5A");
    static readonly Brush DangerBorder = Br("#66FF6B5A");
    static readonly Brush DangerText = Br("#FF8E80");
    static readonly Brush OkBg = Br("#293DDC84");
    static readonly Brush OkBorder = Br("#663DDC84");
    static readonly Brush OkText = Br("#5CE698");
    static readonly Brush GhostBg = Br("#262722");
    static readonly Brush GhostHover = Br("#32332D");
    static readonly Brush GhostBorder = Br("#3A3B34");

    public WebView2SetupWindow(bool isBroken) {
        this.isBroken = isBroken;
        Title = "StenBrowser — Microsoft Edge WebView2 Runtime";
        Width = 492;
        SizeToContent = SizeToContent.Height;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = UI.Font;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;

        var outer = new Border {
            Margin = new Thickness(18),
            CornerRadius = new CornerRadius(24),
            Background = CardBg,
            BorderBrush = CardBorder,
            BorderThickness = new Thickness(1.5),
            Effect = new DropShadowEffect {
                Color = Colors.Black,
                BlurRadius = 28,
                ShadowDepth = 10,
                Opacity = 0.58,
                Direction = 270
            }
        };

        var root = new Grid();

        // Ambient radial gold glow clipped to rounded corners
        var glowBrush = new RadialGradientBrush {
            Center = new Point(0.14, 0.08),
            GradientOrigin = new Point(0.14, 0.08),
            RadiusX = 0.72,
            RadiusY = 0.72
        };
        glowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(46, 255, 207, 54), 0.0));
        glowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 207, 54), 1.0));
        glowBrush.Freeze();
        root.Children.Add(new Rectangle {
            RadiusX = 23,
            RadiusY = 23,
            Fill = glowBrush,
            IsHitTestVisible = false
        });

        // Subtle close button (top-right)
        xBtn = MakeCircleCloseButton();
        xBtn.HorizontalAlignment = H.Right;
        xBtn.VerticalAlignment = V.Top;
        xBtn.Margin = new Thickness(0, 16, 16, 0);
        xBtn.Click += (s, e) => CloseWindow();
        root.Children.Add(xBtn);

        var body = new StackPanel { Margin = new Thickness(30, 28, 30, 24) };

        // Header: logo + warning pill
        var head = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = V.Center };
        var logoBox = new Border {
            Width = 54,
            Height = 54,
            CornerRadius = new CornerRadius(15),
            Background = Gold,
            VerticalAlignment = V.Center
        };
        var mark = new ShapePath {
            Data = Geometry.Parse(Boot.Text("mark")),
            Fill = GoldInk,
            Stretch = Stretch.Uniform,
            Width = 30,
            Height = 30,
            HorizontalAlignment = H.Center,
            VerticalAlignment = V.Center
        };
        logoBox.Child = mark;
        head.Children.Add(logoBox);

        var headMeta = new StackPanel { Margin = new Thickness(15, 0, 0, 0), VerticalAlignment = V.Center };
        badgeText = new TextBlock {
            Text = isBroken ? "КОМПОНЕНТ ПОВРЕЖДЁН" : "ТРЕБУЕТСЯ КОМПОНЕНТ",
            FontSize = 10.5,
            FontWeight = FontWeights.Bold,
            Foreground = DangerText
        };
        badgeBorder = new Border {
            Background = DangerBg,
            BorderBrush = DangerBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(99),
            Padding = new Thickness(10, 4, 10, 4),
            HorizontalAlignment = H.Left,
            Child = badgeText
        };
        headMeta.Children.Add(badgeBorder);
        headMeta.Children.Add(new TextBlock {
            Text = "StenBrowser " + Boot.CurrentVersion,
            FontSize = 13,
            FontWeight = FontWeights.Medium,
            Foreground = InkMuted,
            Margin = new Thickness(2, 6, 0, 0)
        });
        head.Children.Add(headMeta);
        body.Children.Add(head);

        // Title & description
        body.Children.Add(new TextBlock {
            Text = isBroken
                ? "Повреждён Microsoft WebView2 Runtime"
                : "Не установлен Microsoft WebView2 Runtime",
            FontSize = 21,
            FontWeight = FontWeights.Bold,
            Foreground = InkLight,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 20, 0, 8)
        });

        body.Children.Add(new TextBlock {
            Text = isBroken
                ? "Файлы системного компонента Microsoft Edge WebView2 не найдены на диске (ошибка 0x80070002). Нажмите кнопку ниже, чтобы скачать официальный установщик Microsoft и восстановить его."
                : "Для работы StenBrowser необходим системный движок Microsoft Edge WebView2 Runtime. Нажмите кнопку ниже — официальный установщик Microsoft скачается и установится автоматически.",
            FontSize = 13.5,
            Foreground = InkSoft,
            LineHeight = 20,
            TextWrapping = TextWrapping.Wrap
        });

        // Info card
        var infoCard = new Border {
            Background = PanelBg,
            BorderBrush = PanelBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(16, 12, 16, 12),
            Margin = new Thickness(0, 18, 0, 0)
        };
        var infoGrid = new Grid();
        infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });
        infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        infoGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        infoGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });
        infoGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var lblSrc = new TextBlock { Text = "Источник", FontSize = 12.5, Foreground = InkMuted, VerticalAlignment = V.Center };
        var valSrc = new TextBlock {
            Text = "Microsoft (официальный, ~2 МБ)",
            FontSize = 12.5,
            FontWeight = FontWeights.Medium,
            Foreground = InkLight,
            HorizontalAlignment = H.Right,
            VerticalAlignment = V.Center
        };
        Grid.SetRow(lblSrc, 0); Grid.SetColumn(lblSrc, 0);
        Grid.SetRow(valSrc, 0); Grid.SetColumn(valSrc, 1);

        var lblStatus = new TextBlock { Text = "Состояние", FontSize = 12.5, Foreground = InkMuted, VerticalAlignment = V.Center };
        statusValue = new TextBlock {
            Text = isBroken ? "Не найдены файлы Runtime" : "Не установлен",
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = DangerText,
            HorizontalAlignment = H.Right,
            VerticalAlignment = V.Center
        };
        Grid.SetRow(lblStatus, 2); Grid.SetColumn(lblStatus, 0);
        Grid.SetRow(statusValue, 2); Grid.SetColumn(statusValue, 1);

        infoGrid.Children.Add(lblSrc);
        infoGrid.Children.Add(valSrc);
        infoGrid.Children.Add(lblStatus);
        infoGrid.Children.Add(statusValue);
        infoCard.Child = infoGrid;
        body.Children.Add(infoCard);

        // Progress bar + status detail (visible during/after install)
        progressWrap = new Grid { Margin = new Thickness(0, 14, 0, 0), Visibility = Visibility.Collapsed };
        var progressStack = new StackPanel();
        var track = new Border {
            Height = 7,
            CornerRadius = new CornerRadius(4),
            Background = Br("#2B2C27"),
            ClipToBounds = true
        };
        progressFill = new Border {
            Height = 7,
            CornerRadius = new CornerRadius(4),
            Background = Gold,
            HorizontalAlignment = H.Left,
            Width = 0
        };
        track.Child = progressFill;
        progressStack.Children.Add(track);
        detailText = new TextBlock {
            Text = "",
            FontSize = 12,
            Foreground = InkSoft,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 7, 0, 0)
        };
        progressStack.Children.Add(detailText);
        progressWrap.Children.Add(progressStack);
        body.Children.Add(progressWrap);

        // Buttons row
        var btnRow = new Grid { Margin = new Thickness(0, 22, 0, 0) };
        btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
        btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        closeBtn = MakeButton("Выйти", GhostBg, GhostHover, GhostBorder, InkLight, 14, FontWeights.Medium, 128);
        closeBtn.Click += (s, e) => CloseWindow();
        Grid.SetColumn(closeBtn, 0);
        btnRow.Children.Add(closeBtn);

        installBtnText = new TextBlock {
            Text = isBroken ? "Восстановить WebView2" : "Установить WebView2",
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Foreground = GoldInk,
            VerticalAlignment = V.Center
        };
        var installContent = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = H.Center, VerticalAlignment = V.Center };
        installContent.Children.Add(new ShapePath {
            Data = Geometry.Parse("M12 3V15 M6.6 9.6L12 15 17.4 9.6 M4 16V18.5Q4 21 6.5 21H17.5Q20 21 20 18.5V16"),
            Stroke = GoldInk,
            StrokeThickness = 2.2,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Width = 17,
            Height = 17,
            Stretch = Stretch.Uniform,
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = V.Center
        });
        installContent.Children.Add(installBtnText);

        installBtn = MakeButton(installContent, Gold, GoldHot, Gold, GoldInk, 0);
        installBtn.Click += async (s, e) => await StartInstallAsync();
        Grid.SetColumn(installBtn, 2);
        btnRow.Children.Add(installBtn);
        body.Children.Add(btnRow);

        // Manual download link
        var manualLink = new TextBlock {
            Text = "Скачать вручную с сайта Microsoft →",
            FontSize = 12,
            Foreground = InkMuted,
            HorizontalAlignment = H.Center,
            Cursor = Cursors.Hand,
            Margin = new Thickness(0, 14, 0, 0)
        };
        manualLink.MouseEnter += (s, e) => manualLink.Foreground = Gold;
        manualLink.MouseLeave += (s, e) => manualLink.Foreground = InkMuted;
        manualLink.MouseLeftButtonUp += (s, e) => {
            try { Process.Start(new ProcessStartInfo(WebView2Gate.DownloadPageUrl) { UseShellExecute = true }); } catch {}
        };
        body.Children.Add(manualLink);

        root.Children.Add(body);
        outer.Child = root;
        Content = outer;

        // Drag card by empty space
        outer.MouseLeftButtonDown += (s, e) => {
            if (e.ButtonState == MouseButtonState.Pressed) {
                try { DragMove(); } catch {}
            }
        };

        // Subtle entrance animation
        Loaded += (s, e) => {
            outer.Opacity = 0;
            var tt = new TranslateTransform(0, 12);
            outer.RenderTransform = tt;
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            outer.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease });
            tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(12, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease });
        };

        Closed += (s, e) => {
            try { cts.Cancel(); cts.Dispose(); } catch {}
        };
    }

    // Small helper to avoid typo above
    void CloseWindow() {
        try { cts.Cancel(); } catch {}
        if (!busy) DialogResult = false;
        else { try { Close(); } catch {} }
    }

    static Button MakeCircleCloseButton() {
        var btn = new Button {
            Width = 32,
            Height = 32,
            Cursor = Cursors.Hand,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Content = new ShapePath {
                Data = Geometry.Parse("M6 6L18 18 M18 6L6 18"),
                Stroke = Br("#8A887C"),
                StrokeThickness = 1.9,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Width = 11,
                Height = 11,
                Stretch = Stretch.Uniform
            }
        };
        var tpl = new ControlTemplate(typeof(Button));
        var bd = new FrameworkElementFactory(typeof(Border), "bd");
        bd.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(16));
        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, H.Center);
        cp.SetValue(ContentPresenter.VerticalAlignmentProperty, V.Center);
        bd.AppendChild(cp);
        tpl.VisualTree = bd;
        var hov = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hov.Setters.Add(new Setter(Border.BackgroundProperty, Br("#2A2B26"), "bd"));
        tpl.Triggers.Add(hov);
        btn.Template = tpl;
        return btn;
    }

    static Button MakeButton(object content, Brush bg, Brush hoverBg, Brush border, Brush fg, double minWidth) {
        return MakeButtonCore(content, bg, hoverBg, border, fg, 14, FontWeights.Medium, minWidth);
    }

    static Button MakeButton(string text, Brush bg, Brush hoverBg, Brush border, Brush fg, double fontSize, FontWeight fw, double minWidth) {
        return MakeButtonCore(text, bg, hoverBg, border, fg, fontSize, fw, minWidth);
    }

    static Button MakeButtonCore(object content, Brush bg, Brush hoverBg, Brush border, Brush fg, double fontSize, FontWeight fw, double minWidth) {
        var btn = new Button {
            Content = content,
            Height = 46,
            MinWidth = minWidth,
            Padding = new Thickness(18, 0, 18, 0),
            Cursor = Cursors.Hand,
            Background = bg,
            BorderBrush = border,
            BorderThickness = new Thickness(1),
            Foreground = fg,
            FontSize = fontSize,
            FontWeight = fw
        };
        var tpl = new ControlTemplate(typeof(Button));
        var bd = new FrameworkElementFactory(typeof(Border), "bd");
        bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
        bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
        bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
        bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(14));
        bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, H.Center);
        cp.SetValue(ContentPresenter.VerticalAlignmentProperty, V.Center);
        bd.AppendChild(cp);
        tpl.VisualTree = bd;

        var hov = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hov.Setters.Add(new Setter(Border.BackgroundProperty, hoverBg, "bd"));
        tpl.Triggers.Add(hov);

        var dis = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        dis.Setters.Add(new Setter(UIElement.OpacityProperty, 0.62, "bd"));
        tpl.Triggers.Add(dis);

        btn.Template = tpl;
        return btn;
    }

    void SetProgress(double ratio) {
        double maxW = 396;
        if (progressFill.Parent is Border track && track.ActualWidth > 10) maxW = track.ActualWidth;
        double target = Math.Max(0, Math.Min(1, ratio)) * maxW;
        progressFill.BeginAnimation(WidthProperty, null);
        progressFill.RenderTransform = null;
        progressFill.Width = target;
    }

    void StartPulseProgress() {
        double maxW = 396;
        if (progressFill.Parent is Border track && track.ActualWidth > 10) maxW = track.ActualWidth;
        progressFill.Width = maxW * 0.34;
        var tt = new TranslateTransform(-maxW * 0.34, 0);
        progressFill.RenderTransform = tt;
        var anim = new DoubleAnimation(-maxW * 0.34, maxW, TimeSpan.FromMilliseconds(1150)) {
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        tt.BeginAnimation(TranslateTransform.XProperty, anim);
    }

    void StopPulseProgress() {
        progressFill.RenderTransform = null;
    }

    async Task StartInstallAsync() {
        if (busy) return;
        busy = true;
        installBtn.IsEnabled = false;
        closeBtn.IsEnabled = false;
        xBtn.IsEnabled = false;
        progressWrap.Visibility = Visibility.Visible;
        statusValue.Foreground = Gold;
        statusValue.Text = "Загрузка…";
        installBtnText.Text = "Загрузка…";
        detailText.Text = "Подключение к серверам Microsoft…";
        SetProgress(0.05);

        string tempExe = IOPath.Combine(IOPath.GetTempPath(), "MicrosoftEdgeWebview2Setup_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".exe");
        try {
            // 1. Download official Microsoft Edge WebView2 Evergreen Bootstrapper
            using (var handler = new HttpClientHandler { AllowAutoRedirect = true })
            using (var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(120) }) {
                http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "StenBrowser/" + Boot.CurrentVersion);
                using (var resp = await http.GetAsync(WebView2Gate.BootstrapperUrl, HttpCompletionOption.ResponseHeadersRead, cts.Token)) {
                    resp.EnsureSuccessStatusCode();
                    long total = resp.Content.Headers.ContentLength ?? -1;
                    using (var src = await resp.Content.ReadAsStreamAsync())
                    using (var dst = new FileStream(tempExe, FileMode.Create, FileAccess.Write, FileShare.None)) {
                        var buf = new byte[16384];
                        long readTotal = 0;
                        int n;
                        while ((n = await src.ReadAsync(buf, 0, buf.Length, cts.Token)) > 0) {
                            await dst.WriteAsync(buf, 0, n, cts.Token);
                            readTotal += n;
                            if (total > 0) {
                                double r = (double)readTotal / total;
                                SetProgress(r);
                                detailText.Text = string.Format("Скачано {0:0.0} из {1:0.0} МБ…", readTotal / 1048576.0, total / 1048576.0);
                            } else {
                                detailText.Text = string.Format("Скачано {0:0.0} МБ…", readTotal / 1048576.0);
                            }
                        }
                    }
                }
            }

            // Validate PE executable header ("MZ") and minimum size
            var fi = new FileInfo(tempExe);
            if (!fi.Exists || fi.Length < 100000) throw new IOException("Загруженный установщик повреждён или неполный.");
            using (var fs = File.OpenRead(tempExe)) {
                int b0 = fs.ReadByte();
                int b1 = fs.ReadByte();
                if (b0 != 'M' || b1 != 'Z') throw new IOException("Загруженный файл не является исполняемым файлом Windows.");
            }

            // 2. Run installer
            statusValue.Text = "Установка…";
            installBtnText.Text = "Установка…";
            detailText.Text = "Идёт установка Microsoft Edge WebView2 Runtime. Подождите…";
            StartPulseProgress();

            // When registry already has a broken entry, run interactive /install so Microsoft EdgeUpdate can repair it cleanly.
            string args = isBroken ? "/install" : "/silent /install";
            int exitCode = await Task.Run(() => {
                var psi = new ProcessStartInfo(tempExe, args) { UseShellExecute = true };
                using (var proc = Process.Start(psi)) {
                    if (proc == null) throw new InvalidOperationException("Не удалось запустить установщик Microsoft.");
                    proc.WaitForExit();
                    return proc.ExitCode;
                }
            });

            StopPulseProgress();

            // 3. Re-check installation
            if (WebView2Gate.IsInstalled(out string ver, out _)) {
                SetProgress(1.0);
                statusValue.Foreground = OkText;
                statusValue.Text = "Установлен (" + ver.Split(' ')[0] + ")";
                badgeBorder.Background = OkBg;
                badgeBorder.BorderBrush = OkBorder;
                badgeText.Foreground = OkText;
                badgeText.Text = "ГОТОВО";
                detailText.Text = "Компонент успешно установлен. Запускаем StenBrowser…";
                installBtnText.Text = "Запуск…";
                await Task.Delay(750);
                busy = false;
                DialogResult = true;
                return;
            }

            // If silent install couldn't complete (e.g. needs elevation or leftover repair), inform user clearly
            string codeNote = exitCode != 0 ? (" (код " + exitCode + ")") : "";
            throw new InvalidOperationException("Установка не завершилась" + codeNote + ". Попробуйте снова или скачайте установщик вручную с сайта Microsoft.");
        } catch (OperationCanceledException) {
            return;
        } catch (Exception ex) {
            StopPulseProgress();
            SetProgress(0);
            statusValue.Foreground = DangerText;
            statusValue.Text = "Ошибка установки";
            detailText.Text = ex.GetBaseException().Message;
            installBtnText.Text = "Повторить установку";
            installBtn.IsEnabled = true;
            closeBtn.IsEnabled = true;
            xBtn.IsEnabled = true;
            busy = false;
        } finally {
            try { if (File.Exists(tempExe)) File.Delete(tempExe); } catch {}
        }
    }
 }
}
