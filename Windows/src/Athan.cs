using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Media;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Toolkit.Uwp.Notifications;
using Windows.UI.Notifications;

namespace NotchHub;

public enum AthanVoice { Makkah, Madinah, Aqsa }

/// What happens at a prayer's time.
public enum AlertMode { Athan, Notify, Off }

public static class AlertModes
{
    public static AlertMode[] Choices(Prayer p) =>
        p == Prayer.Sunrise ? new[] { AlertMode.Notify, AlertMode.Off } : new[] { AlertMode.Athan, AlertMode.Notify, AlertMode.Off };

    /// Segoe UI Symbol characters
    public static string Glyph(this AlertMode m) => m switch
    {
        AlertMode.Athan => "\U0001F50A",
        AlertMode.Notify => "\U0001F514",
        _ => "\U0001F515",
    };

    public static string Title(this AthanVoice v) => L(v == AthanVoice.Aqsa ? "Al-Aqsa" : v.ToString());

    public static string Title(this AlertMode m) => L(m.ToString());

    public static string Arabic(this AthanVoice v) => v switch
    {
        AthanVoice.Makkah => "المسجد الحرام",
        AthanVoice.Madinah => "المسجد النبوي",
        _ => "المسجد الأقصى",
    };
}

/// Athan recordings live in %APPDATA%\NotchHub\Adhan, one file per voice: makkah.mp3, madinah.mp3, aqsa.mp3,
/// and optionally makkah_fajr.mp3 etc. for Fajr. An "Adhan" folder next to NotchHub.exe also works.
public static class AthanLibrary
{
    public static readonly string[] Extensions = { "mp3", "m4a", "aac", "wav", "wma" };

    public static string Folder
    {
        get
        {
            var p = Path.Combine(Paths.Data, "Adhan");
            Directory.CreateDirectory(p);
            return p;
        }
    }

    static string BaseName(AthanVoice v, bool fajr) => fajr ? $"{v.ToString().ToLowerInvariant()}_fajr" : v.ToString().ToLowerInvariant();

    public static string? File(AthanVoice v, bool fajr)
    {
        var dirs = new[] { Folder, Path.Combine(AppContext.BaseDirectory, "Adhan") };
        foreach (var dir in dirs)
            foreach (var ext in Extensions)
            {
                var p = Path.Combine(dir, $"{BaseName(v, fajr)}.{ext}");
                if (System.IO.File.Exists(p)) return p;
            }
        return null;
    }

    /// The Fajr recording for Fajr when there is one, otherwise the regular one.
    public static string? Playable(AthanVoice v, Prayer? prayer) =>
        (prayer == Prayer.Fajr ? File(v, true) : null) ?? File(v, false);

    public static void Install(string source, AthanVoice v, bool fajr)
    {
        Remove(v, fajr);
        var ext = Path.GetExtension(source).TrimStart('.').ToLowerInvariant();
        System.IO.File.Copy(source, Path.Combine(Folder, $"{BaseName(v, fajr)}.{ext}"), true);
    }

    public static void Remove(AthanVoice v, bool fajr)
    {
        foreach (var ext in Extensions)
        {
            try { System.IO.File.Delete(Path.Combine(Folder, $"{BaseName(v, fajr)}.{ext}")); } catch { }
        }
    }
}

public sealed class AthanPlayer
{
    public static AthanPlayer Shared { get; } = new();
    public event Action? Changed;

    public bool IsPlaying { get; private set; }
    /// The prayer the Athan is playing for; null for a preview
    public Prayer? Prayer { get; private set; }

    readonly MediaPlayer player = new();

    AthanPlayer()
    {
        player.MediaEnded += (_, _) => Stop();
        player.MediaFailed += (_, _) => Stop();
    }

    /// Returns false when no recording is set up for this voice (a short alert sound plays instead).
    public bool Play(AthanVoice voice, Prayer? prayer)
    {
        Stop();
        var file = AthanLibrary.Playable(voice, prayer);
        if (file == null)
        {
            SystemSounds.Asterisk.Play();
            return false;
        }
        player.Open(new Uri(file));
        player.Volume = AppSettings.S.AthanVolume;
        player.Play();
        Prayer = prayer;
        IsPlaying = true;
        Changed?.Invoke();
        return true;
    }

    public void Stop()
    {
        player.Stop();
        player.Close();
        bool was = IsPlaying;
        IsPlaying = false;
        Prayer = null;
        if (was) Changed?.Invoke();
    }

    public void SetVolume(double v) => player.Volume = v;
}

public sealed record ReminderBanner(string Title, string Body, DateTime Until);

