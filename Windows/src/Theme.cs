using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace NotchHub;

/// Panel colors for light and dark mode.
public static class Pal
{
    public static readonly Color GreenC = Color.FromRgb(41, 184, 120);
    public static readonly Color OrangeC = Color.FromRgb(250, 158, 41);
    public static readonly Color RedC = Color.FromRgb(240, 74, 69);
    public static readonly Color PrayerC = Color.FromRgb(33, 163, 143);
    public static readonly Color BlueC = Color.FromRgb(0, 120, 215);

    public static readonly Brush Green = B(GreenC), Orange = B(OrangeC), Red = B(RedC), Prayer = B(PrayerC), Blue = B(BlueC);
    public static readonly Brush White = B(Colors.White), Clear = B(Colors.Transparent);
    public static readonly Brush PrayerSoft = A(PrayerC, 36), PrayerHover = A(PrayerC, 200);

    public static bool Dark { get; private set; }
    public static Brush Panel = Clear, Card = Clear, CardStroke = Clear, Row = Clear, RowHover = Clear, Track = Clear,
                        Text = Clear, Text2 = Clear, Text3 = Clear;

    public static void Apply(AppTheme theme)
    {
        Dark = theme == AppTheme.Dark || (theme == AppTheme.System && SystemIsDark());
        if (Dark)
        {
            Panel = B(Color.FromRgb(9, 9, 11)); Card = B(Color.FromRgb(29, 29, 31));
            CardStroke = A(Colors.White, 18); Row = A(Colors.White, 12); RowHover = A(Colors.White, 24); Track = A(Colors.White, 26);
            Text = B(Colors.White); Text2 = A(Colors.White, 166); Text3 = A(Colors.White, 105);
        }
        else
        {
            Panel = B(Color.FromRgb(244, 244, 245)); Card = B(Colors.White);
            CardStroke = A(Colors.Black, 18); Row = A(Colors.Black, 9); RowHover = A(Colors.Black, 19); Track = A(Colors.Black, 20);
            Text = B(Color.FromRgb(29, 29, 31)); Text2 = A(Colors.Black, 150); Text3 = A(Colors.Black, 98);
        }
    }

    public static bool SystemIsDark()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { return false; }
    }

    /// The taskbar (where the tray icon sits) has its own light/dark setting in Windows
    public static bool TaskbarIsLight()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("SystemUsesLightTheme") is int v && v == 1;
        }
        catch { return false; }
    }

    /// Which app icon to show: the light one when Windows is in light mode, the dark one otherwise.
    /// It follows Windows, whatever NotchHub's own Appearance is set to
    public static bool UseLightIcon(bool forTaskbar) => forTaskbar ? TaskbarIsLight() : !SystemIsDark();

    public static System.Uri IconUri(bool light) =>
        new($"pack://application:,,,/Assets/AppIcon-{(light ? "light" : "dark")}.png");

    public static SolidColorBrush B(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
    public static SolidColorBrush A(Color c, byte alpha) => B(Color.FromArgb(alpha, c.R, c.G, c.B));

    public static Brush TempBrush(double? t) => t switch
    {
        null => Text3,
        >= 85 => Red,
        >= 65 => Orange,
        _ => Green,
    };
}

/// Small helpers that build the panel's pieces in code.
public static class U
{
    public static readonly FontFamily Font = new("Segoe UI Variable Text, Segoe UI");
    public static readonly FontFamily Display = new("Segoe UI Variable Display, Segoe UI");
    public static readonly FontFamily Symbols = new("Segoe UI Symbol, Segoe UI Emoji");

