using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace NotchHub;

/// The Settings window, built in code. Standard controls follow the Windows 11 (Fluent) theme.
public sealed class SettingsWindow : Window
{
    static SettingsWindow? open;

    public static void ShowWindow()
    {
        if (open == null)
        {
            open = new SettingsWindow();
            open.Closed += (_, _) => open = null;
            open.Show();
        }
        open.Activate();
    }

    readonly StackPanel page = new() { Margin = new Thickness(24, 16, 24, 24) };
    AppSettings S => AppSettings.S;

    SettingsWindow()
    {
        Title = L("NotchHub Settings");
        Width = 560; Height = 760;
        MinWidth = 480; MinHeight = 400;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        UpdateIcon();
        Content = new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Build();
        Activated += (_, _) => Build();   // picks up changes made in the panel or in Windows Settings
        // Listen turns back into Stop and back again as the Athan starts and ends
        Action athanChanged = Rebuild;
        AthanPlayer.Shared.Changed += athanChanged;
        Closed += (_, _) => AthanPlayer.Shared.Changed -= athanChanged;
        // Shows the result of "Check for Updates" as soon as it arrives
        Action updatesChanged = Rebuild;
        UpdateChecker.Shared.Changed += updatesChanged;
        Closed += (_, _) => UpdateChecker.Shared.Changed -= updatesChanged;
        // Only the bar and its text change while downloading, not the whole page
        Action progressed = () =>
        {
            if (updateBar != null) updateBar.Value = UpdateChecker.Shared.Progress;
            if (updateText != null) updateText.Text = UpdateChecker.Shared.ProgressText;
        };
        UpdateChecker.Shared.Progressed += progressed;
        Closed += (_, _) => UpdateChecker.Shared.Progressed -= progressed;
    }

    /// The download bar and its text, while an update is downloading
    ProgressBar? updateBar;
    TextBlock? updateText;

    /// The open Settings window switches its icon when Windows switches between light and dark
    public static void UpdateOpenIcon() => open?.UpdateIcon();

    /// Light icon in light mode, dark icon in dark mode
    void UpdateIcon()
    {
        try { Icon = BitmapFrame.Create(Pal.IconUri(Pal.UseLightIcon(forTaskbar: false))); } catch { }
    }

    void Rebuild() => Dispatcher.BeginInvoke(Build);

