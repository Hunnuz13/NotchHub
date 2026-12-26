using System;
using System.Linq;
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
    Forms.ToolStripMenuItem? stopAthanItem, settingsItem, quitItem;
    Forms.ContextMenuStrip? trayMenu;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        if (e.Args.Contains("--render-arabic")) Lang.Test = true;
        if (e.Args.Contains("--render-english")) Lang.Test = false;
        Lang.Apply();
        ApplyControlTheme();

        ClipboardStore.Shared.Start();
        var panel = new PanelWindow();
        LocationService.Shared.Start();
        PrayerReminder.Shared.Start();
        NowPlaying.Shared.Start();
        // Testing aid for the README pictures: --render-window FILE.png [--render-dark] [--render-arabic|--render-english] [--demo]
        int render = Array.IndexOf(e.Args, "--render-window");
        if (render >= 0 && render + 1 < e.Args.Length)
        {
            var path = System.IO.Path.GetFullPath(e.Args[render + 1]);
            bool dark = e.Args.Contains("--render-dark");
            var wait = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            wait.Tick += (_, _) =>
            {
                wait.Stop();
                try { panel.RenderTo(path, dark); } catch (Exception ex) { Console.Error.WriteLine(ex); }
                Shutdown();
            };
            wait.Start();
            return;
        }
        SetupTray(panel);
        if (!Demo.Active) AppIcons.Apply();
        if (e.Args.Contains("--updated"))   // started by the setup after an update
        {
            UpdateChecker.CleanUp();
            tray?.ShowBalloonTip(5000, "NotchHub", L("NotchHub was updated to version {0}.", UpdateChecker.CurrentVersion), Forms.ToolTipIcon.None);
        }

        var theme = AppSettings.S.Theme;
        var language = AppSettings.S.Language;
        AppSettings.Changed += () =>
        {
            if (AppSettings.S.Language != language)
            {
                language = AppSettings.S.Language;
                Lang.Apply();
                UpdateTrayTexts();
                panel.ApplyLanguage();
                LocationService.Shared.Start(true);   // the city name again, in the new language
            }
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
            SettingsWindow.UpdateOpenIcon();
            AppIcons.Apply();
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
        var menu = trayMenu = new Forms.ContextMenuStrip();
        stopAthanItem = new Forms.ToolStripMenuItem("", null, (_, _) => AthanPlayer.Shared.Stop()) { Visible = false };
        menu.Items.Add(stopAthanItem);
        settingsItem = new Forms.ToolStripMenuItem("", null, (_, _) => SettingsWindow.ShowWindow());
        menu.Items.Add(settingsItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        quitItem = new Forms.ToolStripMenuItem("", null, (_, _) => Quit());
        menu.Items.Add(quitItem);
        UpdateTrayTexts();

        tray = new Forms.NotifyIcon
        {
            Icon = TrayIcon(),
            Text = "NotchHub",
            ContextMenuStrip = menu,
            Visible = true,
        };
        // A left click opens the panel; it closes again once the pointer is away from it
        tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) panel.Flash(TimeSpan.FromSeconds(4)); };
        AthanPlayer.Shared.Changed += () =>
        {
            stopAthanItem.Visible = AthanPlayer.Shared.IsPlaying;
            tray.Text = AthanPlayer.Shared.IsPlaying ? L("NotchHub · Athan playing") : "NotchHub";
        };
        // The setup is about to close NotchHub; without this its icon would stay behind in the tray
        UpdateChecker.Shared.Changed += () => tray.Visible = UpdateChecker.Shared.State != UpdateChecker.Status.Installing;
    }

    /// Tray menu in the app language, right-to-left for Arabic
    void UpdateTrayTexts()
    {
        if (trayMenu == null) return;
        stopAthanItem!.Text = L("Stop Athan");
        settingsItem!.Text = L("Settings…");
        quitItem!.Text = L("Quit NotchHub");
        trayMenu.RightToLeft = Lang.IsArabic ? Forms.RightToLeft.Yes : Forms.RightToLeft.No;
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
