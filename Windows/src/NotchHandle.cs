using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace NotchHub;

/// The small notch at the top-center of a screen that shows where the panel opens.
/// Clicks go through it to the app underneath.
sealed class NotchHandle : Window
{
    const double HandleHeight = 8;

    readonly Native.Display display;

    NotchHandle(Native.Display d)
    {
        display = d;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        IsHitTestVisible = false;
        ResizeMode = ResizeMode.NoResize;
        Title = "NotchHub notch";
        Content = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(10, 10, 12)),
            // The light edge keeps it visible on dark windows
            BorderBrush = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)),
            BorderThickness = new Thickness(1, 0, 1, 1),
            CornerRadius = new CornerRadius(0, 0, 7, 7),
        };
        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            long ex = Native.GetWindowLongPtr(hwnd, Native.GWL_EXSTYLE).ToInt64();
            Native.SetWindowLongPtr(hwnd, Native.GWL_EXSTYLE,
                new IntPtr(ex | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TRANSPARENT));
            Place();
        };
    }

    void Place()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var b = display.Bounds;
        const uint flags = Native.SWP_NOZORDER | Native.SWP_NOACTIVATE;
        int w = display.NotchWidth, h = (int)Math.Round(HandleHeight * display.Scale);
        // Twice: the first move onto a screen with other scaling makes Windows resize the window
        for (int i = 0; i < 2; i++) Native.SetWindowPos(hwnd, IntPtr.Zero, b.Left + (display.Width - w) / 2, b.Top, w, h, flags);
    }

    static readonly Dictionary<IntPtr, NotchHandle> handles = new();

    /// Keeps one notch on every screen, except where the panel is open or an app (a video, a game) fills the screen.
    public static void Sync(IntPtr panelDisplay)
    {
        var displays = Native.AllDisplays();
        foreach (var (key, old) in handles.ToList())
            if (!displays.Contains(old.display)) { old.Close(); handles.Remove(key); }   // unplugged, moved or rescaled
        foreach (var d in displays)
        {
            bool show = d.Handle != panelDisplay && !Native.IsFullScreenAppOn(d);
            if (!handles.TryGetValue(d.Handle, out var handle))
            {
                if (!show) continue;
                handles[d.Handle] = handle = new NotchHandle(d);
            }
            if (show && !handle.IsVisible) { handle.Show(); handle.Place(); }
            else if (!show && handle.IsVisible) handle.Hide();
        }
    }
}
