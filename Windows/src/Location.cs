using System;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Windows.Devices.Geolocation;

namespace NotchHub;

/// Finds the PC's location with Windows location services, or uses a city chosen in Settings.
public sealed class LocationService
{
    public static LocationService Shared { get; } = new();
    public event Action? Changed;

    public double? Latitude { get; private set; }
    public double? Longitude { get; private set; }
    public string Status { get; private set; } = "";
    /// Location access is turned off for this PC or for desktop apps
    public bool Denied { get; private set; }

    DateTime? lastUpdate;
    bool busy;

    LocationService()
    {
        var s = AppSettings.S;
        if (s.LastLatitude is double lat && s.LastLongitude is double lon) { Latitude = lat; Longitude = lon; }
    }

    public async void Start(bool force = false)
    {
        if (busy) return;
        if (!force && lastUpdate is DateTime t && DateTime.Now - t < TimeSpan.FromMinutes(30)) return;
        busy = true;
        try
        {
            Status = "Finding your location…";
            Changed?.Invoke();
            var access = await Geolocator.RequestAccessAsync();
            if (access != GeolocationAccessStatus.Allowed)
            {
                Denied = true;
                Status = Latitude == null
                    ? "Location access is off. Turn it on in Windows Settings, or choose a city."
                    : "Location access is off, so times use your last known place.";
                return;
            }
            Denied = false;
            var geo = new Geolocator { DesiredAccuracy = PositionAccuracy.Default };
            var pos = await geo.GetGeopositionAsync(TimeSpan.FromMinutes(30), TimeSpan.FromSeconds(20));
            Latitude = pos.Coordinate.Point.Position.Latitude;
            Longitude = pos.Coordinate.Point.Position.Longitude;
            lastUpdate = DateTime.Now;
            Status = "";
            AppSettings.S.LastLatitude = Latitude;
            AppSettings.S.LastLongitude = Longitude;
            AppSettings.S.Save();
        }
        catch
        {
            Status = Latitude == null ? "Could not find your location. You can choose a city in Settings." : "";
        }
        finally
        {
            busy = false;
            Changed?.Invoke();
        }
    }

    public static void OpenPrivacySettings() => OpenUri("ms-settings:privacy-location");

    public static void OpenUri(string uri)
    {
        try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); } catch { }
    }

    public static ResolvedLocation? Resolved()
    {
        var s = AppSettings.S;
        if (s.UseManualLocation)
        {
            if (s.ManualLatitude == 0 && s.ManualLongitude == 0) return null;
            return new ResolvedLocation(s.ManualLatitude, s.ManualLongitude, s.ManualCity.Length > 0 ? s.ManualCity : L("Custom location"));
        }
        var l = Shared;
        return l.Latitude is double lat && l.Longitude is double lon ? new ResolvedLocation(lat, lon, L("Current location")) : null;
    }

    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    /// Looks up "City" or "City, Country" with the free Open-Meteo geocoding service.
    public static async Task<ResolvedLocation?> FindCityAsync(string query)
    {
        var parts = query.Split(',', 2, StringSplitOptions.TrimEntries);
        string name = parts[0], country = parts.Length > 1 ? parts[1] : "";
        var url = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(name)}&count=10&language={(Lang.IsArabic ? "ar" : "en")}&format=json";
        try
        {
            using var doc = JsonDocument.Parse(await Http.GetStringAsync(url));
            if (!doc.RootElement.TryGetProperty("results", out var results)) return null;
            var list = results.EnumerateArray().ToList();
            var pick = list.FirstOrDefault(r => country.Length > 0 &&
                ((r.TryGetProperty("country", out var c) && c.GetString()!.Contains(country, StringComparison.OrdinalIgnoreCase)) ||
                 (r.TryGetProperty("country_code", out var cc) && string.Equals(cc.GetString(), country, StringComparison.OrdinalIgnoreCase))));
            if (pick.ValueKind == JsonValueKind.Undefined) pick = list.FirstOrDefault();
            if (pick.ValueKind == JsonValueKind.Undefined) return null;
            string city = pick.GetProperty("name").GetString() ?? name;
            string ctry = pick.TryGetProperty("country", out var cn) ? cn.GetString() ?? "" : "";
            return new ResolvedLocation(pick.GetProperty("latitude").GetDouble(), pick.GetProperty("longitude").GetDouble(),
                                        ctry.Length > 0 ? $"{city}{(Lang.IsArabic ? "، " : ", ")}{ctry}" : city);
        }
        catch { return null; }
    }
}
