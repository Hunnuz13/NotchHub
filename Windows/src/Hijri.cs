using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NotchHub;

/// A date in the Umm al-Qura Hijri calendar, optionally moved by whole days for local moon sighting.
public readonly struct HijriDate
{
    public int Day { get; }
    public int Month { get; }
    public int Year { get; }

    static readonly UmAlQuraCalendar Uq = new();
    static readonly HijriCalendar Fallback = new();

    public static readonly string[] MonthsEnglish = { "Muharram", "Safar", "Rabi al-Awwal", "Rabi al-Thani", "Jumada al-Ula", "Jumada al-Akhirah",
                                                      "Rajab", "Sha'ban", "Ramadan", "Shawwal", "Dhu al-Qa'dah", "Dhu al-Hijjah" };
    public static readonly string[] MonthsArabic = { "محرم", "صفر", "ربيع الأول", "ربيع الآخر", "جمادى الأولى", "جمادى الآخرة",
                                                     "رجب", "شعبان", "رمضان", "شوال", "ذو القعدة", "ذو الحجة" };
    public static readonly string[] MonthsShort = { "Muh.", "Saf.", "Rab. I", "Rab. II", "Jum. I", "Jum. II",
                                                    "Rajab", "Sha.", "Ram.", "Shaw.", "Dhul-Q.", "Dhul-H." };
    static readonly string[] WeekdaysArabic = { "الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت" };

    public HijriDate(DateTime date, int offset = 0)
    {
        var d = date.Date.AddDays(offset);
        Calendar c = d >= Uq.MinSupportedDateTime && d <= Uq.MaxSupportedDateTime ? Uq : Fallback;
        Day = c.GetDayOfMonth(d);
        Month = c.GetMonth(d);
        Year = c.GetYear(d);
    }

    public bool IsRamadan => Month == 9;
    public string MonthEnglish => MonthsEnglish[(Month - 1) % 12];
    public string MonthArabic => MonthsArabic[(Month - 1) % 12];
    public string MonthShort => MonthsShort[(Month - 1) % 12];
    public string English => $"{Day} {MonthEnglish} {Year} AH";

    /// Month names in the app language
    public static string[] MonthsLocal => Lang.IsArabic ? MonthsArabic : MonthsEnglish;
    public string MonthLocal => Lang.IsArabic ? MonthArabic : MonthEnglish;
    public string MonthShortLocal => Lang.IsArabic ? MonthArabic : MonthShort;
    /// "10 Rajab 1448 AH", or "10 رجب 1448 هـ" in Arabic (Western digits)
    public string Local => Lang.IsArabic ? $"{Day} {MonthArabic} {Year} هـ" : English;
    /// Both dates on one line, the app language first; the English date stays left-to-right inside Arabic
    public string BothLanguages => Lang.IsArabic ? $"{Local}  ·  \u2066{English}\u2069" : $"{English}  ·  {Arabic}";
    public string Arabic => $"{ArabicDigits(Day)} {MonthArabic} {ArabicDigits(Year)} هـ";

    public static string WeekdayArabic(DateTime d) => WeekdaysArabic[(int)d.DayOfWeek];

    public static string ArabicDigits(int n) =>
        new(n.ToString(CultureInfo.InvariantCulture).Select(c => char.IsDigit(c) ? (char)('٠' + (c - '0')) : c).ToArray());

    /// First Gregorian day of a Hijri month (after the user's adjustment) and its length.
    public static (DateTime start, int days) MonthSpan(int year, int month, int offset)
    {
        var first = Uq.ToDateTime(year, month, 1, 0, 0, 0, 0);
        return (first.AddDays(-offset), Uq.GetDaysInMonth(year, month));
    }

    public const int MinYear = 1320, MaxYear = 1499;
}

/// One month of the chosen calendar, as the Gregorian dates it covers.
public sealed class MonthModel
{
    public int Index { get; }   // year * 12 + (month - 1), in the chosen calendar
    public List<DateTime> Days { get; } = new();
    public string Title { get; }
    public string Subtitle { get; }
    public int Year => Index / 12;
    public int Month => Index % 12 + 1;

    public static int IndexOf(DateTime d, CalendarSystem sys, int offset)
    {
        if (sys == CalendarSystem.Gregorian) return d.Year * 12 + d.Month - 1;
        var h = new HijriDate(d, offset);
        return h.Year * 12 + h.Month - 1;
    }

    /// Keeps navigation inside the years the calendars support.
    public static int Clamp(int index, CalendarSystem sys) => sys == CalendarSystem.Gregorian
        ? Math.Clamp(index, 1901 * 12, 2076 * 12 + 11)
        : Math.Clamp(index, HijriDate.MinYear * 12, HijriDate.MaxYear * 12 + 11);

    public MonthModel(int index, CalendarSystem sys, int offset)
    {
        Index = Clamp(index, sys);
        int y = Year, m = Month;
        DateTime start; int count;
        if (sys == CalendarSystem.Gregorian) { start = new DateTime(y, m, 1); count = DateTime.DaysInMonth(y, m); }
        else (start, count) = HijriDate.MonthSpan(y, m, offset);
        for (int i = 0; i < count; i++) Days.Add(start.AddDays(i));

        var first = Days[0]; var last = Days[^1];
        var fmt = CultureInfo.CurrentCulture.DateTimeFormat;
        if (sys == CalendarSystem.Gregorian)
        {
            Title = $"{fmt.GetMonthName(m)} {y}";
            var a = new HijriDate(first, offset); var b = new HijriDate(last, offset);
            Subtitle = a.Month == b.Month ? $"{a.MonthEnglish} {a.Year}"
                : a.Year == b.Year ? $"{a.MonthShort} – {b.MonthShort} {b.Year}"
                : $"{a.MonthShort} {a.Year} – {b.MonthShort} {b.Year}";
        }
        else
        {
            Title = $"{HijriDate.MonthsEnglish[m - 1]} {y}";
            string S(DateTime d) => fmt.GetAbbreviatedMonthName(d.Month);
            Subtitle = first.Month == last.Month ? $"{S(first)} {first.Year}"
                : first.Year == last.Year ? $"{S(first)} – {S(last)} {last.Year}"
                : $"{S(first)} {first.Year} – {S(last)} {last.Year}";
        }
    }
}