    public static TextBlock T(string text, double size, Brush? brush = null, FontWeight? weight = null, bool digits = false)
    {
        var t = new TextBlock
        {
            Text = text, FontSize = size, Foreground = brush ?? Pal.Text, FontWeight = weight ?? FontWeights.Normal,
            FontFamily = Font, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center,
        };
        if (digits) Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular);
        if (LeftToRightInArabic(text))
        {
            t.FlowDirection = FlowDirection.LeftToRight;
            t.TextAlignment = TextAlignment.Right;
        }
        return t;
    }

    /// In Arabic, text without Arabic letters (a link, a processor's name, "41.8 / 55.0 Wh", "GMT+3") is laid out left
    /// to right, so the right-to-left layout does not turn its parts around; it still lines up on the right
    static bool LeftToRightInArabic(string text)
    {
        if (!Lang.IsArabic || text.Length == 0 || !text.Any(char.IsLetterOrDigit)) return false;
        foreach (var c in text) if (c >= '\u0590' && c <= '\u08FF') return false;
        return true;
    }

    public static TextBlock Sym(string glyph, double size, Brush? brush = null)
    {
        var t = T(glyph, size, brush);
        t.FontFamily = Symbols;
        t.TextTrimming = TextTrimming.None;
        return t;
    }

    public static T2 M<T2>(this T2 e, double l, double t, double r, double b) where T2 : FrameworkElement
    {
        e.Margin = new Thickness(l, t, r, b);
        return e;
    }

    public static StackPanel H(double spacing, params UIElement[] items) => Stack(Orientation.Horizontal, spacing, items);
    public static StackPanel V(double spacing, params UIElement[] items) => Stack(Orientation.Vertical, spacing, items);

    static StackPanel Stack(Orientation o, double spacing, UIElement[] items)
    {
        var sp = new StackPanel { Orientation = o };
        for (int i = 0; i < items.Length; i++)
        {
            // Spacing is added to an item's own margin, not put in its place
            if (i > 0 && items[i] is FrameworkElement fe)
                fe.Margin = o == Orientation.Horizontal ? new Thickness(fe.Margin.Left + spacing, fe.Margin.Top, fe.Margin.Right, fe.Margin.Bottom)
                                                        : new Thickness(fe.Margin.Left, fe.Margin.Top + spacing, fe.Margin.Right, fe.Margin.Bottom);
            sp.Children.Add(items[i]);
        }
        return sp;
    }

    /// Left item, flexible space, right item
    public static Grid Spread(UIElement left, UIElement? right)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.Children.Add(left);
        if (right != null) { Grid.SetColumn(right, 1); g.Children.Add(right); }
        return g;
    }

    /// A rounded card with an uppercase title row
    public static Border Card(string title, string glyph, UIElement content, UIElement? trailing = null)
    {
        var head = Spread(H(5, Sym(glyph, 10.5, Pal.Text2), Upper(title)), trailing);
        head.Height = 16;
        var dock = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(head, Dock.Top);
        dock.Children.Add(head);
        if (content is FrameworkElement fe) fe.Margin = new Thickness(0, 8, 0, 0);
        dock.Children.Add(content);
        return new Border
        {
            Background = Pal.Card, BorderBrush = Pal.CardStroke, BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(16), Padding = new Thickness(12), Child = dock,
        };
    }

    public static TextBlock Upper(string s, double size = 10)
    {
        var t = T(s.ToUpperInvariant(), size, Pal.Text2, FontWeights.SemiBold);
        t.Margin = new Thickness(0);
        return t;
    }

    /// A circular gauge with something in the middle
    public static Grid Ring(double fraction, Brush color, UIElement center, double size = 58, double thickness = 6)
    {
        var g = new Grid { Width = size, Height = size };
        g.Children.Add(new Ellipse { Stroke = Pal.Track, StrokeThickness = thickness });
        double f = Math.Clamp(fraction, 0.001, 0.9999);
        double r = (size - thickness) / 2, c = size / 2, angle = f * 360, rad = (angle - 90) * Math.PI / 180;
        var fig = new PathFigure { StartPoint = new Point(c, c - r), IsClosed = false };
        fig.Segments.Add(new ArcSegment(new Point(c + r * Math.Cos(rad), c + r * Math.Sin(rad)), new Size(r, r), 0,
                                        angle > 180, SweepDirection.Clockwise, true));
        g.Children.Add(new Path
        {
            Data = new PathGeometry(new[] { fig }), Stroke = color, StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
        });
        if (center is FrameworkElement fe) { fe.HorizontalAlignment = HorizontalAlignment.Center; fe.VerticalAlignment = VerticalAlignment.Center; }
        g.Children.Add(center);
        return g;
    }

    /// A thin usage bar with the percentage after it
    public static Grid Bar(double percent, Brush color)
    {
        double p = Math.Clamp(percent / 100, 0.03, 1);
        var track = new Grid { Height = 5, VerticalAlignment = VerticalAlignment.Center };
        track.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(p, GridUnitType.Star) });
        track.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, 1 - p), GridUnitType.Star) });
        var bg = new Border { Background = Pal.Track, CornerRadius = new CornerRadius(2.5) };
        Grid.SetColumnSpan(bg, 2);
        track.Children.Add(bg);
        track.Children.Add(new Border { Background = color, CornerRadius = new CornerRadius(2.5) });
        var label = T($"{Math.Round(percent)}%", 10, Pal.Text2, FontWeights.Medium, digits: true);
        label.Width = 32;
        label.TextAlignment = TextAlignment.Right;
        return Spread(track, label);
    }

    /// A small label + value box
    public static Border Tile(string label, string value, Brush? tint = null)
    {
        var l = T(label.ToUpperInvariant(), 8.5, Pal.Text3, FontWeights.SemiBold);
        var v = T(value, 11.5, tint ?? Pal.Text, FontWeights.SemiBold, digits: true);
        return new Border
        {
            Background = Pal.Row, CornerRadius = new CornerRadius(8), Padding = new Thickness(7, 4, 7, 5),
            Child = V(1, l, v),
        };
    }

    /// Anything clickable, with a hover color and a hand cursor
    public static Border Button(UIElement child, Action onClick, string? tip = null, Brush? normal = null, Brush? hover = null,
                                double radius = 7, Thickness? padding = null)
    {
        var b = new Border
        {
            Child = child, Background = normal ?? Pal.Clear, CornerRadius = new CornerRadius(radius),
            Padding = padding ?? new Thickness(0), Cursor = Cursors.Hand,
        };
        if (tip != null) b.ToolTip = tip;
        bool pressed = false;
        b.MouseEnter += (_, _) => { if (hover != null) b.Background = hover; };
        b.MouseLeave += (_, _) => { b.Background = normal ?? Pal.Clear; pressed = false; };
        b.MouseLeftButtonDown += (_, e) => { pressed = true; e.Handled = true; };
        b.MouseLeftButtonUp += (_, e) =>
        {
            if (!pressed) return;
            pressed = false;
            e.Handled = true;
            onClick();
        };
        return b;
    }

    /// The green "↶ Today" button
    public static Border TodayButton(Action onClick, string? tip = null) =>
        Button(H(3, Sym("\u21B6", 10, Pal.White), T(L("Today"), 9.5, Pal.White, FontWeights.Bold)), onClick, tip ?? L("Back to today"),
               Pal.Prayer, Pal.PrayerHover, 10, new Thickness(8, 2, 8, 3));

    public static string Minutes(int m) => m >= 60 ? Lang.HM(m / 60, m % 60) : Lang.Min(m);

    public static string RelativeDays(int days) => days switch
    {
        0 => L("Today"),
        1 => L("Tomorrow"),
        -1 => L("Yesterday"),
        > 0 => L("In {0}", Lang.IsArabic ? Lang.ArabicDays(days) : $"{days} days"),
        _ => Lang.IsArabic ? L("{0} days ago", Lang.ArabicDays(-days)) : $"{-days} days ago",
    };

    public static string Ago(DateTime d)
    {
        var s = (DateTime.Now - d).TotalSeconds;
        if (s < 10) return L("just now");
        if (!Lang.IsArabic)
        {
            if (s < 60) return $"{(int)s} sec ago";
            if (s < 3600) return $"{(int)(s / 60)} min ago";
            if (s < 86400) return $"{(int)(s / 3600)} hr ago";
            return $"{(int)(s / 86400)} days ago";
        }
        if (s < 60) return $"قبل {(int)s} ث";
        if (s < 3600) return $"قبل {(int)(s / 60)} د";
        if (s < 86400) return $"قبل {(int)(s / 3600)} س";
        return $"قبل {Lang.ArabicDays((int)(s / 86400))}";
    }
}
