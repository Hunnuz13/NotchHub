using System;
using System.Threading;
using System.Windows;
using Forms = System.Windows.Forms;

namespace NotchHub;

public static class Program
{
    [STAThread]
    public static void Main()
    {
        // Only one copy at a time
        using var mutex = new Mutex(true, "NotchHub.SingleInstance", out bool first);
        if (!first) return;
        var app = new App();
        app.Run();
    }
}

public sealed class App : Application
{
    Forms.NotifyIcon? tray;
    Forms.ToolStripMenuItem? keepOpenItem, stopAthanItem;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        ApplyControlTheme();

        ClipboardStore.Shared.Start();
        var panel = new PanelWindow();
        LocationService.Shared.Start();
        PrayerReminder.Shared.Start();
        SetupTray(panel);

        var theme = AppSettings.S.Theme;
        AppSettings.Changed += () =>
        {
            if (AppSettings.S.Theme == theme) return;
            theme = AppSettings.S.Theme;
            ApplyControlTheme();
            panel.ApplyTheme();
            UpdateTrayIcon();
        };
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += (_, _) => Dispatcher.BeginInvoke(() =>
        {
            if (AppSettings.S.Theme == AppTheme.System) panel.ApplyTheme();
            UpdateTrayIcon();
        });
    }

    /// Windows 11 style for Settings and menus, following the chosen theme
    void ApplyControlTheme()
    {
        try
        {
            ThemeMode = AppSettings.S.Theme switch
            {
                AppTheme.Light => ThemeMode.Light,
                AppTheme.Dark => ThemeMode.Dark,
                _ => ThemeMode.System,
            };
        }
        catch { /* the classic look is used where the Fluent theme is unavailable */ }
    }

    void SetupTray(PanelWindow panel)
    {
        var menu = new Forms.ContextMenuStrip();
        stopAthanItem = new Forms.ToolStripMenuItem("Stop Athan", null, (_, _) => AthanPlayer.Shared.Stop()) { Visible = false };
        keepOpenItem = new Forms.ToolStripMenuItem("Keep Panel Open", null, (_, _) => panel.SetPinnedOpen(!panel.PinnedOpen));
        menu.Items.Add(stopAthanItem);
        menu.Items.Add(keepOpenItem);
        menu.Items.Add(new Forms.ToolStripMenuItem("Settings…", null, (_, _) => SettingsWindow.ShowWindow()));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(new Forms.ToolStripMenuItem("Quit NotchHub", null, (_, _) => Quit()));

        tray = new Forms.NotifyIcon
        {
            Icon = TrayIcon(),
            Text = "NotchHub",
            ContextMenuStrip = menu,
            Visible = true,
        };
        tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) panel.SetPinnedOpen(!panel.PinnedOpen); };
        panel.PinnedChanged += () => keepOpenItem.Checked = panel.PinnedOpen;
        AthanPlayer.Shared.Changed += () =>
        {
            stopAthanItem.Visible = AthanPlayer.Shared.IsPlaying;
            tray.Text = AthanPlayer.Shared.IsPlaying ? "NotchHub · Athan playing" : "NotchHub";
        };
    }

    /// The light icon on a light taskbar, the dark icon on a dark one
    static System.Drawing.Icon TrayIcon()
    {
        var name = Pal.UseLightIcon(forTaskbar: true) ? "AppIcon-light.ico" : "AppIcon-dark.ico";
        using var stream = typeof(App).Assembly.GetManifestResourceStream(name);
        return stream != null ? new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize) : System.Drawing.SystemIcons.Application;
    }

    void UpdateTrayIcon()
    {
        if (tray == null) return;
        var old = tray.Icon;
        tray.Icon = TrayIcon();
        if (old != null && old != System.Drawing.SystemIcons.Application) old.Dispose();
    }

    void Quit()
    {
        AthanPlayer.Shared.Stop();
        if (tray != null) { tray.Visible = false; tray.Dispose(); }
        Shutdown();
    }
}
