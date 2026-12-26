using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace NotchHub;

// MARK: - System (CPU, RAM and Battery)

/// CPU, RAM and Battery in one card: three rings with their details, and the battery details as tiles below.
public sealed class SystemCard
{
    public ContentControl Root { get; } = new();

    public void Rebuild()
    {
        var m = SystemMonitor.Shared;
        var s = AppSettings.S;
        const double gb = 1024.0 * 1024 * 1024;
        double memPct = m.MemTotal > 0 ? 100.0 * m.MemUsed / m.MemTotal : 0;
        double used = m.MemUsed / gb, total = m.MemTotal / gb;

        var cpuTemp = Line(L("Temp {0}", m.CpuTemp is double ct ? s.FormatTemp(ct) : "—"), Pal.TempBrush(m.CpuTemp),
                           m.CpuTemp == null ? L("Windows shares the CPU temperature only on some PCs, and only with apps run as administrator.") : L("CPU temperature"));
        var cpu = Column(m.CpuUsage / 100, UsageBrush(m.CpuUsage, Pal.Blue), Percent(m.CpuUsage), L("CPU"),
                         Line(m.CpuName, null, m.CpuName), Line(L("{0} cores", m.Cores.ToString()), null, null), cpuTemp);
        var ram = Column(memPct / 100, UsageBrush(memPct, Pal.Prayer), Percent(memPct), L("RAM"),
                         Line(L("{0} of {1} GB", used.ToString("0.0", Lang.Culture), Math.Round(total).ToString()), null, null),
                         Line(L("{0} GB free", Math.Max(0, total - used).ToString("0.0", Lang.Culture)), null, null),
                         Line(L("Temp {0}", "—"), Pal.Text3, L("Windows does not share the memory temperature with apps.")));

        var columns = new UniformGrid { Rows = 1, Columns = m.HasBattery ? 3 : 2 };
        columns.Children.Add(cpu);
        columns.Children.Add(ram);
        var body = U.V(10, columns);
        if (!m.HasBattery)
        {
            body.Children.Add(U.V(2, U.T(L("This PC has no battery."), 10.5, Pal.Text2),
                                     U.T(L("Battery details appear on laptops and tablets."), 9.5, Pal.Text3)));
            Root.Content = U.Card(L("System"), "\u2699", body);
            return;
        }

        Brush color = m.IsCharging || m.OnPower ? Pal.Green : m.BatteryPercent <= 20 ? Pal.Red : m.BatteryPercent <= 40 ? Pal.Orange : Pal.Green;
        var pct = U.T($"{m.BatteryPercent}%", 14, Pal.Text, FontWeights.Bold, digits: true);
        pct.HorizontalAlignment = HorizontalAlignment.Center;
        UIElement center = m.IsCharging || m.OnPower ? U.V(-2, Centered(U.Sym("\u26A1", 9, Pal.Green)), pct) : pct;
        string state = m.IsCharging ? L("Charging")
            : m.OnPower ? (m.BatteryPercent >= 99 ? L("Fully charged") : L("Plugged in · not charging"))
            : L("On battery");
        string timeLine = m.MinutesRemaining is int mins
            ? (m.IsCharging ? L("{0} until full", U.Minutes(mins)) : L("{0} remaining", U.Minutes(mins)))
            : (m.OnPower && !m.IsCharging ? L("Power adapter connected") : L("Estimating time…"));
        columns.Children.Add(Column(m.BatteryPercent / 100.0, color, center, L("Battery"), Line(state, null, null), Line(timeLine, null, null)));

        string last = m.IsCharging ? L("Charging now") : m.OnPower ? L("Plugged in")
            : m.LastCharge is { } c ? $"{Ago(c.Date)} · {c.Percent}%" : "—";
        string capacity = m.CurrentMWh is int cur && m.FullChargeMWh is int full ? $"{cur / 1000.0:0.0} / {full / 1000.0:0.0} Wh" : "—";
        string sinceUnplugged = m.OnPower ? L("On power") : m.LastCharge is { } lc ? $"{Math.Max(0, lc.Percent - m.BatteryPercent)}%" : "—";
        Brush? health = m.HealthPercent switch { < 70 => Pal.Red, < 80 => Pal.Orange, not null => Pal.Green, _ => null };
        Brush? temp = m.BatteryTemp switch { >= 45 => Pal.Red, >= 38 => Pal.Orange, _ => null };

        var items = new[]
        {
            U.Tile(L("Last charged"), last),
            U.Tile(L("Charge"), capacity),
            U.Tile(L("Health"), m.HealthPercent is int h ? $"{h}%" : "—", health),
            U.Tile(L("Cycle count"), m.CycleCount?.ToString() ?? "—"),
            U.Tile(L("Temperature"), m.BatteryTemp is double bt ? s.FormatTemp(bt) : "—", temp),
            U.Tile(L("Since unplugged"), sinceUnplugged),
        };
        items[1].ToolTip = L("Charge left out of the full charge");
        items[4].ToolTip = m.BatteryTemp == null ? L("This PC does not share the battery temperature with apps.") : L("Battery temperature");
        items[5].ToolTip = L("How much of the battery has been used since it was last unplugged");
        var tiles = new Grid();
        for (int i = 0; i < 3; i++) tiles.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (int i = 0; i < 2; i++) tiles.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (int i = 0; i < items.Length; i++)
        {
            int col = i % 3;
            items[i].Margin = new Thickness(col == 0 ? 0 : 3, i >= 3 ? 6 : 0, col == 2 ? 0 : 3, 0);
            Grid.SetColumn(items[i], col);
            Grid.SetRow(items[i], i / 3);
            tiles.Children.Add(items[i]);
        }
        body.Children.Add(tiles.M(0, 10, 0, 0));
        Root.Content = U.Card(L("System"), "\u2699", body);
    }

    static Brush UsageBrush(double v, Brush normal) => v >= 90 ? Pal.Red : v >= 75 ? Pal.Orange : normal;

    static UIElement Percent(double v)
    {
        var center = U.V(-3, U.T($"{Math.Round(v)}%", 14, Pal.Text, FontWeights.Bold, digits: true), U.Upper(L("used"), 7));
        foreach (FrameworkElement e in center.Children) e.HorizontalAlignment = HorizontalAlignment.Center;
        return center;
    }

    static TextBlock Line(string text, Brush? brush, string? tip)
    {
        var t = U.T(text, 10, brush ?? Pal.Text2, brush == null ? FontWeights.Normal : FontWeights.Medium, digits: true);
        t.HorizontalAlignment = HorizontalAlignment.Center;
        t.TextAlignment = TextAlignment.Center;
        if (tip != null) t.ToolTip = tip;
        return t;
    }

    /// A ring with a title and a few lines of details under it
    static UIElement Column(double fraction, Brush color, UIElement center, string title, params TextBlock[] lines)
    {
        var ring = U.Ring(fraction, color, center);
        // Keep the gauge's own drawing unmirrored in right-to-left
        ring.FlowDirection = FlowDirection.LeftToRight;
        ring.HorizontalAlignment = HorizontalAlignment.Center;
        var head = U.T(title, 12, Pal.Text, FontWeights.SemiBold);
        head.HorizontalAlignment = HorizontalAlignment.Center;
        var stack = U.V(2, ring, head.M(0, 3, 0, 0));
        foreach (var l in lines) stack.Children.Add(l.M(0, 2, 0, 0));
        stack.Margin = new Thickness(2, 0, 2, 0);
        return stack;
    }

