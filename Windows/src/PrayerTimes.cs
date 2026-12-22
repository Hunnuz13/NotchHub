using System;
using System.Collections.Generic;
using System.Linq;

namespace NotchHub;

public enum CalcMethod { MWL, ISNA, Egypt, Makkah, Karachi, Gulf, Kuwait, Qatar, Singapore, France, Russia, Morocco, Tehran, Jafari }

public enum Prayer { Fajr, Sunrise, Dhuhr, Asr, Maghrib, Isha }

public static class PrayerInfo
{
    /// The name in the app language
    public static string Name(this Prayer p) => Lang.IsArabic ? p.Arabic() : p.ToString();
    public static string EnglishName(this Prayer p) => p.ToString();

    public static string Arabic(this Prayer p) => p switch
    {
        Prayer.Fajr => "الفجر",
        Prayer.Sunrise => "الشروق",
        Prayer.Dhuhr => "الظهر",
        Prayer.Asr => "العصر",
        Prayer.Maghrib => "المغرب",
        _ => "العشاء",
    };

    /// A symbol from the Segoe UI Symbol font
    public static string Glyph(this Prayer p) => p switch
    {
        Prayer.Fajr => "\U0001F305",
        Prayer.Sunrise => "\U0001F304",
        Prayer.Dhuhr => "\u2600",
        Prayer.Asr => "\u26C5",
        Prayer.Maghrib => "\U0001F307",
        _ => "\U0001F319",
    };

    public static string Title(this CalcMethod m) => L(EnglishTitle(m));

    static string EnglishTitle(CalcMethod m) => m switch
    {
        CalcMethod.MWL => "Muslim World League",
        CalcMethod.ISNA => "ISNA (North America)",
        CalcMethod.Egypt => "Egyptian General Authority",
        CalcMethod.Makkah => "Umm al-Qura, Makkah",
        CalcMethod.Karachi => "University of Islamic Sciences, Karachi",
        CalcMethod.Gulf => "Gulf Region (Dubai)",
        CalcMethod.Kuwait => "Kuwait",
        CalcMethod.Qatar => "Qatar",
        CalcMethod.Singapore => "Singapore / Malaysia",
        CalcMethod.France => "UOIF (France)",
        CalcMethod.Russia => "Spiritual Administration of Muslims of Russia",
        CalcMethod.Morocco => "Morocco",
        CalcMethod.Tehran => "Institute of Geophysics, Tehran",
        _ => "Shia Ithna-Ashari (Jafari)",
    };

    /// fajr angle, isha angle (null when isha is a fixed delay), isha minutes after maghrib, maghrib angle (null = sunset)
    /// Umm al-Qura moves Isha from 90 to 120 minutes after Maghrib in Ramadan. Qatar also uses a fixed delay, but keeps 90.
    public static (double fajr, double? isha, double ishaMinutes, double? maghrib) Params(this CalcMethod m, bool ramadan) => m switch
    {
        CalcMethod.MWL => (18, 17, 0, null),
        CalcMethod.ISNA => (15, 15, 0, null),
        CalcMethod.Egypt => (19.5, 17.5, 0, null),
        CalcMethod.Makkah => (18.5, null, ramadan ? 120 : 90, null),
        CalcMethod.Karachi => (18, 18, 0, null),
        CalcMethod.Gulf => (18.2, 18.2, 0, null),
        CalcMethod.Kuwait => (18, 17.5, 0, null),
        CalcMethod.Qatar => (18, null, 90, null),
        CalcMethod.Singapore => (20, 18, 0, null),
        CalcMethod.France => (12, 12, 0, null),
        CalcMethod.Russia => (16, 15, 0, null),
        CalcMethod.Morocco => (19, 17, 0, null),
        CalcMethod.Tehran => (17.7, 14, 0, 4.5),
        _ => (16, 14, 0, 4),
    };
}

/// Astronomical prayer time calculation (the same formulas as the open PrayTimes algorithm and the Mac app).
public static class PrayerCalculator
{
    static double Rad(double d) => d * Math.PI / 180;
    static double Deg(double r) => r * 180 / Math.PI;
    static double DSin(double d) => Math.Sin(Rad(d));
    static double DCos(double d) => Math.Cos(Rad(d));
    static double DTan(double d) => Math.Tan(Rad(d));
    static double DArcSin(double x) => Deg(Math.Asin(x));
    static double DArcCos(double x) => Deg(Math.Acos(x));
    static double DArcTan2(double y, double x) => Deg(Math.Atan2(y, x));
    static double DArcCot(double x) => Deg(Math.Atan(1 / x));
    static double FixAngle(double a) => a - 360 * Math.Floor(a / 360);
    static double FixHour(double a) => a - 24 * Math.Floor(a / 24);
    static double TimeDiff(double a, double b) => FixHour(b - a);

    static double Julian(int year, int month, int day)
    {
        double y = year, m = month;
        if (m <= 2) { y -= 1; m += 12; }
        double a = Math.Floor(y / 100);
        double b = 2 - a + Math.Floor(a / 4);
        return Math.Floor(365.25 * (y + 4716)) + Math.Floor(30.6001 * (m + 1)) + day + b - 1524.5;
    }

