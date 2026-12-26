using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace NotchHub;

/// Which of the five daily prayers were prayed on each day, saved in %APPDATA%\NotchHub\salah.json.
/// Each prayer is 20% of the day; Sunrise is not a prayer and is not counted.
public static class SalahLog
{
    public static readonly Prayer[] Prayers = { Prayer.Fajr, Prayer.Dhuhr, Prayer.Asr, Prayer.Maghrib, Prayer.Isha };
    public static event Action? Changed;

    static string FilePath => Path.Combine(Paths.Data, "salah.json");
    /// "2026-12-25" → ["Fajr", "Dhuhr"]
    static readonly Dictionary<string, List<string>> days = Load();

    static Dictionary<string, List<string>> Load()
    {
        if (Demo.Active) return Demo.Salah();
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Dictionary<string, List<string>>>(File.ReadAllText(FilePath)) ?? new();
        }
        catch { /* a damaged file starts empty */ }
        return new();
    }

    /// Always the Gregorian date, whatever calendar Windows shows
    static string Key(DateTime day) => day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public static bool IsDone(Prayer p, DateTime day) => days.TryGetValue(Key(day), out var l) && l.Contains(p.ToString());

    public static int Count(DateTime day) => Prayers.Count(p => IsDone(p, day));

    public static void Toggle(Prayer p, DateTime day)
    {
        if (!Prayers.Contains(p)) return;
        var k = Key(day);
        if (!days.TryGetValue(k, out var list)) days[k] = list = new();
        if (!list.Remove(p.ToString())) list.Add(p.ToString());
        if (list.Count == 0) days.Remove(k);
        if (!Demo.Active) try { File.WriteAllText(FilePath, JsonSerializer.Serialize(days)); } catch { }
        Changed?.Invoke();
    }

    /// A prayer can be ticked once its time has come: any time on a past day, after its time today, never ahead.
    public static bool CanTick(Prayer p, DateTime day, DateTime? time, DateTime now)
    {
        if (!Prayers.Contains(p)) return false;
        if (day.Date < now.Date) return true;
        if (day.Date > now.Date) return false;
        return time is DateTime t && t <= now;
    }
}
