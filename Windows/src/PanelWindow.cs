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

/// The panel that drops down from the top-center of a screen when the pointer touches the top edge there.
/// With several screens, each one has its own hot zone: the panel opens on the screen the pointer is on,
/// and closes as soon as the pointer leaves it or moves to another screen.
public sealed class PanelWindow : Window
{
    public static PanelWindow? Instance { get; private set; }

    // Design size; the whole panel is scaled to fit the screen
    const double ContentHeight = 300;
    const double ShadowMargin = 24;
    const double TopInset = 12;
    const double MinDesignWidth = 1398, MaxDesignWidth = 1614;
    /// How big the panel is drawn for a screen of this width (in Windows' scaled pixels). Between two steps the size
    /// changes gradually: 13"–14" laptops 100%, 15"–16" about 110%, 17"–19" screens and wider up to 125%.
    static readonly (double Width, double Scale)[] ScaleSteps = { (1600, 1.0), (1680, 1.1), (1920, 1.25) };
    /// The open panel never covers more than this part of the screen's height
    const double MaxHeightShare = 0.45;

    readonly ScaleTransform scale = new(1, 1);
    readonly TranslateTransform slide = new();
    readonly Grid cardsHost = new();
    readonly Border shape;
    readonly Grid root;
    readonly SystemCard system = new();
    readonly TimeDateCard timeDate = new();
    readonly PrayerCard prayer = new();
    readonly NowPlayingCard nowPlaying = new();
    readonly ClipboardCard clipboard = new();
    readonly DispatcherTimer hover = new() { Interval = TimeSpan.FromMilliseconds(33) };
    readonly DispatcherTimer handles = new() { Interval = TimeSpan.FromSeconds(1) };
    readonly DispatcherTimer second = new() { Interval = TimeSpan.FromSeconds(1) };

    bool expanded;
    DateTime? hoverStart, leaveStart, flashUntil;
    /// The screen the pointer is resting on while it waits to open the panel
    IntPtr hoverDisplay;
    /// The screen the panel is on, and the panel's visible area there, in physical pixels
    Native.Display? display;
    Native.RECT visible;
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

