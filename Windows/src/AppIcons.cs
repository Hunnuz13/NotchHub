using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace NotchHub;

/// The light or dark NotchHub icon everywhere Windows shows it outside the app: the Start menu, desktop and
/// taskbar shortcuts, and notifications. The .exe file itself can carry only one icon, so the shortcuts
/// are pointed at the icon that matches Windows' light or dark mode.
static class AppIcons
{
    static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NotchHub", "Icons");
    static bool? applied;

    /// Call at start and whenever Windows' settings change; does nothing when the mode is the same as before
    public static void Apply()
    {
        bool light = Pal.TaskbarIsLight();
        if (applied == light) return;
        applied = light;
        var exe = Environment.ProcessPath;
        if (exe == null) return;
        string mode = light ? "light" : "dark";
        byte[]? icoBytes = null, pngBytes = null;
        try
        {
            icoBytes = Read(typeof(AppIcons).Assembly.GetManifestResourceStream($"AppIcon-{mode}.ico"));
            pngBytes = Read(System.Windows.Application.GetResourceStream(Pal.IconUri(light))?.Stream);
        }
        catch { }
        if (icoBytes == null || pngBytes == null) return;
        Task.Run(() =>
        {
            try
            {
                Directory.CreateDirectory(Dir);
                string ico = Save($"AppIcon-{mode}.ico", icoBytes);
                string png = Save($"AppIcon-{mode}.png", pngBytes);
                bool changed = false;
                foreach (var link in Shortcuts())
                    changed |= PointAt(link, exe, ico);
                changed |= NotificationIcon(png);
                // Explorer redraws the icons it has cached
                if (changed) SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
            }
            catch { }
        });
    }

    static byte[]? Read(Stream? source)
    {
        if (source == null) return null;
        using (source)
        {
            using var buffer = new MemoryStream();
            source.CopyTo(buffer);
            return buffer.ToArray();
        }
    }

    /// Writes a copy of one of the app's icons next to its settings, once
    static string Save(string name, byte[] bytes)
    {
        var path = Path.Combine(Dir, name);
        if (!File.Exists(path) || new FileInfo(path).Length != bytes.Length) File.WriteAllBytes(path, bytes);
        return path;
    }

    /// The shortcuts that can point at NotchHub: Start menu, desktop and pinned to the taskbar or Start
    static System.Collections.Generic.IEnumerable<string> Shortcuts()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string[] folders =
        {
            Environment.GetFolderPath(Environment.SpecialFolder.Programs),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
            Path.Combine(appData, @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"),
            Path.Combine(appData, @"Microsoft\Internet Explorer\Quick Launch\User Pinned\StartMenu"),
        };
        foreach (var folder in folders.Where(f => f.Length > 0 && Directory.Exists(f)))
        {
            string[] links;
            try { links = Directory.GetFiles(folder, "*.lnk", SearchOption.TopDirectoryOnly); } catch { continue; }
            foreach (var l in links) yield return l;
        }
    }

    /// Sets a shortcut's icon when it opens NotchHub; false when it is not NotchHub's or already right
    static bool PointAt(string link, string exe, string ico)
    {
        try
        {
            var shell = (IShellLinkW)new ShellLink();
            var file = (IPersistFile)shell;
            file.Load(link, 2);   // STGM_READWRITE
            var target = new StringBuilder(1024);
            shell.GetPath(target, target.Capacity, IntPtr.Zero, 0);
            if (!string.Equals(Path.GetFullPath(target.ToString()), Path.GetFullPath(exe), StringComparison.OrdinalIgnoreCase)) return false;
            var current = new StringBuilder(1024);
            shell.GetIconLocation(current, current.Capacity, out _);
            if (string.Equals(current.ToString(), ico, StringComparison.OrdinalIgnoreCase)) return false;
            shell.SetIconLocation(ico, 0);
            file.Save(link, true);
            return true;
        }
        catch { return false; }
    }

    /// Notifications show the icon Windows keeps for NotchHub's notification registration
    static bool NotificationIcon(string png)
    {
        bool changed = false;
        using var ids = Registry.CurrentUser.OpenSubKey(@"Software\Classes\AppUserModelId");
        if (ids == null) return false;
        foreach (var name in ids.GetSubKeyNames())
        {
            try
            {
                using var key = ids.OpenSubKey(name, writable: true);
                if (key?.GetValue("DisplayName") as string != "NotchHub" || key.GetValue("CustomActivator") == null) continue;
                if (string.Equals(key.GetValue("IconUri") as string, png, StringComparison.OrdinalIgnoreCase)) continue;
                key.SetValue("IconUri", png);
                changed = true;
            }
            catch { }
        }
        return changed;
    }

    [DllImport("shell32.dll")] static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    class ShellLink { }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
    interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int max, IntPtr findData, uint flags);
        void GetIDList(out IntPtr idList);
        void SetIDList(IntPtr idList);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int max);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dir, int max);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int max);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
        void GetHotkey(out short hotkey);
        void SetHotkey(short hotkey);
        void GetShowCmd(out int show);
        void SetShowCmd(int show);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int max, out int index);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
        void Resolve(IntPtr hwnd, uint flags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
    }
}
