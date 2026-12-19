using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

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
        Title = "NotchHub Settings";
        Width = 560; Height = 760;
        MinWidth = 480; MinHeight = 400;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        UpdateIcon();
        Content = new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Build();
        Activated += (_, _) => Build();   // picks up changes made in the panel or in Windows Settings
    }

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
        page.Children.Clear();

        // Appearance
        Section("Appearance",
            Row("Theme", Combo(Enum.GetValues<AppTheme>(), S.Theme, t => t == AppTheme.System ? "Match Windows" : t.ToString(), v => { S.Theme = v; S.Save(); })),
            Row("Temperature", Combo(Enum.GetValues<TempUnit>(), S.TempUnit, t => t == TempUnit.Celsius ? "°C" : "°F", v => { S.TempUnit = v; S.Save(); })));

        // Prayer times
        var loc = LocationService.Shared;
        var prayerRows = new System.Collections.Generic.List<UIElement>
        {
            Row("Calculation method", Combo(Enum.GetValues<CalcMethod>(), S.Method, m => m.Title(), v => { S.Method = v; S.Save(); })),
            Row("Asr", Combo(new[] { false, true }, S.HanafiAsr, h => h ? "Hanafi" : "Standard (Shafi, Maliki, Hanbali)", v => { S.HanafiAsr = v; S.Save(); })),
            Row("Location", Combo(new[] { false, true }, S.UseManualLocation, m => m ? "Choose a city" : "Automatic", v => { S.UseManualLocation = v; S.Save(); Rebuild(); })),
        };
        if (S.UseManualLocation)
        {
            var box = new TextBox { Text = "", MinWidth = 220, VerticalContentAlignment = VerticalAlignment.Center };
            var message = Note("");
            var find = new Button { Content = "Find", Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(14, 4, 14, 4) };
            async void Find()
            {
                var q = box.Text.Trim();
                if (q.Length == 0) return;
                message.Text = "Searching…";
                var r = await LocationService.FindCityAsync(q);
                if (r == null) { message.Text = "City not found. Try \"City, Country\"."; return; }
                S.ManualLatitude = r.Latitude; S.ManualLongitude = r.Longitude; S.ManualCity = r.Name; S.Save();
                message.Text = $"Found: {r.Name} ({r.Latitude:0.0000}, {r.Longitude:0.0000})";
            }
            find.Click += (_, _) => Find();
            box.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) Find(); };
            var search = new DockPanel();
            DockPanel.SetDock(find, Dock.Right);
            search.Children.Add(find);
            search.Children.Add(box);
            prayerRows.Add(Row("City, country", search));
            if (S.ManualCity.Length > 0) prayerRows.Add(Row("Selected", Value(S.ManualCity)));
            prayerRows.Add(message);
            prayerRows.Add(Note("City search uses the free Open-Meteo service; only the city name you type is sent."));
        }
        else
        {
            prayerRows.Add(Row("Current", Value(loc.Latitude is double la && loc.Longitude is double lo ? $"{la:0.00}, {lo:0.00}" : "Unknown")));
            if (loc.Status.Length > 0) prayerRows.Add(Note(loc.Status));
            prayerRows.Add(loc.Denied
                ? Btn("Open Location Settings", LocationService.OpenPrivacySettings)
                : Btn("Refresh location", () => { loc.Start(true); }));
        }
        Section("Prayer Times", prayerRows.ToArray());

        // Hijri date
        var h = new HijriDate(DateTime.Now, S.HijriOffset);
        Section("Hijri Date",
            Row("Adjust by", Combo(new[] { -2, -1, 0, 1, 2 }, S.HijriOffset, d => d == 0 ? "No change" : $"{(d > 0 ? "+" : "")}{d} day{(Math.Abs(d) == 1 ? "" : "s")}",
                                   v => { S.HijriOffset = v; S.Save(); Rebuild(); })),
            Row("Today", Value($"{h.English}  ·  {h.Arabic}")),
            Note("Based on the Umm al-Qura calendar. Adjust it if your country's moon sighting differs."));

        // Prayer alerts
        var alerts = new System.Collections.Generic.List<UIElement>
        {
            Check("Prayer alerts — turn off to silence every Athan and reminder", S.RemindersEnabled, v => { S.RemindersEnabled = v; S.Save(); Rebuild(); }),
        };
        if (S.RemindersEnabled)
        {
            foreach (var p in Enum.GetValues<Prayer>())
            {
                var prayer = p;
                alerts.Add(Row($"{p.Name()}   {p.Arabic()}", Combo(AlertModes.Choices(p), S.AlertModeFor(p), m => m.ToString(),
                                                                    v => { S.PrayerAlerts[prayer] = v; S.Save(); })));
            }
            alerts.Add(Note("Athan plays the call to prayer. Notify shows a notification with a sound. Sunrise has no Athan; Notify tells you Fajr time has ended."));
            alerts.Add(Row("Remind me before", Combo(new[] { 0, 5, 10, 15, 20, 30 }, S.ReminderMinutes, m => m == 0 ? "Off" : $"{m} minutes",
                                                     v => { S.ReminderMinutes = v; S.Save(); })));
            if (!PrayerReminder.NotificationsAllowed)
            {
                alerts.Add(Warning("Notifications are turned off for NotchHub.",
                                   "The Athan still plays. Reminders open the panel and show there instead."));
                alerts.Add(Btn("Open Notification Settings", PrayerReminder.OpenNotificationSettings));
            }
        }
        Section("Prayer Alerts", alerts.ToArray());

        // Athan voice
        var player = AthanPlayer.Shared;
        var volume = new Slider { Minimum = 0.1, Maximum = 1, Value = S.AthanVolume, Width = 220 };
        volume.ValueChanged += (_, e) => { S.AthanVolume = e.NewValue; player.SetVolume(e.NewValue); S.Save(); };
        Section("Athan Voice",
            Row("Athan", Combo(Enum.GetValues<AthanVoice>(), S.AthanVoice, v => v.Title(), v => { S.AthanVoice = v; S.Save(); Rebuild(); })),
            AthanFileRow(false),
            AthanFileRow(true),
            Row("Volume", volume),
            Note("Recordings are kept in the Adhan folder."),
            Btn("Open folder", () => LocationService.OpenUri(AthanLibrary.Folder)));

        // Clipboard
        Section("Clipboard",
            Row("Keep the last", Combo(Enumerable.Range(1, 30).Select(i => i * 10).ToArray(), S.HistoryLimit, n => $"{n} items",
                                       v => { S.HistoryLimit = v; S.Save(); ClipboardStore.Shared.Trim(); })),
            Note("Pinned items are always kept. Copies that apps mark as private, like passwords, are ignored."),
            Btn("Clear history (keeps pinned)", ClipboardStore.Shared.ClearUnpinned));

        // General
        Section("General",
            Check("Start NotchHub when Windows starts", AppSettings.StartWithWindows, v => AppSettings.StartWithWindows = v),
            Note("Move the pointer to the top-center edge of the screen, or click the tray icon, to open the panel."),
            Btn("Quit NotchHub", () => Application.Current.Shutdown()));

        Dispatcher.BeginInvoke(() => (Content as ScrollViewer)?.ScrollToVerticalOffset(scroll));
    }

    UIElement AthanFileRow(bool fajr)
    {
        var voice = S.AthanVoice;
        var file = AthanLibrary.File(voice, fajr);
        var title = new TextBlock { Text = fajr ? $"{voice.Title()} · Fajr (optional)" : $"{voice.Title()} · {voice.Arabic()}", FontSize = 14 };
        var sub = new TextBlock
        {
            Text = file != null ? System.IO.Path.GetFileName(file) : fajr ? "Not set — the regular Athan is used" : "No recording yet",
            FontSize = 12, Foreground = file == null ? Pal.Orange : SystemColors.GrayTextBrush,
        };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (file != null)
        {
            var player = AthanPlayer.Shared;
            buttons.Children.Add(SmallBtn(player.IsPlaying ? "Stop" : "Preview", () =>
            {
                if (player.IsPlaying) player.Stop(); else player.Play(voice, fajr ? Prayer.Fajr : null);
                Rebuild();
            }));
            buttons.Children.Add(SmallBtn("Remove", () => { player.Stop(); AthanLibrary.Remove(voice, fajr); Rebuild(); }));
        }
        buttons.Children.Add(SmallBtn(file == null ? "Choose file…" : "Replace…", () =>
        {
            var dlg = new OpenFileDialog
            {
                Title = $"Choose the {voice.Title()} Athan recording{(fajr ? " for Fajr" : "")}",
                Filter = "Audio (*.mp3;*.m4a;*.aac;*.wav;*.wma)|*.mp3;*.m4a;*.aac;*.wav;*.wma",
            };
            if (dlg.ShowDialog(this) != true) return;
            try { AthanLibrary.Install(dlg.FileName, voice, fajr); }
            catch (Exception ex) { MessageBox.Show(this, $"Could not add this file: {ex.Message}", "NotchHub"); }
            Rebuild();
        }));
        var g = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
        DockPanel.SetDock(buttons, Dock.Right);
        g.Children.Add(buttons);
        g.Children.Add(new StackPanel { Children = { title, sub } });
        return g;
    }

    // --- building blocks ---

    void Section(string title, params UIElement[] rows)
    {
        page.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(2, 18, 0, 8) });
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