/// Plays the Athan at each enabled prayer time and posts reminders, whether the panel is open or not.
public sealed class PrayerReminder
{
    public static PrayerReminder Shared { get; } = new();
    public event Action? Changed;
    /// Asks the panel to open for a while, to show a reminder when notifications are off
    public event Action? FlashRequested;

    public ReminderBanner? Banner { get; private set; }

    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(10) };
    readonly HashSet<string> fired = new();
    /// Only fire within this many seconds after the moment, so waking the PC hours later does not start an old Athan.
    static readonly TimeSpan Window = TimeSpan.FromSeconds(120);

    PrayerReminder() => timer.Tick += (_, _) => Tick();

    public void Start()
    {
        try
        {
            ToastNotificationManagerCompat.OnActivated += e =>
            {
                var args = ToastArguments.Parse(e.Argument);
                if (args.TryGetValue("action", out var a) && a == "stop")
                    Application.Current.Dispatcher.BeginInvoke(() => AthanPlayer.Shared.Stop());
            };
        }
        catch { }
        timer.Start();
        Tick();
    }

    /// Whether Windows shows NotchHub's notifications
    public static bool NotificationsAllowed
    {
        get
        {
            try { return ToastNotificationManagerCompat.CreateToastNotifier().Setting == NotificationSetting.Enabled; }
            catch { return false; }
        }
    }

    public static void OpenNotificationSettings() => LocationService.OpenUri("ms-settings:notifications");

    public void DismissBanner() { Banner = null; Changed?.Invoke(); }

    void Tick()
    {
        var now = DateTime.Now;
        if (Banner != null && Banner.Until < now) { Banner = null; Changed?.Invoke(); }
        var s = AppSettings.S;
        if (!s.RemindersEnabled || LocationService.Resolved() is not { } loc) return;
        var times = PrayerCalculator.Times(now, loc.Latitude, loc.Longitude, s.Method, s.HanafiAsr);
        string dayKey = now.ToString("yyyy-MM-dd");
        fired.RemoveWhere(k => !k.StartsWith(dayKey));

        foreach (var prayer in Enum.GetValues<Prayer>())
        {
            var mode = s.AlertModeFor(prayer);
            if (mode == AlertMode.Off || !times.TryGetValue(prayer, out var time)) continue;

            if (s.ReminderMinutes > 0)
            {
                var before = time.AddMinutes(-s.ReminderMinutes);
                var key = $"{dayKey}-{prayer}-before";
                if (now >= before && now < before + Window && fired.Add(key))
                    Alert(L("{0} in {1} minutes", prayer.Name(), Lang.IsArabic ? Lang.ArabicMinutes(s.ReminderMinutes) : s.ReminderMinutes),
                          Lang.IsArabic ? $"{time:t}" : $"{time:t} · {prayer.Arabic()}", false);
            }

            var dueKey = $"{dayKey}-{prayer}-due";
            if (!(now >= time && now < time + Window) || !fired.Add(dueKey)) continue;
            if (prayer == Prayer.Sunrise)
                Alert(L("Sunrise · Fajr time has ended"),
                      Lang.IsArabic ? "Sunrise · Fajr time has ended" : "الشروق · انتهى وقت صلاة الفجر", false);
            else if (mode == AlertMode.Athan)
            {
                bool played = AthanPlayer.Shared.Play(s.AthanVoice, prayer);
                Alert(L("It's time for {0}", prayer.Name()),
                      played ? L("Athan {0}", s.AthanVoice.Title()) : L("Add an Athan recording in Settings"),
                      true);
            }
            else
                Alert(L("It's time for {0}", prayer.Name()),
                      Lang.IsArabic ? $"It's time for {prayer.EnglishName()}" : $"حان الآن موعد صلاة {prayer.Arabic()}", false);
        }
    }

    /// A Windows notification when allowed; otherwise the panel opens and shows the reminder itself.
    void Alert(string title, string body, bool athan)
    {
        if (NotificationsAllowed)
        {
            try
            {
                var b = new ToastContentBuilder().AddText(title).AddText(body);
                if (athan)
                {
                    b.AddButton(new ToastButton().SetContent(L("Stop Athan")).AddArgument("action", "stop"));
                    b.AddAudio(new ToastAudio { Silent = true });
                }
                b.Show();
                return;
            }
            catch { /* fall through to the panel */ }
        }
        if (!athan) SystemSounds.Asterisk.Play();
        ShowInPanel(title, body, athan ? 120 : 30);
    }

    public void ShowInPanel(string title, string body, int seconds = 30)
    {
        Banner = new ReminderBanner(title, body, DateTime.Now.AddSeconds(seconds));
        Changed?.Invoke();
        FlashRequested?.Invoke();
    }
}