    static FrameworkElement Centered(FrameworkElement e) { e.HorizontalAlignment = HorizontalAlignment.Center; return e; }

    static string Ago(DateTime d)
    {
        var ago = DateTime.Now - d;
        if (ago.TotalMinutes < 1) return L("just now");
        if (ago.TotalHours < 1) return L("{0} ago", Lang.Min((int)ago.TotalMinutes));
        if (ago.TotalDays < 1) return L("{0} ago", Lang.HM((int)ago.TotalHours, ago.Minutes));
        int days = (int)ago.TotalDays;
        return L("{0} ago", Lang.IsArabic ? Lang.ArabicDays(days) : $"{days}d");
    }
}

// MARK: - Time & Date

/// The month shown and the day clicked, shared by the calendar and the prayer card.
public static class CalendarState
{
    public static int? MonthIndex;      // null: the month of today
    public static DateTime? Selected;   // null: today
    public static event Action? Changed;

    public static void BackToToday() { Selected = null; MonthIndex = null; Changed?.Invoke(); }
    public static void Notify() => Changed?.Invoke();
}

public sealed class TimeDateCard
{
    public ContentControl Root { get; } = new();
    TextBlock? clock, seconds;
    string key = "";

    public void Tick(DateTime now)
    {
        if (Key(now) != key) { Rebuild(now); return; }
        if (clock != null) clock.Text = now.ToString("t");
        if (seconds != null) seconds.Text = now.ToString("ss");
    }

    string Key(DateTime now) =>
        $"{now:yyyyMMdd}|{CalendarState.MonthIndex}|{CalendarState.Selected:yyyyMMdd}|{AppSettings.S.CalendarMode}|{AppSettings.S.HijriOffset}|{Pal.Dark}|{Lang.IsArabic}";

    public void Rebuild(DateTime now)
    {
        key = Key(now);
        var s = AppSettings.S;
        clock = U.T(now.ToString("t"), 22, Pal.Text, FontWeights.Bold, digits: true);
        clock.FontFamily = U.Display;
        seconds = U.T(now.ToString("ss"), 11, Pal.Text2, FontWeights.SemiBold, digits: true);
        seconds.VerticalAlignment = VerticalAlignment.Bottom;
        seconds.Margin = new Thickness(5, 0, 0, 4);
        var clockRow = U.Spread(U.H(0, clock, seconds), SystemSwitch());

        var body = U.V(5, clockRow, DateStrip(now), MonthHeader(now), MonthGrid(now));
        var offset = TimeZoneInfo.Local.GetUtcOffset(now);
        string gmt = $"GMT{(offset < TimeSpan.Zero ? "-" : "+")}{Math.Abs(offset.Hours)}" + (offset.Minutes != 0 ? $":{Math.Abs(offset.Minutes):00}" : "");
        Root.Content = U.Card(L("Time & Date"), "\U0001F4C5", body, U.T(gmt, 9.5, Pal.Text2, FontWeights.Medium));
    }

