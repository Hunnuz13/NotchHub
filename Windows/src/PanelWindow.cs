using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace NotchHub;

/// The panel that drops down from the top-center of the screen when the pointer touches the top edge there.
public sealed class PanelWindow : Window
{
    public static PanelWindow? Instance { get; private set; }

    // Design size; the whole panel is scaled to fit the screen
    const double ContentHeight = 300;
    const double ShadowMargin = 24;
    const double TopInset = 12;
    const double MinDesignWidth = 1264, MaxDesignWidth = 1480;
    /// How big the panel is drawn for a screen of this width (in Windows' scaled pixels). Between two steps the size
    /// changes gradually: 13"–14" laptops 100%, 15"–16" about 110%, 17"–19" screens and wider up to 125%.
    static readonly (double Width, double Scale)[] ScaleSteps = { (1600, 1.0), (1680, 1.1), (1920, 1.25) };
    /// The open panel never covers more than this part of the screen's height
    const double MaxHeightShare = 0.45;
    /// Width of the area at the top-center of the screen that opens the panel
    const double HotZoneWidth = 360;

    readonly ScaleTransform scale = new(1, 1);
    readonly TranslateTransform slide = new();
    readonly Grid cardsHost = new();
    readonly Border shape;
    readonly Grid root;
    readonly ChipCard chip = new();
    readonly BatteryCard battery = new();
    readonly TimeDateCard timeDate = new();
    readonly PrayerCard prayer = new();
    readonly ClipboardCard clipboard = new();
    readonly DispatcherTimer hover = new() { Interval = TimeSpan.FromMilliseconds(33) };
    readonly DispatcherTimer second = new() { Interval = TimeSpan.FromSeconds(1) };

    bool expanded;
    DateTime? hoverStart, leaveStart, flashUntil;
    static int openMenus;