    static (double decl, double eqt) SunPosition(double jd)
    {
        double d = jd - 2451545.0;
        double g = FixAngle(357.529 + 0.98560028 * d);
        double q = FixAngle(280.459 + 0.98564736 * d);
        double l = FixAngle(q + 1.915 * DSin(g) + 0.020 * DSin(2 * g));
        double e = 23.439 - 0.00000036 * d;
        double ra = FixHour(DArcTan2(DCos(e) * DSin(l), DCos(l)) / 15);
        return (DArcSin(DSin(e) * DSin(l)), q / 15 - ra);
    }

    /// `hijriOffset` is the user's Hijri date adjustment: it decides which days are Ramadan.
    public static Dictionary<Prayer, DateTime> Times(DateTime date, double lat, double lon, CalcMethod method, bool hanafi, int hijriOffset)
    {
        var start = date.Date;
        double jDate = Julian(start.Year, start.Month, start.Day) - lon / (15 * 24);
        double tzHours = TimeZoneInfo.Local.GetUtcOffset(start.AddHours(12)).TotalHours;
        var p = method.Params(new HijriDate(date, hijriOffset).IsRamadan);
        double asrFactor = hanafi ? 2 : 1;

        double MidDay(double t) => FixHour(12 - SunPosition(jDate + t).eqt);
        double SunAngleTime(double angle, double t, bool ccw = false)
        {
            double decl = SunPosition(jDate + t).decl;
            double noon = MidDay(t);
            double v = DArcCos((-DSin(angle) - DSin(decl) * DSin(lat)) / (DCos(decl) * DCos(lat))) / 15;
            return noon + (ccw ? -v : v);
        }
        double AsrTime(double t)
        {
            double decl = SunPosition(jDate + t).decl;
            double angle = -DArcCot(asrFactor + DTan(Math.Abs(lat - decl)));
            return SunAngleTime(angle, t);
        }

        double fajr = 5, sunrise = 6, dhuhr = 12, asr = 13, sunset = 18, maghrib = 18, isha = 18;
        for (int i = 0; i < 2; i++)
        {
            fajr = SunAngleTime(p.fajr, fajr / 24, true);
            sunrise = SunAngleTime(0.833, sunrise / 24, true);
            dhuhr = MidDay(dhuhr / 24);
            asr = AsrTime(asr / 24);
            sunset = SunAngleTime(0.833, sunset / 24);
            maghrib = p.maghrib is double ma ? SunAngleTime(ma, maghrib / 24) : sunset;
            isha = p.isha is double ia ? SunAngleTime(ia, isha / 24) : maghrib;
        }

        double shift = tzHours - lon / 15;
        fajr += shift; sunrise += shift; dhuhr += shift; asr += shift;
        sunset += shift; maghrib += shift; isha += shift;

        // High-latitude safety (angle-based rule)
        double night = TimeDiff(sunset, sunrise);
        if (!double.IsNaN(night))
        {
            double fajrPortion = p.fajr / 60 * night;
            if (double.IsNaN(fajr) || TimeDiff(fajr, sunrise) > fajrPortion) fajr = sunrise - fajrPortion;
            if (p.isha is double ia)
            {
                double portion = ia / 60 * night;
                if (double.IsNaN(isha) || TimeDiff(sunset, isha) > portion) isha = sunset + portion;
            }
            if (p.maghrib is double ma)
            {
                double portion = ma / 60 * night;
                if (double.IsNaN(maghrib) || TimeDiff(sunset, maghrib) > portion) maghrib = sunset + portion;
            }
        }
        if (p.isha == null) isha = maghrib + p.ishaMinutes / 60;

        var result = new Dictionary<Prayer, DateTime>();
        foreach (var (prayer, hours) in new[] { (Prayer.Fajr, fajr), (Prayer.Sunrise, sunrise), (Prayer.Dhuhr, dhuhr),
                                                (Prayer.Asr, asr), (Prayer.Maghrib, maghrib), (Prayer.Isha, isha) })
        {
            if (double.IsFinite(hours)) result[prayer] = start.AddMinutes(Math.Round(hours * 60));
        }
        return result;
    }
}

public sealed record ResolvedLocation(double Latitude, double Longitude, string Name);

public sealed class PrayerSchedule
{
    public Dictionary<Prayer, DateTime> Today { get; }
    public Prayer Next { get; }
    public DateTime NextTime { get; }

    public PrayerSchedule(DateTime now, ResolvedLocation loc, AppSettings s)
    {
        Today = PrayerCalculator.Times(now, loc.Latitude, loc.Longitude, s.Method, s.HanafiAsr, s.HijriOffset);
        var upcoming = Enum.GetValues<Prayer>().Where(p => p != Prayer.Sunrise)
            .Where(p => Today.TryGetValue(p, out var t) && t > now).Cast<Prayer?>().FirstOrDefault();
        if (upcoming is Prayer n) { Next = n; NextTime = Today[n]; }
        else
        {
            var t = PrayerCalculator.Times(now.AddDays(1), loc.Latitude, loc.Longitude, s.Method, s.HanafiAsr, s.HijriOffset);
            Next = Prayer.Fajr;
            NextTime = t.TryGetValue(Prayer.Fajr, out var f) ? f : now.AddDays(1);
        }
    }

    public static string Countdown(DateTime now, DateTime target)
    {
        int s = Math.Max(0, (int)(target - now).TotalSeconds);
        int h = s / 3600, m = s % 3600 / 60;
        if (h > 0) return Lang.HM(h, m);
        if (m > 0) return Lang.Min(m);
        return Lang.Sec(s);
    }
}