    /// Milady | Hijri
    UIElement SystemSwitch()
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var sys in Enum.GetValues<CalendarSystem>())
        {
            bool on = AppSettings.S.CalendarMode == sys;
            var label = U.T(sys == CalendarSystem.Gregorian ? L("Milady") : L("Hijri"), 9.5, on ? Pal.White : Pal.Text2, FontWeights.SemiBold);
            row.Children.Add(U.Button(label, () => SwitchTo(sys), sys == CalendarSystem.Gregorian ? L("Show the Gregorian (Milady) calendar") : L("Show the Hijri calendar"),
                                      on ? Pal.Prayer : Pal.Clear, on ? Pal.Prayer : Pal.RowHover, 10, new Thickness(7, 2, 7, 3)));
        }
        return new Border { Background = Pal.Row, CornerRadius = new CornerRadius(12), Padding = new Thickness(2), Child = row, VerticalAlignment = VerticalAlignment.Center };
    }

    static void SwitchTo(CalendarSystem sys)
    {
        var s = AppSettings.S;
        if (s.CalendarMode == sys) return;
        s.CalendarMode = sys;
        s.Save();
        // Keep the clicked day in view; otherwise go back to this month
        CalendarState.MonthIndex = CalendarState.Selected is DateTime d ? MonthModel.IndexOf(d, sys, s.HijriOffset) : null;
        CalendarState.Notify();
    }

    /// The full Milady and Hijri date of the clicked day (or today)
    UIElement DateStrip(DateTime now)
    {
        var day = CalendarState.Selected ?? now.Date;
        int diff = (day.Date - now.Date).Days;
        var h = new HijriDate(day, AppSettings.S.HijriOffset);
        UIElement right = diff == 0 ? U.T(L("Today"), 9.5, Pal.Prayer, FontWeights.SemiBold) : U.TodayButton(CalendarState.BackToToday, L("{0} — back to today", U.RelativeDays(diff)));
        var line1 = U.Spread(U.T(day.ToString($"dddd{Lang.Comma} d MMMM yyyy"), 11, Pal.Text, FontWeights.SemiBold), right);
        // The app language first, the other language on the far side
        Grid line2;
        if (Lang.IsArabic)
        {
            var english = U.T(h.English, 11, Pal.Prayer);
            english.FlowDirection = FlowDirection.LeftToRight;
            line2 = U.Spread(U.T(h.Local, 11, Pal.Prayer, FontWeights.SemiBold), english);
        }
        else
        {
            var arabic = U.T($"{HijriDate.WeekdayArabic(day)} {h.Arabic}", 11, Pal.Prayer);
            arabic.FlowDirection = FlowDirection.RightToLeft;
            line2 = U.Spread(U.T(h.English, 11, Pal.Prayer, FontWeights.SemiBold), arabic);
        }
        return new Border { Background = Pal.PrayerSoft, CornerRadius = new CornerRadius(7), Padding = new Thickness(7, 4, 7, 4), Child = U.V(1, line1, line2) };
    }

    UIElement MonthHeader(DateTime now)
    {
        var s = AppSettings.S;
        int todayIndex = MonthModel.IndexOf(now, s.CalendarMode, s.HijriOffset);
        var model = new MonthModel(CalendarState.MonthIndex ?? todayIndex, s.CalendarMode, s.HijriOffset);

        var title = U.T(model.Title + "  \u25BE", 12, Pal.Text, FontWeights.SemiBold);
        Border titleButton = null!;
        titleButton = U.Button(title, () => OpenMonthMenu(titleButton, model), L("Choose a month"), null, Pal.RowHover, 6, new Thickness(6, 0, 6, 1));
        titleButton.HorizontalAlignment = HorizontalAlignment.Center;
        var sub = U.T(model.Subtitle, 9, Pal.Prayer, FontWeights.SemiBold);
        sub.HorizontalAlignment = HorizontalAlignment.Center;
        var middle = U.V(0, titleButton, sub);

        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        // ‹ and › are mirrored characters, so in Arabic they point the other way on their own
        var prev = Arrow("\u2039", L("Previous month"), () => Go(model.Index - 1));
        var next = Arrow("\u203A", L("Next month"), () => Go(model.Index + 1));
        g.Children.Add(prev);
        Grid.SetColumn(middle, 1); g.Children.Add(middle);
        Grid.SetColumn(next, 2); g.Children.Add(next);
        return g;
    }

    static void Go(int index)
    {
        CalendarState.MonthIndex = MonthModel.Clamp(index, AppSettings.S.CalendarMode);
        CalendarState.Notify();
    }

    /// A round arrow that fills green under the pointer
    static Border Arrow(string glyph, string tip, Action onClick)
    {
        var t = U.T(glyph, 16, Pal.Prayer, FontWeights.Bold);
        t.HorizontalAlignment = HorizontalAlignment.Center;
        t.Margin = new Thickness(0, -3, 0, 0);
        var b = U.Button(t, onClick, tip, Pal.PrayerSoft, Pal.Prayer, 12);
        b.Width = 24; b.Height = 24;
        b.VerticalAlignment = VerticalAlignment.Center;
        b.MouseEnter += (_, _) => t.Foreground = Pal.White;
        b.MouseLeave += (_, _) => t.Foreground = Pal.Prayer;
        return b;
    }

    static void OpenMonthMenu(FrameworkElement target, MonthModel model)
    {
        var sys = AppSettings.S.CalendarMode;
        var names = sys == CalendarSystem.Gregorian ? Lang.Culture.DateTimeFormat.MonthNames.Take(12).ToArray() : HijriDate.MonthsLocal;
        var menu = new ContextMenu { PlacementTarget = target, Placement = PlacementMode.Bottom, FlowDirection = Lang.Direction };
        for (int m = 0; m < 12; m++)
        {
            int month = m;
            var item = new MenuItem { Header = names[m], IsCheckable = false, IsChecked = m + 1 == model.Month };
            item.Click += (_, _) => Go(model.Year * 12 + month);
            menu.Items.Add(item);
        }
        menu.Items.Add(new Separator());
        var prevYear = new MenuItem { Header = L("Previous year ({0})", model.Year - 1) };
        prevYear.Click += (_, _) => Go(model.Index - 12);
        var nextYear = new MenuItem { Header = L("Next year ({0})", model.Year + 1) };
        nextYear.Click += (_, _) => Go(model.Index + 12);
        var thisMonth = new MenuItem { Header = L("This month") };
        thisMonth.Click += (_, _) => { CalendarState.MonthIndex = null; CalendarState.Notify(); };
        menu.Items.Add(prevYear); menu.Items.Add(nextYear); menu.Items.Add(new Separator()); menu.Items.Add(thisMonth);
        PanelWindow.TrackMenu(menu);
        menu.IsOpen = true;
    }

    /// The month grid with the other calendar's day under each date
    UIElement MonthGrid(DateTime now)
    {
        var s = AppSettings.S;
        var sys = s.CalendarMode;
        int todayIndex = MonthModel.IndexOf(now, sys, s.HijriOffset);
        var model = new MonthModel(CalendarState.MonthIndex ?? todayIndex, sys, s.HijriOffset);
        var fmt = Lang.Culture.DateTimeFormat;
        int firstDay = (int)fmt.FirstDayOfWeek;
        int lead = ((int)model.Days[0].DayOfWeek - firstDay + 7) % 7;
        int rows = (lead + model.Days.Count + 6) / 7;
        double rowHeight = rows > 5 ? 18 : 21;

        var weekdays = new UniformGrid { Columns = 7 };
        for (int i = 0; i < 7; i++)
        {
            var w = U.T(Lang.WeekdayLetter((i + firstDay) % 7), 8.5, Pal.Text3, FontWeights.SemiBold);
            w.HorizontalAlignment = HorizontalAlignment.Center;
            weekdays.Children.Add(w);
        }

        var cells = new UniformGrid { Columns = 7, Rows = rows };
        for (int i = 0; i < lead; i++) cells.Children.Add(new Border());
        foreach (var day in model.Days) cells.Children.Add(Cell(day, now, sys, s.HijriOffset, rowHeight));
        for (int i = lead + model.Days.Count; i < rows * 7; i++) cells.Children.Add(new Border());
        cells.Height = rows * rowHeight;
        return U.V(2, weekdays, cells);
    }

    static UIElement Cell(DateTime day, DateTime now, CalendarSystem sys, int offset, double height)
    {
        bool isToday = day.Date == now.Date;
        bool isSelected = CalendarState.Selected is DateTime sel && sel.Date == day.Date;
        var h = new HijriDate(day, offset);
        bool friday = day.DayOfWeek == DayOfWeek.Friday;

        string main, small; bool smallIsMonth;
        if (sys == CalendarSystem.Gregorian)
        {
            main = day.Day.ToString(); smallIsMonth = h.Day == 1; small = smallIsMonth ? h.MonthShortLocal : h.Day.ToString();
        }
        else
        {
            main = h.Day.ToString(); smallIsMonth = day.Day == 1;
            small = smallIsMonth ? Lang.Culture.DateTimeFormat.GetAbbreviatedMonthName(day.Month) : day.Day.ToString();
        }

        var big = U.T(main, 10.5, isToday ? Pal.White : friday ? Pal.Prayer : Pal.Text, isToday || isSelected ? FontWeights.Bold : FontWeights.Medium, digits: true);
        big.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        big.LineHeight = 12;
        var little = U.T(small, 7.5, isToday ? Pal.White : smallIsMonth ? Pal.Prayer : Pal.Text2, smallIsMonth ? FontWeights.Bold : FontWeights.Normal, digits: true);
        little.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        little.LineHeight = 8.5;
        big.HorizontalAlignment = little.HorizontalAlignment = HorizontalAlignment.Center;
        var stack = U.V(0, big, little);
        stack.VerticalAlignment = VerticalAlignment.Center;
        // Green when all five prayers were ticked that day, orange when some were
        int prayed = day.Date <= now.Date ? SalahLog.Count(day) : 0;
        var content = new Grid();
        content.Children.Add(stack);
        if (prayed > 0)
            content.Children.Add(new System.Windows.Shapes.Ellipse
            {
                Width = 4.5, Height = 4.5, Fill = prayed == 5 ? Pal.Green : Pal.Orange,
                Stroke = isToday ? Pal.White : null, StrokeThickness = 0.8,
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 1.5, 1.5, 0),
            });
        string salah = prayed > 0 ? $"\n{L("Prayed {0} of 5", prayed.ToString())} · {prayed * 20}%" : "";

        var cell = U.Button(content, () =>
        {
            CalendarState.Selected = isSelected || isToday ? null : day.Date;
            CalendarState.Notify();
        }, $"{day:D}\n{h.BothLanguages}{salah}", isToday ? Pal.Prayer : Pal.Clear, isToday ? Pal.Prayer : Pal.RowHover, 5);
        cell.Height = height - 1;
        cell.Margin = new Thickness(1, 0, 1, 1);
        if (isSelected)
        {
            cell.BorderBrush = isToday ? Pal.White : Pal.Prayer;
            cell.BorderThickness = new Thickness(1.5);
        }
        return cell;
    }
}

// MARK: - Prayer times

public sealed class PrayerCard
{
    public ContentControl Root { get; } = new();
    TextBlock? countdown;
    string key = "";