    void Build()
    {
        var scroll = (Content as ScrollViewer)?.VerticalOffset ?? 0;
        UpdateIcon();
        Title = L("NotchHub Settings");
        FlowDirection = Lang.Direction;
        page.Children.Clear();

        // Appearance
        Section(L("Appearance"),
            Row(L("Language"), Combo(Enum.GetValues<AppLanguage>(), S.Language, l => l.Title(), v =>
            {
                S.Language = v;
                Lang.Apply();
                S.Save();
                Rebuild();
            })),
            Note(L("Match System uses Arabic when Windows is in Arabic, and English for any other language.")),
            Row(L("Theme"), Combo(Enum.GetValues<AppTheme>(), S.Theme, t => t == AppTheme.System ? L("Match Windows") : L(t.ToString()), v => { S.Theme = v; S.Save(); })),
            Row(L("Temperature"), Combo(Enum.GetValues<TempUnit>(), S.TempUnit, t => t == TempUnit.Celsius ? "°C" : "°F", v => { S.TempUnit = v; S.Save(); })));

        // Prayer times
        var loc = LocationService.Shared;
        var prayerRows = new System.Collections.Generic.List<UIElement>
        {
            Row(L("Calculation method"), Combo(Enum.GetValues<CalcMethod>(), S.Method, m => m.Title(), v => { S.Method = v; S.Save(); })),
            Row(L("Asr"), Combo(new[] { false, true }, S.HanafiAsr, h => h ? L("Hanafi") : L("Standard (Shafi, Maliki, Hanbali)"), v => { S.HanafiAsr = v; S.Save(); })),
            Row(L("Location"), Combo(new[] { false, true }, S.UseManualLocation, m => m ? L("Choose a city") : L("Automatic"), v => { S.UseManualLocation = v; S.Save(); Rebuild(); })),
        };
        if (S.UseManualLocation)
        {
            var box = new TextBox { Text = "", MinWidth = 220, Padding = new Thickness(4, 3, 4, 3), VerticalContentAlignment = VerticalAlignment.Center };
            var message = Note("");
            var find = new Button { Content = L("Find"), Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(14, 4, 14, 4) };
            async void Find()
            {
                var q = box.Text.Trim();
                if (q.Length == 0) return;
                message.Text = L("Searching…");
                var r = await LocationService.FindCityAsync(q);
                if (r == null) { message.Text = L("City not found. Try \"City, Country\"."); return; }
                S.ManualLatitude = r.Latitude; S.ManualLongitude = r.Longitude; S.ManualCity = r.Name; S.Save();
                message.Text = L("Found: {0} ({1})", r.Name, $"{r.Latitude:0.0000}, {r.Longitude:0.0000}");
            }
            find.Click += (_, _) => Find();
            box.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) Find(); };
            var search = new DockPanel();
            DockPanel.SetDock(find, Dock.Right);
            search.Children.Add(find);
            search.Children.Add(box);
            prayerRows.Add(Row(L("City, country"), search));
            prayerRows.Add(Note(L("Type a city, for example \"Cairo\" or \"Riyadh, Saudi Arabia\", then press Find.")));
            if (S.ManualCity.Length > 0) prayerRows.Add(Row(L("Selected"), Value(S.ManualCity)));
            prayerRows.Add(message);
            prayerRows.Add(Note(L("City search uses the free Open-Meteo service; only the city name you type is sent.")));
        }
        else
        {
            prayerRows.Add(Row(L("Current"), Value(loc.Latitude is double la && loc.Longitude is double lo ? $"{la:0.00}, {lo:0.00}" : L("Unknown"))));
            if (loc.Status.Length > 0) prayerRows.Add(Note(L(loc.Status)));
            prayerRows.Add(loc.Denied
                ? Btn(L("Open Location Settings"), LocationService.OpenPrivacySettings)
                : Btn(L("Refresh location"), () => { loc.Start(true); }));
        }
        Section(L("Prayer Times"), prayerRows.ToArray());

        // Hijri date
        var h = new HijriDate(DateTime.Now, S.HijriOffset);
        Section(L("Hijri Date"),
            Row(L("Adjust by"), Combo(new[] { -2, -1, 0, 1, 2 }, S.HijriOffset, OffsetText, v => { S.HijriOffset = v; S.Save(); Rebuild(); })),
            Row(L("Today"), Value(h.BothLanguages)),
            Note(L("Based on the Umm al-Qura calendar. Adjust it if your country's moon sighting differs.")));

        // Prayer alerts
        var alerts = new System.Collections.Generic.List<UIElement>
        {
            Check(L("Prayer alerts — turn off to silence every Athan and reminder"), S.RemindersEnabled, v => { S.RemindersEnabled = v; S.Save(); Rebuild(); }),
        };
        if (S.RemindersEnabled)
        {
            foreach (var p in Enum.GetValues<Prayer>())
            {
                var prayer = p;
                alerts.Add(Row(Lang.IsArabic ? p.Name() : $"{p.Name()}   {p.Arabic()}", Combo(AlertModes.Choices(p), S.AlertModeFor(p), m => m.Title(),
                                                                    v => { S.PrayerAlerts[prayer] = v; S.Save(); })));
            }
            alerts.Add(Note(L("Athan plays the call to prayer. Notify shows a notification with a sound. Sunrise has no Athan; Notify tells you Fajr time has ended.")));
            alerts.Add(Row(L("Remind me before"), Combo(new[] { 0, 5, 10, 15, 20, 30 }, S.ReminderMinutes,
                                                     m => m == 0 ? L("Off") : Lang.IsArabic ? Lang.ArabicMinutes(m) : $"{m} minutes",
                                                     v => { S.ReminderMinutes = v; S.Save(); })));
            if (!PrayerReminder.NotificationsAllowed)
            {
                alerts.Add(Warning(L("Notifications are turned off for NotchHub."),
                                   L("The Athan still plays. Reminders open the panel and show there instead.")));
                alerts.Add(Btn(L("Open Notification Settings"), PrayerReminder.OpenNotificationSettings));
            }
        }
        Section(L("Prayer Alerts"), alerts.ToArray());

        // Athan voice
        var player = AthanPlayer.Shared;
        var volume = new Slider { Minimum = 0.1, Maximum = 1, Value = S.AthanVolume, Width = 220 };
        volume.ValueChanged += (_, e) => { S.AthanVolume = e.NewValue; player.SetVolume(e.NewValue); S.Save(); };
        Section(L("Athan Voice"),
            Row(L("Athan"), Combo(Enum.GetValues<AthanVoice>(), S.AthanVoice, v => v.Title(), v => { S.AthanVoice = v; S.Save(); Rebuild(); })),
            AthanPreviewRow(false),
            AthanLibrary.Has(S.AthanVoice, true) ? AthanPreviewRow(true) : new FrameworkElement(),
            Row(L("Volume"), volume),
            Note(L("The recordings are built into NotchHub.")));

        // Clipboard
        Section(L("Clipboard"),
            Row(L("Keep the last"), Combo(Enumerable.Range(1, 30).Select(i => i * 10).ToArray(), S.HistoryLimit, n => L("{0} items", n),
                                       v => { S.HistoryLimit = v; S.Save(); ClipboardStore.Shared.Trim(); })),
            Note(L("Pinned items are always kept. Copies that apps mark as private, like passwords, are ignored.")),
            Btn(L("Clear history (keeps pinned)"), ClipboardStore.Shared.ClearUnpinned));

        // Updates
        Section(L("Updates"), UpdateRows());

        // General
        Section(L("General"),
            Check(L("Start NotchHub when Windows starts"), AppSettings.StartWithWindows, v => AppSettings.StartWithWindows = v),
            Note(L("Move the pointer onto the small notch at the top of any screen, or click the tray icon, to open the panel.")),
            Btn(L("Quit NotchHub"), () => Application.Current.Shutdown()));

        Dispatcher.BeginInvoke(() => (Content as ScrollViewer)?.ScrollToVerticalOffset(scroll));
    }

    static string OffsetText(int d)
    {
        if (d == 0) return L("No change");
        string sign = d > 0 ? "+" : "";
        if (Lang.IsArabic) return $"{sign}{d} " + (Math.Abs(d) == 1 ? "يوم" : "يومان");
        return $"{sign}{d} day{(Math.Abs(d) == 1 ? "" : "s")}";
    }

    /// The version, the "Check for Updates" button and how the check or the update is going.
    UIElement[] UpdateRows()
    {
        var u = UpdateChecker.Shared;
        var check = Btn(L("Check for Updates"), u.Check);
        check.IsEnabled = !u.IsBusy;
        check.VerticalAlignment = VerticalAlignment.Center;
        var version = new DockPanel();
        DockPanel.SetDock(check, Dock.Right);
        version.Children.Add(check);
        version.Children.Add(new TextBlock
        {
            Text = $"{L("Version")}  {UpdateChecker.CurrentVersion}", FontSize = 14, VerticalAlignment = VerticalAlignment.Center,
        });
        var rows = new System.Collections.Generic.List<UIElement> { version };
        TextBlock Status(string text, Brush brush) => new()
        {
            Text = text, FontSize = 13, TextWrapping = TextWrapping.Wrap, Foreground = brush, FontWeight = FontWeights.SemiBold,
        };
        switch (u.State)
        {
            case UpdateChecker.Status.Idle:
                rows.Add(Note(L("Updates come from NotchHub's GitHub page.")));
                break;
            case UpdateChecker.Status.Checking:
                rows.Add(Note(L("Checking for updates…")));
                break;
            case UpdateChecker.Status.UpToDate:
                rows.Add(Status("\u2714  " + L("You have the latest version ({0}).", UpdateChecker.CurrentVersion), Pal.Green));
                break;
            case UpdateChecker.Status.Failed:
                rows.Add(Status("\u26A0  " + L("Could not check for updates. Check your internet connection and try again."), Pal.Orange));
                break;
            case UpdateChecker.Status.Downloading:
                rows.Add(Status("\u2B07  " + L("Downloading version {0}…", u.LatestVersion), Pal.Blue));
                rows.Add(updateBar = new ProgressBar { Height = 6, Maximum = 1, Value = u.Progress });
                updateText = Note(u.ProgressText);
                updateText.VerticalAlignment = VerticalAlignment.Center;
                var cancel = Btn(L("Cancel"), u.Cancel);
                var line = new DockPanel();
                DockPanel.SetDock(cancel, Dock.Right);
                line.Children.Add(cancel);
                line.Children.Add(updateText);
                rows.Add(line);
                break;
            case UpdateChecker.Status.Installing:
                rows.Add(Status(L("Installing version {0}…", u.LatestVersion), Pal.Blue));
                rows.Add(new ProgressBar { Height = 6, IsIndeterminate = true });
                rows.Add(Note(L("NotchHub closes and opens again by itself.")));
                break;
            case UpdateChecker.Status.InstallFailed:
                rows.Add(Status("\u26A0  " + L("Version {0} could not be installed. Try again, or get it from GitHub.", u.LatestVersion), Pal.Orange));
                rows.Add(Btn(L("Open GitHub"), () => LocationService.OpenUri(u.PageUrl)));
                break;
        }
        return rows.ToArray();
    }

    /// One built-in recording, with a button to listen to it.
    UIElement AthanPreviewRow(bool fajr)
    {
        var voice = S.AthanVoice;
        var player = AthanPlayer.Shared;
        bool playing = player.IsPlaying && (player.Prayer == Prayer.Fajr) == fajr;
        var title = new TextBlock
        {
            Text = fajr ? L("{0} · Fajr", voice.Title()) : Lang.IsArabic ? voice.Arabic() : $"{voice.Title()} · {voice.Arabic()}",
            FontSize = 14,
        };
        var sub = new TextBlock
        {
            Text = fajr ? L("Plays for Fajr") : voice.Muezzin(),
            FontSize = 12, Foreground = SystemColors.GrayTextBrush,
        };
        var listen = SmallBtn(playing ? "\u25A0  " + L("Stop") : "\u25B6  " + L("Listen"), () =>
        {
            if (playing) player.Stop(); else player.Play(voice, fajr ? Prayer.Fajr : null);
        });
        listen.VerticalAlignment = VerticalAlignment.Center;
        var g = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
        DockPanel.SetDock(listen, Dock.Right);
        g.Children.Add(listen);
        g.Children.Add(new StackPanel { Children = { title, sub } });
        return g;
    }

    // --- building blocks ---

    void Section(string title, params UIElement[] rows)
    {
        page.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(2, 18, 0, 8) });
        // (FlowDirection on the window mirrors the margins and rows for Arabic)
        var stack = new StackPanel();
        foreach (var r in rows)
        {
            if (r is FrameworkElement fe && fe.Margin == default) fe.Margin = new Thickness(0, 4, 0, 4);
            stack.Children.Add(r);
        }
        page.Children.Add(new Border
        {
            Child = stack, Padding = new Thickness(16, 10, 16, 10), CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1), BorderBrush = new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)),
            Background = new SolidColorBrush(Color.FromArgb(14, 128, 128, 128)),
        });
    }

    static UIElement Row(string label, UIElement control)
    {
        var d = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
        if (control is FrameworkElement fe) { fe.VerticalAlignment = VerticalAlignment.Center; fe.Margin = new Thickness(12, 0, 0, 0); }
        DockPanel.SetDock(control, Dock.Right);
        d.Children.Add(control);
        d.Children.Add(new TextBlock { Text = label, FontSize = 14, VerticalAlignment = VerticalAlignment.Center });
        return d;
    }

    static ComboBox Combo<T>(T[] values, T current, Func<T, string> title, Action<T> onChange)
    {
        var c = new ComboBox { MinWidth = 200 };
        foreach (var v in values) c.Items.Add(new ComboBoxItem { Content = title(v), Tag = v });
        c.SelectedIndex = Math.Max(0, Array.IndexOf(values, current));
        c.SelectionChanged += (_, _) => { if (c.SelectedItem is ComboBoxItem { Tag: T v }) onChange(v); };
        return c;
    }

    static CheckBox Check(string text, bool value, Action<bool> onChange)
    {
        var c = new CheckBox { Content = text, IsChecked = value, FontSize = 14 };
        c.Checked += (_, _) => onChange(true);
        c.Unchecked += (_, _) => onChange(false);
        return c;
    }

    static TextBlock Value(string text) => new() { Text = text, FontSize = 14, Foreground = SystemColors.GrayTextBrush, TextTrimming = TextTrimming.CharacterEllipsis };

    static TextBlock Note(string text) => new() { Text = text, FontSize = 12, TextWrapping = TextWrapping.Wrap, Foreground = SystemColors.GrayTextBrush };

    static UIElement Warning(string title, string body) => new StackPanel
    {
        Children =
        {
            new TextBlock { Text = "\u26A0  " + title, FontSize = 14, Foreground = Pal.Orange, FontWeight = FontWeights.SemiBold },
            new TextBlock { Text = body, FontSize = 12, TextWrapping = TextWrapping.Wrap, Foreground = SystemColors.GrayTextBrush },
        },
    };

    static Button Btn(string text, Action onClick)
    {
        var b = new Button { Content = text, HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(14, 5, 14, 5) };
        b.Click += (_, _) => onClick();
        return b;
    }

    static Button SmallBtn(string text, Action onClick)
    {
        var b = Btn(text, onClick);
        b.Margin = new Thickness(6, 0, 0, 0);
        b.Padding = new Thickness(10, 3, 10, 3);
        return b;
    }
}