    public PanelWindow()
    {
        Instance = this;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        Title = "NotchHub";

        // Columns: CPU & RAM | Battery | Time & Date | Prayer Times | Clipboard
        double[] widths = { 196, 240, 250, 256 };
        foreach (var w in widths)
        {
            cardsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w) });
            cardsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
        }
        cardsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var cards = new FrameworkElement[] { chip.Root, battery.Root, timeDate.Root, prayer.Root, clipboard.Root };
        for (int i = 0; i < cards.Length; i++) { Grid.SetColumn(cards[i], i * 2); cardsHost.Children.Add(cards[i]); }
        cardsHost.Margin = new Thickness(14, TopInset, 14, 14);
        cardsHost.LayoutTransform = scale;

        shape = new Border
        {
            CornerRadius = new CornerRadius(0, 0, 26, 26),
            Child = cardsHost,
            Effect = new DropShadowEffect { BlurRadius = 24, ShadowDepth = 6, Direction = 270, Opacity = 0.3 },
        };
        root = new Grid { Margin = new Thickness(ShadowMargin, 0, ShadowMargin, ShadowMargin), RenderTransform = slide };
        root.Children.Add(shape);
        Content = root;

        NumberSubstitution.SetSubstitution(cardsHost, NumberSubstitutionMethod.European);
        cardsHost.FlowDirection = Lang.Direction;
        cardsHost.Language = System.Windows.Markup.XmlLanguage.GetLanguage(Lang.IsArabic ? "ar-EG" : "en-US");
        ApplyTheme();
        Layout();

        SourceInitialized += (_, _) =>
        {
            // Keep it out of Alt+Tab and do not take focus away from the app in use
            var hwnd = new WindowInteropHelper(this).Handle;
            long ex = Native.GetWindowLongPtr(hwnd, Native.GWL_EXSTYLE).ToInt64();
            Native.SetWindowLongPtr(hwnd, Native.GWL_EXSTYLE, new IntPtr(ex | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE));
        };
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (_, _) => Dispatcher.BeginInvoke(Layout);

        hover.Tick += (_, _) => TrackPointer();
        hover.Start();
        second.Tick += (_, _) => { var now = DateTime.Now; timeDate.Tick(now); prayer.Tick(now); };

        SystemMonitor.Shared.Changed += () => { if (expanded) { chip.Rebuild(); battery.Rebuild(); } };
        ClipboardStore.Shared.Changed += () => clipboard.Rebuild();
        CalendarState.Changed += () => { var now = DateTime.Now; timeDate.Rebuild(now); prayer.Rebuild(now); };
        AppSettings.Changed += () => { if (expanded) RefreshAll(); };
        AthanPlayer.Shared.Changed += () => prayer.Tick(DateTime.Now);
        PrayerReminder.Shared.Changed += () => prayer.Tick(DateTime.Now);
        PrayerReminder.Shared.FlashRequested += () => Flash(TimeSpan.FromSeconds(12));
        LocationService.Shared.Changed += () => prayer.Tick(DateTime.Now);
    }

    public void ApplyTheme()
    {
        Pal.Apply(AppSettings.S.Theme);
        shape.Background = Pal.Panel;
        RefreshAll();
    }

    /// Arabic lays the panel out right to left; digits stay Western (0–9).
    public void ApplyLanguage()
    {
        cardsHost.FlowDirection = Lang.Direction;
        cardsHost.Language = System.Windows.Markup.XmlLanguage.GetLanguage(Lang.IsArabic ? "ar-EG" : "en-US");
        RefreshAll();
    }

    void RefreshAll()
    {
        var now = DateTime.Now;
        chip.Rebuild(); battery.Rebuild(); timeDate.Rebuild(now); prayer.Rebuild(now); clipboard.Rebuild();
    }

    /// Fits the panel to the screen, from 13" laptops to 19" monitors and larger.
    public static double FitScale(double screen, double screenHeight)
    {
        double available = screen - 40;
        double s;
        if (available < MinDesignWidth) s = available / MinDesignWidth;   // small screens: shrink so nothing is cut off
        else
        {
            s = ScaleSteps[^1].Scale;
            for (int i = 0; i + 1 < ScaleSteps.Length; i++)
            {
                var (a, b) = (ScaleSteps[i], ScaleSteps[i + 1]);
                if (screen >= b.Width) continue;
                s = screen <= a.Width ? a.Scale : a.Scale + (b.Scale - a.Scale) * (screen - a.Width) / (b.Width - a.Width);
                break;
            }
        }
        // Short screens (for example 1280 × 720): keep the panel from covering too much
        s = Math.Min(s, screenHeight * MaxHeightShare / ContentHeight);
        return Math.Max(0.6, s);
    }

    void Layout()
    {
        double screen = SystemParameters.PrimaryScreenWidth;
        double available = screen - 40;
        double s = FitScale(screen, SystemParameters.PrimaryScreenHeight);
        double designWidth = Math.Min(MaxDesignWidth, Math.Max(MinDesignWidth, available / s));
        scale.ScaleX = scale.ScaleY = s;
        cardsHost.Width = designWidth - 28;
        cardsHost.Height = ContentHeight - TopInset - 14;
        Width = designWidth * s + ShadowMargin * 2;
        Height = ContentHeight * s + ShadowMargin;
        Left = (screen - Width) / 2;
        Top = 0;
    }

    /// Opens the panel when the pointer rests at the top-center edge, and closes it once the pointer leaves.
    void TrackPointer()
    {
        if (!Native.GetCursorPos(out var p)) return;
        double dpi = Native.GetDpiForSystem() / 96.0;
        double x = p.X / dpi, y = p.Y / dpi;
        double screen = SystemParameters.PrimaryScreenWidth;
        var now = DateTime.Now;

        if (!expanded)
        {
            bool inHotZone = y <= 2 && Math.Abs(x - screen / 2) <= HotZoneWidth / 2;
            if (inHotZone)
            {
                hoverStart ??= now;
                if (now - hoverStart > TimeSpan.FromMilliseconds(120)) Expand();
            }
            else hoverStart = null;
            return;
        }
        if (openMenus > 0 || Mouse.Captured != null) { leaveStart = null; return; }
        if (flashUntil is DateTime f) { if (now < f) return; flashUntil = null; }

        bool inside = x >= Left + ShadowMargin - 8 && x <= Left + Width - ShadowMargin + 8 && y <= Top + Height - ShadowMargin + 8;
        if (inside) leaveStart = null;
        else
        {
            leaveStart ??= now;
            if (now - leaveStart > TimeSpan.FromMilliseconds(300)) Collapse();
        }
    }

    void Expand()
    {
        hoverStart = leaveStart = null;
        if (expanded) return;
        expanded = true;
        Layout();
        SystemMonitor.Shared.Start();
        LocationService.Shared.Start();
        RefreshAll();
        Show();
        second.Start();
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        root.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));
        slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-24, 0, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease });
    }

    void Collapse()
    {
        leaveStart = null;
        if (!expanded) return;
        expanded = false;
        second.Stop();
        SystemMonitor.Shared.Stop();
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(130));
        fade.Completed += (_, _) => { if (!expanded) Hide(); };
        root.BeginAnimation(OpacityProperty, fade);
        slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -16, TimeSpan.FromMilliseconds(130)));
    }

    /// Opens the panel for a while so a reminder can be seen without moving the pointer.
    public void Flash(TimeSpan duration)
    {
        flashUntil = DateTime.Now + duration;
        Expand();
    }

    /// Keeps the panel open while one of its menus is showing.
    public static void TrackMenu(ContextMenu menu)
    {
        menu.Opened += (_, _) => openMenus++;
        menu.Closed += (_, _) => openMenus = Math.Max(0, openMenus - 1);
    }
}