    public void Tick(DateTime now)
    {
        var loc = LocationService.Resolved();
        var schedule = loc != null ? new PrayerSchedule(now, loc, AppSettings.S) : null;
        var k = Key(now, loc, schedule);
        if (k != key) { Rebuild(now, loc, schedule, k); return; }
        if (countdown != null && schedule != null)
            countdown.Text = L("{0} in {1}", schedule.Next.Name(), PrayerSchedule.Countdown(now, schedule.NextTime));
    }

    public void Rebuild(DateTime now) => Rebuild(now, LocationService.Resolved(), null, null);

    static string Key(DateTime now, ResolvedLocation? loc, PrayerSchedule? sc)
    {
        var s = AppSettings.S;
        var modes = string.Join(",", Enum.GetValues<Prayer>().Select(p => s.AlertModeFor(p)));
        var r = PrayerReminder.Shared;
        var shown = CalendarState.Selected ?? now.Date;
        var ticks = string.Concat(SalahLog.Prayers.Select(p => SalahLog.IsDone(p, shown) ? "1" : "0"));
        return $"{now:yyyyMMdd}|{loc}|{sc?.Next}|{sc?.NextTime:HHmm}|{CalendarState.Selected:yyyyMMdd}|{ticks}|{modes}|{s.RemindersEnabled}|{s.AthanVoice}|" +
               $"{s.Method}|{s.HanafiAsr}|{s.HijriOffset}|{r.Banner?.Title}|{AthanPlayer.Shared.IsPlaying}|{LocationService.Shared.Status}|{Pal.Dark}|{Lang.IsArabic}";
    }

    void Rebuild(DateTime now, ResolvedLocation? loc, PrayerSchedule? schedule, string? k)
    {
        var s = AppSettings.S;
        schedule ??= loc != null ? new PrayerSchedule(now, loc, s) : null;
        key = k ?? Key(now, loc, schedule);
        countdown = null;

        UIElement? trailing = null;
        if (loc != null)
        {
            var name = U.T(loc.Name, 9.5, Pal.Text2, FontWeights.Medium);
            name.MaxWidth = 140;
            trailing = U.H(3, U.Sym("\U0001F4CD", 8.5, Pal.Text2), name);
        }

        var body = new StackPanel();
        if (loc == null || schedule == null)
        {
            var loc2 = LocationService.Shared;
            var msg = U.T(loc2.Status.Length > 0 ? L(loc2.Status) : L("Waiting for your location…"), 11, Pal.Text2);
            msg.TextWrapping = TextWrapping.Wrap;
            body.Children.Add(msg);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            if (loc2.Denied) buttons.Children.Add(Pill(L("Open Location Settings"), LocationService.OpenPrivacySettings).M(0, 0, 6, 0));
            buttons.Children.Add(Pill(L("Choose a city…"), () => SettingsWindow.ShowWindow()));
            body.Children.Add(buttons);
            Root.Content = U.Card(L("Prayer Times"), "\u262A", body, trailing);
            return;
        }

        // A day clicked in the calendar shows that day's times
        DateTime? otherDay = CalendarState.Selected is DateTime sel && sel.Date != now.Date ? sel.Date : null;
        var times = otherDay is DateTime od ? PrayerCalculator.Times(od, loc.Latitude, loc.Longitude, s.Method, s.HanafiAsr) : schedule.Today;

        UIElement top;
        if (PrayerReminder.Shared.Banner is { } b && b.Until > now) top = Banner(b);
        else if (otherDay is DateTime day) top = OtherDayLine(day, now);
        else top = StatusLine(schedule, now);
        if (top is FrameworkElement fe) fe.Margin = new Thickness(0, 0, 0, 6);
        body.Children.Add(top);

        // Salah progress of the day shown (today or a past day); none for days ahead
        var shown = otherDay ?? now.Date;
        bool notAhead = shown.Date <= now.Date;
        if (notAhead) body.Children.Add(Progress(SalahLog.Count(shown), otherDay == null));

        foreach (var p in Enum.GetValues<Prayer>())
        {
            bool isNext = otherDay == null && p == schedule.Next && schedule.NextTime.Date == now.Date;
            bool isPast = otherDay == null && times.TryGetValue(p, out var tp) && tp < now;
            DateTime? time = times.TryGetValue(p, out var t) ? t : null;
            UIElement? check = notAhead && SalahLog.Prayers.Contains(p)
                ? Check(p, shown, SalahLog.IsDone(p, shown), SalahLog.CanTick(p, shown, time, now)) : null;
            body.Children.Add(Row(p, time, isNext, isPast, check));
        }
        Root.Content = U.Card(L("Prayer Times"), "\u262A", body, trailing);
    }

    UIElement StatusLine(PrayerSchedule schedule, DateTime now)
    {
        var s = AppSettings.S;
        var athan = AthanPlayer.Shared;
        if (athan.IsPlaying)
        {
            var left = U.H(5, U.Sym("\U0001F50A", 10.5, Pal.Prayer),
                           U.T(L("Athan {0}", s.AthanVoice.Title()) + (athan.Prayer is Prayer ap ? $" · {ap.Name()}" : ""), 10.5, Pal.Prayer, FontWeights.SemiBold));
            var stop = U.Button(U.H(3, U.T("\u25A0", 9, Pal.White), U.T(L("Stop"), 9.5, Pal.White, FontWeights.Bold)), () => athan.Stop(),
                                L("Stop the Athan"), Pal.Prayer, Pal.PrayerHover, 10, new Thickness(8, 2, 8, 3));
            return U.Spread(left, stop);
        }
        countdown = U.T(L("{0} in {1}", schedule.Next.Name(), PrayerSchedule.Countdown(now, schedule.NextTime)), 10.5, Pal.Prayer, FontWeights.SemiBold, digits: true);
        UIElement right;
        if (s.RemindersEnabled)
        {
            var mode = s.AlertModeFor(schedule.Next);
            right = U.H(3, U.Sym(mode.Glyph(), 9, Pal.Text2),
                        U.T(mode == AlertMode.Athan ? s.AthanVoice.Title() : mode.Title(), 9.5, Pal.Text2));
            ((FrameworkElement)right).ToolTip = L("What happens at {0} — change it with the icons below or in Settings", schedule.Next.Name());
        }
        else
        {
            right = U.Button(U.H(3, U.Sym(AlertMode.Off.Glyph(), 9, Pal.Text2), U.T(L("Alerts off"), 9.5, Pal.Text2, FontWeights.Medium)),
                             () => { s.RemindersEnabled = true; s.Save(); }, L("Every Athan and reminder is off — click to turn them back on"),
                             null, Pal.RowHover, 6, new Thickness(4, 1, 4, 1));
        }
        return U.Spread(countdown, right);
    }

    /// "Thu, 18 Feb · 1 Ramadan / In 61 days" with a button back to today
    UIElement OtherDayLine(DateTime day, DateTime now)
    {
        var h = new HijriDate(day, AppSettings.S.HijriOffset);
        var left = U.H(5, U.Sym("\U0001F4C5", 10, Pal.Prayer),
                       U.V(0, U.T($"{day.ToString($"ddd{Lang.Comma} d MMM")} · {h.Day} {h.MonthLocal}", 10.5, Pal.Prayer, FontWeights.SemiBold),
                              U.T(U.RelativeDays((day.Date - now.Date).Days), 9, Pal.Text2)));
        var today = U.TodayButton(CalendarState.BackToToday);
        today.VerticalAlignment = VerticalAlignment.Center;
        return U.Spread(left, today);
    }

