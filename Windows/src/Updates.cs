using System;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace NotchHub;

/// Checks NotchHub's GitHub releases for a newer version.
public sealed class UpdateChecker
{
    public static UpdateChecker Shared { get; } = new();
    public event Action? Changed;

    public enum Status { Idle, Checking, UpToDate, Available, Failed }

    public Status State { get; private set; } = Status.Idle;
    /// The newer version, its download and its release page, when one is available
    public string LatestVersion { get; private set; } = "";
    public string DownloadUrl { get; private set; } = "";
    public string PageUrl { get; private set; } = "";

    const string Repository = "Hunnuz13/NotchHub";
    static readonly HttpClient Http = CreateClient();

    static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("NotchHub");
        c.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return c;
    }

    public static string CurrentVersion
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            return v == null ? "0" : $"{v.Major}.{v.Minor}.{Math.Max(0, v.Build)}";
        }
    }

    /// The download for this PC: the ARM64 build on ARM PCs, otherwise x64.
    static string AssetName =>
        RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "NotchHub-Windows-arm64.zip" : "NotchHub-Windows-x64.zip";

    public async void Check()
    {
        if (State == Status.Checking) return;
        Set(Status.Checking);
        try
        {
            var json = await Http.GetStringAsync($"https://api.github.com/repos/{Repository}/releases/latest");
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var tag = root.GetProperty("tag_name").GetString() ?? "";
            var latest = tag.TrimStart('v', 'V');
            if (!IsNewer(latest, CurrentVersion)) { Set(Status.UpToDate); return; }
            PageUrl = root.GetProperty("html_url").GetString() ?? "";
            DownloadUrl = PageUrl;
            if (root.TryGetProperty("assets", out var assets))
                foreach (var a in assets.EnumerateArray())
                    if (a.GetProperty("name").GetString() == AssetName)
                        DownloadUrl = a.GetProperty("browser_download_url").GetString() ?? PageUrl;
            LatestVersion = latest;
            Set(Status.Available);
        }
        catch
        {
            Set(Status.Failed);
        }
    }

    void Set(Status s)
    {
        State = s;
        Changed?.Invoke();
    }

    /// Compares versions such as "1.10.0" and "1.9.2" number by number.
    public static bool IsNewer(string a, string b)
    {
        static int[] Parts(string s) => s.Split('.').Select(p => int.TryParse(new string(p.TakeWhile(char.IsDigit).ToArray()), out var n) ? n : 0).ToArray();
        var x = Parts(a); var y = Parts(b);
        for (int i = 0; i < Math.Max(x.Length, y.Length); i++)
        {
            int l = i < x.Length ? x[i] : 0, r = i < y.Length ? y[i] : 0;
            if (l != r) return l > r;
        }
        return false;
    }
}