        // Columns: System (CPU, RAM, Battery) | Time & Date | Prayer Times | Now Playing | Clipboard
        double[] widths = { 370, 250, 256, 200 };
        foreach (var w in widths)
        {
            cardsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w) });
            cardsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
        }
        cardsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var cards = new FrameworkElement[] { system.Root, timeDate.Root, prayer.Root, nowPlaying.Root, clipboard.Root };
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

        SourceInitialized += (_, _) =>
        {
            // Keep it out of Alt+Tab and do not take focus away from the app in use
            var hwnd = new WindowInteropHelper(this).Handle;
            long ex = Native.GetWindowLongPtr(hwnd, Native.GWL_EXSTYLE).ToInt64();
            Native.SetWindowLongPtr(hwnd, Native.GWL_EXSTYLE, new IntPtr(ex | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE));
        };
        new WindowInteropHelper(this).EnsureHandle();
        // A screen was plugged in, unplugged, moved or rescaled: lay the open panel out again where the pointer is
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (_, _) => Dispatcher.BeginInvoke(() =>
        {
            if (expanded && Native.GetCursorPos(out var p)) PlaceOn(Native.DisplayAt(p));
            SyncHandles();
        });
        handles.Tick += (_, _) => SyncHandles();
        handles.Start();
        SyncHandles();

        hover.Tick += (_, _) => TrackPointer();
        hover.Start();
        second.Tick += (_, _) => { var now = DateTime.Now; timeDate.Tick(now); prayer.Tick(now); nowPlaying.Tick(now); };

        SystemMonitor.Shared.Changed += () => { if (expanded) system.Rebuild(); };
        ClipboardStore.Shared.Changed += () => clipboard.Rebuild();
        CalendarState.Changed += () => { var now = DateTime.Now; timeDate.Rebuild(now); prayer.Rebuild(now); };
        AppSettings.Changed += () => { if (expanded) RefreshAll(); };
        AthanPlayer.Shared.Changed += () => prayer.Tick(DateTime.Now);
        PrayerReminder.Shared.Changed += () => prayer.Tick(DateTime.Now);
        PrayerReminder.Shared.FlashRequested += () => Flash(TimeSpan.FromSeconds(12));
        LocationService.Shared.Changed += () => prayer.Tick(DateTime.Now);
        SalahLog.Changed += () => { var now = DateTime.Now; timeDate.Rebuild(now); prayer.Rebuild(now); };
        NowPlaying.Shared.Changed += () => nowPlaying.Rebuild();
    }

    /// Testing aid for the README pictures: the open panel at its narrowest design width, drawn at 2× into a PNG
    public void RenderTo(string path, bool dark)
    {
        Pal.Apply(dark ? AppTheme.Dark : AppTheme.Light);
        shape.Background = Pal.Panel;
        shape.CornerRadius = new CornerRadius(0);
        shape.Effect = null;
        scale.ScaleX = scale.ScaleY = 1;
        cardsHost.Height = ContentHeight - TopInset - 14;
        SystemMonitor.Shared.Refresh();
        RefreshAll();
        var size = new Size(MinDesignWidth, ContentHeight);
        shape.Measure(size);
        shape.Arrange(new Rect(size));
        shape.UpdateLayout();
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap((int)(size.Width * 2), (int)(size.Height * 2), 192, 192, PixelFormats.Pbgra32);
        bitmap.Render(shape);
        var png = new System.Windows.Media.Imaging.PngBitmapEncoder();
        png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using var file = System.IO.File.Create(path);
        png.Save(file);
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
        system.Rebuild(); timeDate.Rebuild(now); prayer.Rebuild(now); nowPlaying.Rebuild(); clipboard.Rebuild();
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

    /// The small notch on each screen makes way for the panel where it is open
    void SyncHandles() => NotchHandle.Sync(expanded && display is { } d ? d.Handle : IntPtr.Zero);

    /// Puts the panel at the top-center of this screen, sized for it (13" laptops to 19" monitors and larger).
    void PlaceOn(Native.Display d)
    {
        display = d;
        SyncHandles();
        var hwnd = new WindowInteropHelper(this).Handle;
        var b = d.Bounds;
        const uint flags = Native.SWP_NOZORDER | Native.SWP_NOACTIVATE;
        // Move onto that screen first, so the panel takes on its scaling before it is sized
        Native.SetWindowPos(hwnd, IntPtr.Zero, b.Left, b.Top, 64, 64, flags);

        double dpi = d.Scale;
        double screen = d.Width / dpi;
        double available = screen - 40;
        double s = FitScale(screen, d.Height / dpi);
        double designWidth = Math.Min(MaxDesignWidth, Math.Max(MinDesignWidth, available / s));
        scale.ScaleX = scale.ScaleY = s;
        cardsHost.Width = designWidth - 28;
        cardsHost.Height = ContentHeight - TopInset - 14;
        Width = designWidth * s + ShadowMargin * 2;
        Height = ContentHeight * s + ShadowMargin;

        int w = (int)Math.Round(Width * dpi), h = (int)Math.Round(Height * dpi);
        int left = b.Left + (d.Width - w) / 2;
        Native.SetWindowPos(hwnd, IntPtr.Zero, left, b.Top, w, h, flags);
        int margin = (int)Math.Round(ShadowMargin * dpi);
        visible = new Native.RECT { Left = left + margin, Top = b.Top, Right = left + w - margin, Bottom = b.Top + h - margin };
    }

    /// Opens the panel when the pointer rests on the notch of a screen, and closes it once the pointer
    /// leaves the panel or goes to another screen.
    void TrackPointer()
    {
        if (!Native.GetCursorPos(out var p)) return;
        var now = DateTime.Now;
        var here = Native.DisplayAt(p);

        if (!expanded)
        {
            var b = here.Bounds;
            int center = (b.Left + b.Right) / 2;
            bool inHotZone = p.Y - b.Top <= 2 * here.Scale && Math.Abs(p.X - center) <= here.NotchWidth / 2;
            if (inHotZone && hoverDisplay == here.Handle)
            {
                if (now - hoverStart > TimeSpan.FromMilliseconds(120)) Expand(here);
            }
            else if (inHotZone) { hoverStart = now; hoverDisplay = here.Handle; }
            else { hoverStart = null; hoverDisplay = IntPtr.Zero; }
            return;
        }
        if (display is not { } current || !Native.DisplayExists(current)) { Collapse(); return; }
        bool sameScreen = here.Handle == current.Handle;
        if (flashUntil is DateTime f)
        {
            // A reminder stays open for a while, and follows the pointer to the screen in use
            if (now < f) { if (!sameScreen) PlaceOn(here); return; }
            flashUntil = null;
        }
        if (openMenus > 0 || Mouse.Captured != null) { leaveStart = null; return; }
        if (!sameScreen) { Collapse(); return; }

        int pad = (int)Math.Round(8 * current.Scale);
        bool inside = p.X >= visible.Left - pad && p.X <= visible.Right + pad && p.Y >= visible.Top - pad && p.Y <= visible.Bottom + pad;
        if (inside) leaveStart = null;
        else
        {
            leaveStart ??= now;
            if (now - leaveStart > TimeSpan.FromMilliseconds(300)) Collapse();
        }
    }

    void Expand(Native.Display on)
    {
        hoverStart = leaveStart = null;
        hoverDisplay = IntPtr.Zero;
        if (expanded) return;
        expanded = true;
        SystemMonitor.Shared.Start();
        LocationService.Shared.Start();
        RefreshAll();
        // Shown see-through first, so moving it to another screen (and that screen's scaling) is never seen
        root.BeginAnimation(OpacityProperty, null);
        root.Opacity = 0;
        Show();
        PlaceOn(on);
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
        fade.Completed += (_, _) => { if (!expanded) { Hide(); SyncHandles(); } };
        root.BeginAnimation(OpacityProperty, fade);
        slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -16, TimeSpan.FromMilliseconds(130)));
    }

    /// Opens the panel for a while so a reminder can be seen without moving the pointer.
    public void Flash(TimeSpan duration)
    {
        flashUntil = DateTime.Now + duration;
        if (Native.GetCursorPos(out var p)) Expand(Native.DisplayAt(p));
    }

    /// Keeps the panel open while one of its menus is showing.
    public static void TrackMenu(ContextMenu menu)
    {
        menu.Opened += (_, _) => openMenus++;
        menu.Closed += (_, _) => openMenus = Math.Max(0, openMenus - 1);
    }
}