    static UIElement Banner(ReminderBanner b)
    {
        var texts = U.V(0, U.T(b.Title, 11, Pal.White, FontWeights.SemiBold), U.T(b.Body, 10, Pal.White));
        var close = U.Button(U.T("\u2715", 10, Pal.White, FontWeights.Bold), PrayerReminder.Shared.DismissBanner, L("Dismiss"),
                             null, Pal.PrayerHover, 8, new Thickness(4, 1, 4, 2));
        close.VerticalAlignment = VerticalAlignment.Center;
        return new Border
        {
            Background = Pal.Prayer, CornerRadius = new CornerRadius(8), Padding = new Thickness(8, 3, 6, 4),
            Child = U.Spread(U.H(6, U.Sym("\U0001F514", 11, Pal.White), texts), close),
        };
    }

    /// "✓ Prayed 3 of 5 ━━━━━━── 60%"
    static UIElement Progress(int count, bool isToday)
    {
        int percent = count * 20;
        var color = count == 5 ? Pal.Green : Pal.Prayer;
        var label = U.H(6, U.Sym(count == 5 ? "\u2714" : "\u2713", 10, color),
                        U.T(L("Prayed {0} of 5", count.ToString()), 10, Pal.Text, FontWeights.SemiBold));
        double f = percent / 100.0;
        var bar = new Grid { Height = 5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 6, 0) };
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, f), GridUnitType.Star) });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, 1 - f), GridUnitType.Star) });
        var track = new Border { Background = Pal.Track, CornerRadius = new CornerRadius(2.5) };
        Grid.SetColumnSpan(track, 2);
        bar.Children.Add(track);
        if (percent > 0) bar.Children.Add(new Border { Background = color, CornerRadius = new CornerRadius(2.5) });
        var pct = U.T($"{percent}%", 10, color, FontWeights.Bold, digits: true);
        pct.MinWidth = 30;
        pct.TextAlignment = TextAlignment.Right;

        var g = new Grid();
        foreach (var w in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto })
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = w });
        Grid.SetColumn(bar, 1);
        Grid.SetColumn(pct, 2);
        g.Children.Add(label); g.Children.Add(bar); g.Children.Add(pct);
        return new Border
        {
            Child = g, Background = Pal.Row, CornerRadius = new CornerRadius(7), Padding = new Thickness(7, 3, 7, 4),
            Margin = new Thickness(0, 0, 0, 3),
            ToolTip = isToday ? L("Your Salah today: {0}%", percent.ToString()) : L("Your Salah that day: {0}%", percent.ToString()),
        };
    }

    /// A round checkbox: ticked when the prayer was prayed
    static UIElement Check(Prayer p, DateTime day, bool done, bool enabled)
    {
        var mark = U.T(done ? "\u2713" : "", 9.5, Pal.White, FontWeights.Bold);
        mark.HorizontalAlignment = HorizontalAlignment.Center;
        mark.Margin = new Thickness(0, -1, 0, 0);
        var box = new Border
        {
            Width = 15, Height = 15, CornerRadius = new CornerRadius(7.5), BorderThickness = new Thickness(1.4),
            BorderBrush = done ? Pal.Green : enabled ? Pal.Text2 : Pal.Text3, Background = done ? Pal.Green : Pal.Clear,
            Child = mark, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
            Opacity = enabled || done ? 1 : 0.6,
        };
        if (!enabled)
        {
            box.ToolTip = L("You can tick {0} once its time comes", p.Name());
            return box;
        }
        box.Cursor = System.Windows.Input.Cursors.Hand;
        box.ToolTip = done ? L("{0} prayed — click to undo", p.Name()) : L("Tick when you have prayed {0}", p.Name());
        var soft = Pal.A(Pal.GreenC, 40);
        box.MouseEnter += (_, _) => { if (!done) box.Background = soft; };
        box.MouseLeave += (_, _) => { if (!done) box.Background = Pal.Clear; };
        box.MouseLeftButtonDown += (_, e) => e.Handled = true;
        box.MouseLeftButtonUp += (_, e) => { e.Handled = true; SalahLog.Toggle(p, day); };
        return box;
    }

    static UIElement Row(Prayer p, DateTime? time, bool isNext, bool isPast, UIElement? check)
    {
        var s = AppSettings.S;
        var g = new Grid();
        foreach (var w in new[] { new GridLength(20), GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto, GridLength.Auto, new GridLength(22) })
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = w });
        double dim = isPast && !isNext ? 0.5 : 1;
        var glyph = U.Sym(p.Glyph(), 10.5, isNext ? Pal.Prayer : Pal.Text2);
        var name = U.T(p.Name(), 12, Pal.Text, isNext ? FontWeights.SemiBold : FontWeights.Normal);
        // In Arabic the name already is the Arabic one
        var names = Lang.IsArabic ? U.H(0, name) : U.H(0, name, U.T(p.Arabic(), 11, Pal.Text2).M(7, 0, 0, 0));
        Grid.SetColumn(names, 1);
        g.Children.Add(glyph);
        g.Children.Add(names);
        if (s.RemindersEnabled)
        {
            var mode = s.AlertModeFor(p);
            var bell = U.Button(U.Sym(mode.Glyph(), 9.5, mode == AlertMode.Off ? Pal.Text3 : Pal.Prayer), () => s.CycleAlertMode(p),
                                L("{0}: {1} — click to change", p.Name(), mode.Title()), null, Pal.RowHover, 5, new Thickness(3, 0, 3, 1));
            bell.Margin = new Thickness(0, 0, 8, 0);
            Grid.SetColumn(bell, 3);
            g.Children.Add(bell);
        }
        var t = U.T(time?.ToString("t") ?? "—", 12, Pal.Text, isNext ? FontWeights.SemiBold : FontWeights.Medium, digits: true);
        t.MinWidth = 58;
        t.TextAlignment = TextAlignment.Right;
        Grid.SetColumn(t, 4);
        g.Children.Add(t);
        // Past prayers are dimmed; the checkbox stays clear
        foreach (UIElement child in g.Children) child.Opacity = dim;
        if (check != null)
        {
            Grid.SetColumn(check, 5);
            if (check is FrameworkElement cf) cf.Margin = new Thickness(6, 0, 0, 0);
            g.Children.Add(check);
        }
        return new Border
        {
            Child = g, Padding = new Thickness(7, 3, 5, 3), CornerRadius = new CornerRadius(7),
            Background = isNext ? Pal.PrayerSoft : Pal.Clear, Margin = new Thickness(0, 0, 0, 1),
        };
    }

    public static Border Pill(string text, Action onClick) =>
        U.Button(U.T(text, 10.5, Pal.Text, FontWeights.Medium), onClick, null, Pal.Row, Pal.RowHover, 6, new Thickness(8, 3, 8, 4));
}

// MARK: - Now Playing

public sealed class NowPlayingCard
{
    public ContentControl Root { get; } = new();
    static readonly FontFamily Icons = new("Segoe Fluent Icons, Segoe MDL2 Assets");
    /// The player shown big at the top, and what it plays (for its timeline)
    Player? top;
    NowPlayingInfo? info;
    TextBlock? elapsed;
    Grid? bar;
    Border? fill;
    System.Windows.Shapes.Ellipse? knob;
    double? dragging;
    bool hovering, pending;

