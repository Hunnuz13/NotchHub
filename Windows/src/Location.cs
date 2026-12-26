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
        if (Demo.Active) return;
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
        if (Demo.Active) return Demo.Location;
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

    /// Looks up "City" or "City, Country" (in English or Arabic) with the free Open-Meteo geocoding service.
    public static async Task<ResolvedLocation?> FindCityAsync(string query)
    {
        // "Cairo, Egypt", "القاهرة، مصر" or just "Cairo"
        var parts = query.Split(new[] { ',', '،' }, 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return null;
        string name = parts[0], country = parts.Length > 1 ? parts[1] : "";
        // Search in the language the name is typed in; the service only matches names in that language
        bool typedArabic = query.Any(c => c >= '\u0600' && c <= '\u06FF');
        string searchLang = typedArabic ? "ar" : "en", showLang = Lang.IsArabic ? "ar" : "en";
        try
        {
            // "المدينة المنورة" is not known as a whole, but "المدينة" is: drop words from the end until a name is found
            var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
            var list = new System.Collections.Generic.List<JsonElement>();
            while (true)
            {
                var url = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(string.Join(' ', words))}&count=20&language={searchLang}&format=json";
                using var doc = JsonDocument.Parse(await Http.GetStringAsync(url));
                if (doc.RootElement.TryGetProperty("results", out var results))
                    list = results.EnumerateArray().Select(r => r.Clone()).ToList();
                if (list.Count > 0 || words.Count < 2) break;
                words.RemoveAt(words.Count - 1);
            }
            if (list.Count == 0) return null;

            static string Str(JsonElement e, string key) =>
                e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
            static long Population(JsonElement e) =>
                e.TryGetProperty("population", out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt64() : 0;

            if (country.Length > 0)
            {
                var inCountry = list.Where(r => Str(r, "country").Contains(country, StringComparison.OrdinalIgnoreCase) ||
                                                country.Contains(Str(r, "country"), StringComparison.OrdinalIgnoreCase) && Str(r, "country").Length > 0 ||
                                                string.Equals(Str(r, "country_code"), country, StringComparison.OrdinalIgnoreCase)).ToList();
                if (inCountry.Count > 0) list = inCountry;
            }
            // The biggest matching city ("Mecca" is Mecca in Saudi Arabia, not the town in the US)
            var pick = list.OrderByDescending(Population).First();

            string city = Str(pick, "name"), ctry = Str(pick, "country");
            // Show the name in the app language
            if (showLang != searchLang && pick.TryGetProperty("id", out var id))
            {
                try
                {
                    using var local = JsonDocument.Parse(await Http.GetStringAsync(
                        $"https://geocoding-api.open-meteo.com/v1/get?id={id.GetRawText()}&language={showLang}"));
                    city = Str(local.RootElement, "name") is { Length: > 0 } c ? c : city;
                    ctry = Str(local.RootElement, "country") is { Length: > 0 } k ? k : ctry;
                }
                catch { }
            }
            if (city.Length == 0) city = name;
            return new ResolvedLocation(pick.GetProperty("latitude").GetDouble(), pick.GetProperty("longitude").GetDouble(),
                                        ctry.Length > 0 ? $"{city}{(Lang.IsArabic ? "، " : ", ")}{ctry}" : city);
        }
        catch { return null; }
    }
}
