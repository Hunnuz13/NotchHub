using System;
using System.Runtime.InteropServices;

namespace NotchHub;

/// Windows API calls used by the app.
internal static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    public struct FILETIME { public uint Low, High; public ulong Value => ((ulong)High << 32) | Low; }

    [StructLayout(LayoutKind.Sequential)]
    public struct MEMORYSTATUSEX
    {
        public uint dwLength, dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile,
                     ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct SYSTEM_POWER_STATUS
    {
        public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
        public int BatteryLifeTime, BatteryFullLifeTime;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; }

    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT p, uint flags);
    [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);
    [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder name, int max);
    delegate bool MonitorEnumProc(IntPtr monitor, IntPtr hdc, IntPtr rect, IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc callback, IntPtr data);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT r);
    [DllImport("user32.dll")] public static extern uint GetDpiForSystem();
    [DllImport("user32.dll")] public static extern bool AddClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] public static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] public static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);
    [DllImport("kernel32.dll")] public static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);
    [DllImport("kernel32.dll")] public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);
    [DllImport("kernel32.dll")] public static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS s);

    public const int GWL_EXSTYLE = -20;
    public const int WS_EX_TOOLWINDOW = 0x80;
    public const int WS_EX_TRANSPARENT = 0x20;
    public const int WS_EX_NOACTIVATE = 0x08000000;
    public const int WM_CLIPBOARDUPDATE = 0x031D;
    public const uint MONITOR_DEFAULTTONULL = 0, MONITOR_DEFAULTTONEAREST = 2;
    public const uint SWP_NOSIZE = 0x1, SWP_NOZORDER = 0x4, SWP_NOACTIVATE = 0x10;

    /// A display: its area in physical pixels and its scaling (1.0 = 100%, 1.5 = 150% …).
    public readonly record struct Display(IntPtr Handle, RECT Bounds, double Scale)
    {
        public int Width => Bounds.Right - Bounds.Left;
        public int Height => Bounds.Bottom - Bounds.Top;
        /// The notch is a sixth of the screen, in the middle: on a 24-inch wide screen, from inch 10 to inch 14
        public int NotchWidth => Width / 6;
    }

    /// The display the point is on (physical pixels), or the nearest one.
    public static Display DisplayAt(POINT p)
    {
        return DisplayOf(MonitorFromPoint(p, MONITOR_DEFAULTTONEAREST));
    }

    public static System.Collections.Generic.List<Display> AllDisplays()
    {
        var list = new System.Collections.Generic.List<Display>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (m, _, _, _) => { list.Add(DisplayOf(m)); return true; }, IntPtr.Zero);
        return list;
    }

    /// True while the window at the top of this display covers all of it, as videos and games do.
    public static bool IsFullScreenAppOn(Display d)
    {
        var b = d.Bounds;
        var hwnd = GetAncestor(WindowFromPoint(new POINT { X = (b.Left + b.Right) / 2, Y = b.Top + 1 }), 2);
        if (hwnd == IntPtr.Zero || hwnd == GetShellWindow() || !GetWindowRect(hwnd, out var r)) return false;
        if (r.Left != b.Left || r.Top != b.Top || r.Right != b.Right || r.Bottom != b.Bottom) return false;
        var name = new System.Text.StringBuilder(64);
        GetClassName(hwnd, name, name.Capacity);
        return name.ToString() is not ("Progman" or "WorkerW");   // the desktop itself
    }

    static Display DisplayOf(IntPtr h)
    {
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        GetMonitorInfo(h, ref info);
        double scale = GetDpiForMonitor(h, 0, out uint dpi, out _) == 0 && dpi > 0 ? dpi / 96.0 : GetDpiForSystem() / 96.0;
        return new Display(h, info.rcMonitor, scale);
    }

    /// False once the display has been unplugged or turned off.
    public static bool DisplayExists(Display m)
    {
        var center = new POINT { X = (m.Bounds.Left + m.Bounds.Right) / 2, Y = (m.Bounds.Top + m.Bounds.Bottom) / 2 };
        return MonitorFromPoint(center, MONITOR_DEFAULTTONULL) == m.Handle;
    }

    // --- Now Playing: the ⏯ key, an app's window, a program's file ---

    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int cmd);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool QueryFullProcessImageName(IntPtr process, uint flags, System.Text.StringBuilder name, ref uint size);

    /// The keyboard's ⏯ key: down, then up
    public static void PressPlayPauseKey()
    {
        const byte VK_MEDIA_PLAY_PAUSE = 0xB3;
        const uint EXTENDED = 0x1, UP = 0x2;
        keybd_event(VK_MEDIA_PLAY_PAUSE, 0, EXTENDED, UIntPtr.Zero);
        keybd_event(VK_MEDIA_PLAY_PAUSE, 0, EXTENDED | UP, UIntPtr.Zero);
    }

    /// Shows a window in front, restoring it when it is minimized
    public static void BringForward(IntPtr hwnd)
    {
        if (IsIconic(hwnd)) ShowWindow(hwnd, 9);   // SW_RESTORE
        SetForegroundWindow(hwnd);
    }

    /// The program file of a running process, or null when Windows does not tell
    public static string? ProcessPath(uint pid)
    {
        const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        var h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (h == IntPtr.Zero) return null;
        try
        {
            var sb = new System.Text.StringBuilder(1024);
            uint size = (uint)sb.Capacity;
            return QueryFullProcessImageName(h, 0, sb, ref size) ? sb.ToString(0, (int)size) : null;
        }
        finally { CloseHandle(h); }
    }
}