    public void Rebuild()
    {
        // Keep the timeline still while it is being dragged; show the new state afterwards
        if (dragging != null) { pending = true; return; }
        pending = false;
        hovering = false;
        var players = NowPlaying.Shared.Players;
        top = players.Count > 0 ? players[0] : null;
        // Only a browser's player has a live timeline
        info = top is { Controllable: true } ? top.Info : null;
        elapsed = null; bar = null; fill = null; knob = null;
        UIElement content = top == null ? Nothing() : players.Count == 1 ? Top(top, false) : List(players);
        Root.Content = U.Card(L("Now Playing"), "\u25B6", content);
    }

    public void Tick(DateTime now)
    {
        if (info is not { } i || dragging != null) return;
        double pos = i.Position(now);
        if (elapsed != null) elapsed.Text = Time(pos);
        if (i.Duration > 0) SetFraction(pos / i.Duration);
    }

    static string Time(double s)
    {
        int t = (int)Math.Floor(s);
        return t >= 3600 ? $"{t / 3600}:{t / 60 % 60:00}:{t % 60:00}" : $"{t / 60}:{t % 60:00}";
    }

    UIElement Nothing()
    {
        var np = NowPlaying.Shared;
        var icon = U.Sym(np.Available ? "\u266B" : "\u26A0", 26, Pal.Text3);
        var title = U.T(np.Available ? L("Nothing playing") : L("Now Playing isn't available on this PC"), 11.5, Pal.Text2, FontWeights.SemiBold);
        title.TextWrapping = TextWrapping.Wrap;
        title.TextAlignment = TextAlignment.Center;
        var stack = U.V(6, icon, title);
        if (np.Available)
        {
            var hint = U.T(L("Play a video or music in any app or browser"), 10, Pal.Text3);
            hint.TextWrapping = TextWrapping.Wrap;
            hint.TextAlignment = TextAlignment.Center;
            stack.Children.Add(hint.M(0, 6, 0, 0));
        }
        foreach (FrameworkElement e in stack.Children) e.HorizontalAlignment = HorizontalAlignment.Center;
        stack.VerticalAlignment = VerticalAlignment.Center;
        return stack;
    }

    /// Several players: the first one big, up to two more as small rows, and how many more there are
    UIElement List(IReadOnlyList<Player> players)
    {
        var stack = new StackPanel();
        stack.Children.Add(Top(players[0], true));
        stack.Children.Add(new Border { Height = 1, Background = Pal.CardStroke, Margin = new Thickness(0, 8, 0, 4) });
        foreach (var p in players.Skip(1).Take(2)) stack.Children.Add(Row(p));
        if (players.Count > 3)
        {
            var more = U.T(L("+{0} more", players.Count - 3), 9.5, Pal.Text3, FontWeights.Medium).M(2, 2, 0, 0);
            more.ToolTip = string.Join("\n", players.Skip(3).Select(p => p.App));
            stack.Children.Add(more);
        }
        return stack;
    }

    /// A browser big with Play / Pause and its timeline; any other app with what it plays and an Open button
    UIElement Top(Player p, bool compact) => p.Controllable && p.Info is { } i ? Playing(p, i, compact) : AppInfo(p, compact);

    /// "Playing" or "Paused" for an app NotchHub does not control
    static string State(Player p) => p.Info == null ? L("Playing sound") : p.Playing ? L("Playing") : L("Paused");

    /// One small row: the app, what it plays, and Play / Pause for a browser or Open for any other app
    UIElement Row(Player p)
    {
        var g = new Grid { Margin = new Thickness(0, 2, 0, 2) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.Children.Add(AppIcon(p, 16));
        string sub = p.Controllable && p.Info != null ? p.Info.Title
                   : p.Info != null && p.Info.Title != L("Untitled") ? $"{p.Info.Title} · {State(p)}" : State(p);
        var text = U.V(0, U.T(p.App, 10.5, Pal.Text, FontWeights.Medium), U.T(sub, 9.5, Pal.Text2));
        text.ToolTip = p.Info is { } i ? (i.Artist.Length > 0 ? $"{i.Title}\n{i.Artist}" : i.Title) : p.App;
        text.Margin = new Thickness(0, 0, 6, 0);
        Grid.SetColumn(text, 1);
        g.Children.Add(text);
        var button = p.Controllable ? PlayButton(p, 24) : OpenButton(p, 24);
        button.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(button, 2);
        g.Children.Add(button);
        return g;
    }

    /// The app's icon when Windows has one for it, else a music note
    static FrameworkElement AppIcon(Player p, double size)
    {
        if (IconOf(p.ExePath) is { } img)
            return new Image { Source = img, Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left };
        var t = U.Sym("\u266B", size * 0.75, Pal.Prayer);
        t.HorizontalAlignment = HorizontalAlignment.Left;
        return t;
    }

    static readonly System.Collections.Generic.Dictionary<string, ImageSource?> icons = new(StringComparer.OrdinalIgnoreCase);

    static ImageSource? IconOf(string? path)
    {
        if (path == null) return null;
        if (icons.TryGetValue(path, out var img)) return img;
        try
        {
            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            if (icon != null)
            {
                var b = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty,
                            System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                b.Freeze();
                img = b;
            }
        }
        catch { }
        icons[path] = img;
        return img;
    }

    FrameworkElement AppLine(Player p)
    {
        var line = U.H(5, U.T(p.App, 10, Pal.Text2, FontWeights.Medium));
        if (IconOf(p.ExePath) != null) line.Children.Insert(0, AppIcon(p, 16).M(0, 0, 5, 0));
        return line;
    }

    Border PlayButton(Player p, double size)
    {
        bool playing = p.Playing;
        var glyph = new TextBlock
        {
            Text = playing ? "\uE769" : "\uE768", FontFamily = Icons, FontSize = Math.Round(size * 0.39), Foreground = Pal.White,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(playing ? 0 : size / 22, 0, 0, 0),
        };
        string tip = playing ? L("Pause") : L("Play");
        var button = U.Button(glyph, () => NowPlaying.Shared.PlayPause(p), tip, Pal.Prayer, Pal.PrayerHover, size / 2);
        button.Width = button.Height = size;
        if (p.Info is { CanPlayPause: false }) { button.IsEnabled = false; button.Opacity = 0.4; button.IsHitTestVisible = false; }
        return button;
    }

    static Border OpenButton(Player p, double size)
    {
        var glyph = new TextBlock
        {
            Text = "\uE8A7", FontFamily = Icons, FontSize = Math.Round(size * 0.42), Foreground = Pal.Text,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        };
        var button = U.Button(glyph, () => NowPlaying.Shared.Open(p), L("Open {0}", p.App), Pal.Row, Pal.RowHover, size / 2);
        button.Width = button.Height = size;
        return button;
    }

    UIElement Playing(Player p, NowPlayingInfo i, bool compact)
    {
        var g = new Grid();
        foreach (var h in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto, GridLength.Auto })
            g.RowDefinitions.Add(new RowDefinition { Height = h });

        var head = new StackPanel();
        if (p.App.Length > 0) head.Children.Add(AppLine(p).M(0, 0, 0, compact ? 4 : 6));
        var title = U.T(i.Title, 13, Pal.Text, FontWeights.SemiBold);
        title.TextWrapping = TextWrapping.Wrap;
        title.MaxHeight = compact ? 36 : 54;   // two or three lines
        title.ToolTip = i.Title;
        head.Children.Add(title);
        if (i.Artist.Length > 0) head.Children.Add(U.T(i.Artist, 11, Pal.Text2).M(0, 2, 0, 0));
        g.Children.Add(head);

        UIElement timeline = i.Duration > 0 ? Timeline(p, i) : Live(i);
        if (compact)
        {
            // The button beside the timeline, to leave room for the other players below
            var row = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var button = PlayButton(p, 34);
            button.Margin = new Thickness(0, 0, 10, 0);
            row.Children.Add(button);
            if (timeline is FrameworkElement tf) tf.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(timeline, 1);
            row.Children.Add(timeline);
            Grid.SetRow(row, 2);
            g.Children.Add(row);
            return g;
        }

        var big = PlayButton(p, 44);
        big.HorizontalAlignment = HorizontalAlignment.Center;
        big.Margin = new Thickness(0, 6, 0, 8);
        Grid.SetRow(big, 2);
        g.Children.Add(big);
        Grid.SetRow(timeline, 3);
        g.Children.Add(timeline);
        return g;
    }

