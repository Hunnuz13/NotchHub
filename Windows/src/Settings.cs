using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Win32;

namespace NotchHub;

public enum AppTheme { System, Light, Dark }
public enum TempUnit { Celsius, Fahrenheit }
public enum CalendarSystem { Gregorian, Hijri }

public static class Paths
{
    public static string Data
    {
        get
        {
            var p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NotchHub");
            Directory.CreateDirectory(p);
            return p;
        }
    }
}

/// All settings, saved as JSON in %APPDATA%\NotchHub\settings.json.
public sealed class AppSettings
{
    public static AppSettings S { get; } = Load();
    public static event Action? Changed;

    public AppLanguage Language { get; set; } = AppLanguage.System;
    public AppTheme Theme { get; set; } = AppTheme.System;
    public TempUnit TempUnit { get; set; } = TempUnit.Celsius;
    public CalcMethod Method { get; set; } = CalcMethod.MWL;
    public bool HanafiAsr { get; set; }
    public bool UseManualLocation { get; set; }
    public double ManualLatitude { get; set; }
    public double ManualLongitude { get; set; }
    public string ManualCity { get; set; } = "";
    public double? LastLatitude { get; set; }
    public double? LastLongitude { get; set; }
    public int HistoryLimit { get; set; } = 50;
    public bool RemindersEnabled { get; set; } = true;
    public AthanVoice AthanVoice { get; set; } = AthanVoice.Makkah;
    public Dictionary<Prayer, AlertMode> PrayerAlerts { get; set; } = new();
    public double AthanVolume { get; set; } = 0.8;
    public int ReminderMinutes { get; set; } = 10;
    public int HijriOffset { get; set; }
    public CalendarSystem CalendarMode { get; set; } = CalendarSystem.Gregorian;
    public DateTime? LastUnplugDate { get; set; }
    public int LastUnplugPercent { get; set; }

    /// Five prayers default to the Athan; sunrise defaults to off.
    public AlertMode AlertModeFor(Prayer p) =>
        PrayerAlerts.TryGetValue(p, out var m) ? m : (p == Prayer.Sunrise ? AlertMode.Off : AlertMode.Athan);

    public void CycleAlertMode(Prayer p)
    {
        var choices = AlertModes.Choices(p);
        int i = Array.IndexOf(choices, AlertModeFor(p));
        PrayerAlerts[p] = choices[(i + 1 + choices.Length) % choices.Length];
        Save();
    }

    public string FormatTemp(double celsius)
    {
        double v = TempUnit == TempUnit.Celsius ? celsius : celsius * 9 / 5 + 32;
        return $"{Math.Round(v)}°";
    }

    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    static string FilePath => Path.Combine(Paths.Data, "settings.json");

    static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Json) ?? new AppSettings();
        }
        catch { /* a damaged file falls back to defaults */ }
        return new AppSettings();
    }

    public void Save()
    {
        try { File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Json)); } catch { }
        Changed?.Invoke();
    }

    // --- Start with Windows (stored by Windows, not in the JSON file) ---
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static bool StartWithWindows
    {
        get
        {
            using var k = Registry.CurrentUser.OpenSubKey(RunKey);
            return k?.GetValue("NotchHub") is string;
        }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) k.SetValue("NotchHub", $"\"{Environment.ProcessPath}\"");
            else k.DeleteValue("NotchHub", false);
        }
    }
}
