using System;
using System.Collections.Generic;
using System.Linq;

namespace NotchHub;

/// Testing aid for the README pictures: `--demo` fills the panel with sample data — a sample clipboard,
/// Makkah as the place, sample players, a sample battery and Salah ticks — instead of what is on this PC.
/// Nothing is read from or saved to the PC's own clipboard history, location or Salah log.
static class Demo
{
    public static readonly bool Active = Environment.GetCommandLineArgs().Contains("--demo");

    /// The samples are made before the panel's language is set, so read it from the command line
    static bool Arabic
    {
        get
        {
            var args = Environment.GetCommandLineArgs();
            return args.Contains("--render-arabic") || (!args.Contains("--render-english") && Lang.IsArabic);
        }
    }

    public static ResolvedLocation Location => new(21.4225, 39.8262, L("Makkah, Saudi Arabia"));

    public static List<ClipItem> Clipboard()
    {
        var now = DateTime.Now;
        (string Text, double Minutes, bool Pinned)[] texts = Arabic
            ? new[] { ("سبحان الله وبحمده، سبحان الله العظيم", 2.0, true), ("اجتماع الفريق الساعة 4:30 عصرًا", 9.0, false),
                      ("https://github.com/Hunnuz13/NotchHub", 25.0, false), ("قائمة المشتريات: تمر، حليب، خبز", 70.0, false),
                      ("رقم الحجز: 7Q4-K29", 180.0, false) }
            : new[] { ("SubhanAllahi wa bihamdihi, SubhanAllahil Azeem", 2.0, true), ("Team meeting at 4:30 PM", 9.0, false),
                      ("https://github.com/Hunnuz13/NotchHub", 25.0, false), ("Shopping: dates, milk, bread", 70.0, false),
                      ("Booking reference: 7Q4-K29", 180.0, false) };
        return texts.Select(t => new ClipItem { Kind = ClipKind.Text, Text = t.Text, Date = now.AddMinutes(-t.Minutes), Pinned = t.Pinned }).ToList();
    }

    /// A browser video, Spotify paused and Anghami making sound
    public static List<Player> Players()
    {
        var now = DateTime.Now;
        var video = new NowPlayingInfo(Arabic ? "سورة الملك — تلاوة هادئة" : "Surah Al-Mulk — calm recitation",
                                       Arabic ? "تلاوات يومية" : "Daily Recitations", "Microsoft Edge", true, 734, 205, now, 1, true, true);
        var song = new NowPlayingInfo(Arabic ? "أغنية الصباح" : "Morning Song", "", "Spotify", false, 210, 64, now, 1, true, true);
        return new()
        {
            new Player { Info = video, App = video.App, Playing = true, Since = now, Controllable = true },
            new Player { App = "Anghami", Playing = true, Since = now.AddSeconds(-1) },
            new Player { Info = song, App = song.App, Playing = false, Since = now.AddSeconds(-2) },
        };
    }

    public static Dictionary<string, List<string>> Salah()
    {
        string K(int back) => DateTime.Today.AddDays(-back).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        List<string> All() => new() { "Fajr", "Dhuhr", "Asr", "Maghrib", "Isha" };
        return new()
        {
            [K(0)] = new() { "Fajr", "Dhuhr" }, [K(1)] = All(), [K(2)] = new() { "Fajr", "Asr", "Isha" },
            [K(3)] = All(), [K(5)] = new() { "Maghrib" }, [K(6)] = All(),
        };
    }
}