    /// An app that is not a browser: what it plays (when it shares that) and an Open button
    UIElement AppInfo(Player p, bool compact)
    {
        var g = new Grid();
        foreach (var h in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto })
            g.RowDefinitions.Add(new RowDefinition { Height = h });

        var head = new StackPanel();
        if (p.App.Length > 0) head.Children.Add(AppLine(p).M(0, 0, 0, compact ? 4 : 6));
        if (p.Info is { } i && i.Title != L("Untitled"))
        {
            var title = U.T(i.Title, 13, Pal.Text, FontWeights.SemiBold);
            title.TextWrapping = TextWrapping.Wrap;
            title.MaxHeight = compact ? 36 : 54;   // two or three lines
            title.ToolTip = i.Title;
            head.Children.Add(title);
            if (i.Artist.Length > 0) head.Children.Add(U.T(i.Artist, 11, Pal.Text2).M(0, 2, 0, 0));
        }
        var state = U.T(State(p), 11.5, Pal.Text2, FontWeights.SemiBold);
        var speaker = new TextBlock { Text = "\uE767", FontFamily = Icons, FontSize = 12, Foreground = Pal.Prayer, VerticalAlignment = VerticalAlignment.Center };
        head.Children.Add((p.Playing ? U.H(6, speaker, state) : (FrameworkElement)state).M(0, 4, 0, 0));
        if (!compact)
        {
            var note = U.T(L("Play and pause it in {0}; NotchHub controls browsers only.", p.App), 10, Pal.Text3);
            note.TextWrapping = TextWrapping.Wrap;
            head.Children.Add(note.M(0, 4, 0, 0));
        }
        g.Children.Add(head);

        var open = TextPill(L("Open {0}", p.App), () => NowPlaying.Shared.Open(p));
        open.HorizontalAlignment = compact ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        open.Margin = new Thickness(0, compact ? 6 : 0, 0, 0);
        Grid.SetRow(open, 2);
        g.Children.Add(open);
        return g;
    }

    static Border TextPill(string text, Action onClick) =>
        U.Button(U.T(text, 10.5, Pal.Text, FontWeights.Medium), onClick, null, Pal.Row, Pal.RowHover, 6, new Thickness(8, 3, 8, 4));

    UIElement Live(NowPlayingInfo i)
    {
        var dot = new System.Windows.Shapes.Ellipse { Width = 6, Height = 6, Fill = Pal.Red, VerticalAlignment = VerticalAlignment.Center };
        elapsed = U.T(Time(i.Position(DateTime.Now)), 9.5, Pal.Text2, FontWeights.Medium, digits: true);
        elapsed.TextAlignment = TextAlignment.Left;   // the timeline runs left to right in every language
        var row = U.Spread(U.H(4, dot, U.T(L("Live"), 10, Pal.Text2, FontWeights.SemiBold)), elapsed);
        row.FlowDirection = FlowDirection.LeftToRight;
        return row;
    }

    /// A timeline you can click or drag to jump to any point, like a video player's
    UIElement Timeline(Player p, NowPlayingInfo i)
    {
        double pos = i.Position(DateTime.Now);
        bar = new Grid { Height = 4, VerticalAlignment = VerticalAlignment.Center };
        bar.ColumnDefinitions.Add(new ColumnDefinition());
        bar.ColumnDefinitions.Add(new ColumnDefinition());
        var track = new Border { Background = Pal.Track, CornerRadius = new CornerRadius(3) };
        Grid.SetColumnSpan(track, 2);
        fill = new Border { Background = Pal.Prayer, CornerRadius = new CornerRadius(3) };
        knob = new System.Windows.Shapes.Ellipse
        {
            Width = 12, Height = 12, Fill = Pal.Prayer, Stroke = Pal.White, StrokeThickness = 1.5,
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, -4, -6, -4), Visibility = Visibility.Hidden,
        };
        bar.Children.Add(track); bar.Children.Add(fill); bar.Children.Add(knob);
        SetFraction(pos / i.Duration);

        var hit = new Grid { Height = 14, Background = Pal.Clear, Cursor = i.CanSeek ? System.Windows.Input.Cursors.Hand : null };
        hit.Children.Add(bar);
        hit.ToolTip = i.CanSeek ? L("Drag to move through the video or song") : L("This app doesn't allow jumping");
        if (i.CanSeek)
        {
            double F(System.Windows.Input.MouseEventArgs e) => hit.ActualWidth > 0 ? Math.Clamp(e.GetPosition(hit).X / hit.ActualWidth, 0, 1) : 0;
            hit.MouseEnter += (_, _) => { hovering = true; Highlight(); };
            hit.MouseLeave += (_, _) => { hovering = false; Highlight(); };
            hit.MouseLeftButtonDown += (_, e) =>
            {
                e.Handled = true;
                hit.CaptureMouse();
                Drag(F(e), i);
            };
            hit.MouseMove += (_, e) => { if (hit.IsMouseCaptured) Drag(F(e), i); };
            hit.MouseLeftButtonUp += (_, e) =>
            {
                if (!hit.IsMouseCaptured) return;
                e.Handled = true;
                double f = F(e);
                hit.ReleaseMouseCapture();
                dragging = null;
                Highlight();
                NowPlaying.Shared.Seek(p, f * i.Duration);
                if (pending) Rebuild();
            };
            hit.LostMouseCapture += (_, _) => { if (dragging != null) { dragging = null; Highlight(); if (pending) Rebuild(); } };
        }

        elapsed = U.T(Time(pos), 9.5, Pal.Text2, FontWeights.Medium, digits: true);
        elapsed.TextAlignment = TextAlignment.Left;   // the timeline runs left to right in every language
        var times = U.Spread(elapsed, U.T(Time(i.Duration), 9.5, Pal.Text2, FontWeights.Medium, digits: true));
        var stack = U.V(3, hit, times);
        // A timeline runs left to right in every language
        stack.FlowDirection = FlowDirection.LeftToRight;
        return stack;
    }

    void Drag(double f, NowPlayingInfo i)
    {
        dragging = f;
        SetFraction(f);
        if (elapsed != null) elapsed.Text = Time(f * i.Duration);
        Highlight();
    }

    void Highlight()
    {
        bool on = hovering || dragging != null;
        if (bar != null) bar.Height = on ? 6 : 4;
        if (knob != null) knob.Visibility = on ? Visibility.Visible : Visibility.Hidden;
    }

    void SetFraction(double f)
    {
        if (bar == null || fill == null) return;
        f = Math.Clamp(f, 0, 1);
        bar.ColumnDefinitions[0].Width = new GridLength(Math.Max(0.0001, f), GridUnitType.Star);
        bar.ColumnDefinitions[1].Width = new GridLength(Math.Max(0.0001, 1 - f), GridUnitType.Star);
        fill.Visibility = f > 0.002 ? Visibility.Visible : Visibility.Hidden;
    }
}

// MARK: - Clipboard

public sealed class ClipboardCard
{
    public ContentControl Root { get; } = new();
    Guid? copiedId;
    double scroll;
    Border? card;
    readonly DispatcherTimer refresh = new() { Interval = TimeSpan.FromSeconds(30) };

    public ClipboardCard()
    {
        refresh.Tick += (_, _) => Rebuild();
        refresh.Start();
        Root.AllowDrop = true;
        Root.DragEnter += (_, e) => { e.Effects = DragDropEffects.Copy; if (card != null) card.BorderBrush = Pal.Blue; };
        Root.DragOver += (_, e) => { e.Effects = DragDropEffects.Copy; e.Handled = true; };
        Root.DragLeave += (_, _) => { if (card != null) card.BorderBrush = Pal.CardStroke; };
        Root.Drop += (_, e) =>
        {
            if (card != null) card.BorderBrush = Pal.CardStroke;
            ClipboardStore.Shared.ImportDropped(e.Data);
        };
    }

    public void Rebuild()
    {
        var store = ClipboardStore.Shared;
        UIElement? trailing = null;
        if (store.Items.Count > 0)
        {
            var trash = U.Button(U.Sym("\U0001F5D1", 10, Pal.Text2), store.ClearUnpinned, L("Clear history (keeps pinned)"), null, Pal.RowHover, 5, new Thickness(3, 0, 3, 1));
            trailing = U.H(6, U.T(store.Items.Count.ToString(), 10, Pal.Text2, FontWeights.Medium, digits: true), trash);
        }

        UIElement body;
        if (store.Items.Count == 0)
        {
            var icon = U.Sym("\U0001F4CB", 22, Pal.Text3);
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            var text = U.T(L("Copy any text or image and it will be saved here.\nYou can also drop files on this box."), 11, Pal.Text2);
            text.TextAlignment = TextAlignment.Center;
            text.TextWrapping = TextWrapping.Wrap;
            var v = U.V(6, icon, text);
            v.VerticalAlignment = VerticalAlignment.Center;
            v.HorizontalAlignment = HorizontalAlignment.Center;
            body = v;
        }
        else
        {
            var list = new StackPanel();
            foreach (var item in store.Items) list.Children.Add(Row(item));
            var sv = new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden };
            sv.ScrollChanged += (_, e) => scroll = e.VerticalOffset;
            sv.Loaded += (_, _) => sv.ScrollToVerticalOffset(scroll);
            body = sv;
        }
        card = U.Card(L("Clipboard"), "\U0001F4CB", body, trailing);
        Root.Content = card;
    }

    UIElement Row(ClipItem item)
    {
        var store = ClipboardStore.Shared;
        UIElement preview;
        if (item.Kind == ClipKind.Image && store.Thumbnail(item) is { } img)
            preview = new Border
            {
                Width = 34, Height = 34, CornerRadius = new CornerRadius(7), ClipToBounds = true,
                Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill },
                FlowDirection = FlowDirection.LeftToRight,   // never show a copied picture mirrored
            };
        else
        {
            var g = U.Sym(item.Kind == ClipKind.Image ? "\U0001F5BC" : "\u2261", 14, Pal.Text2);
            g.HorizontalAlignment = HorizontalAlignment.Center;
            preview = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(7), Background = Pal.Track, Child = g };
        }

        string title = item.Kind == ClipKind.Text
            ? (item.Text ?? "").Trim().Replace("\r", " ").Replace("\n", " ")
            : $"{L("Image")} · {item.Width}×{item.Height}";
        var titleText = U.T(title, 11.5, Pal.Text);
        titleText.TextWrapping = TextWrapping.Wrap;
        titleText.MaxHeight = 32;
        var sub = U.T(item.Pinned ? L("Pinned · {0}", U.Ago(item.Date)) : U.Ago(item.Date), 9.5, Pal.Text3);
        var texts = U.V(2, titleText, sub).M(8, 0, 4, 0);
        texts.VerticalAlignment = VerticalAlignment.Center;

        UIElement actions;
        if (copiedId == item.Id)
            actions = U.T("\u2713 " + L("Copied"), 10, Pal.Green, FontWeights.SemiBold);
        else
        {
            var pin = U.Button(U.Sym("\U0001F4CC", 10, item.Pinned ? Pal.Blue : Pal.Text2), () => store.TogglePin(item),
                               item.Pinned ? L("Unpin") : L("Pin (never removed)"), null, Pal.RowHover, 5, new Thickness(4, 2, 4, 2));
            var del = U.Button(U.T("\u2715", 10, Pal.Text2, FontWeights.Bold), () => store.Delete(item), L("Delete"), null, Pal.RowHover, 5, new Thickness(4, 2, 4, 2));
            pin.Opacity = item.Pinned ? 1 : 0.4;
            del.Opacity = 0.4;
            actions = U.H(1, pin, del);
        }
        if (actions is FrameworkElement af) af.VerticalAlignment = VerticalAlignment.Center;

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(preview);
        Grid.SetColumn(texts, 1); grid.Children.Add(texts);
        Grid.SetColumn(actions, 2); grid.Children.Add(actions);

        var row = U.Button(grid, () => Copy(item), L("Click to copy"), Pal.Row, Pal.RowHover, 10, new Thickness(6));
        row.Margin = new Thickness(0, 0, 0, 5);
        row.MouseEnter += (_, _) => { if (actions is StackPanel sp) foreach (UIElement c in sp.Children) c.Opacity = 1; };
        row.MouseLeave += (_, _) =>
        {
            if (actions is StackPanel sp && sp.Children.Count == 2) { sp.Children[0].Opacity = item.Pinned ? 1 : 0.4; sp.Children[1].Opacity = 0.4; }
        };

        var menu = new ContextMenu { FlowDirection = Lang.Direction };
        void Add(string header, Action a) { var mi = new MenuItem { Header = header }; mi.Click += (_, _) => a(); menu.Items.Add(mi); }
        Add(L("Copy"), () => Copy(item));
        Add(item.Pinned ? L("Unpin") : L("Pin"), () => store.TogglePin(item));
        Add(L("Save to Downloads"), () => store.SaveToDownloads(item));
        menu.Items.Add(new Separator());
        Add(L("Delete"), () => store.Delete(item));
        PanelWindow.TrackMenu(menu);
        row.ContextMenu = menu;
        return row;
    }

    void Copy(ClipItem item)
    {
        ClipboardStore.Shared.Copy(item);
        copiedId = item.Id;
        scroll = 0;
        Rebuild();
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) };
        t.Tick += (_, _) => { t.Stop(); if (copiedId == item.Id) { copiedId = null; Rebuild(); } };
        t.Start();
    }
}
