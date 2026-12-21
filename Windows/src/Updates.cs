using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace NotchHub;

/// Checks NotchHub's GitHub releases for a newer version, and installs it.
public sealed class UpdateChecker
{
    public static UpdateChecker Shared { get; } = new();
    public event Action? Changed;
    /// Raised a few times a second while downloading
    public event Action? Progressed;

    public enum Status { Idle, Checking, UpToDate, Downloading, Installing, Failed, InstallFailed }

    public Status State { get; private set; } = Status.Idle;
    public bool IsBusy => State is Status.Checking or Status.Downloading or Status.Installing;
    /// How much is downloaded, 0–1, and the same in words with the time left
    public double Progress { get; private set; }
    public string ProgressText { get; private set; } = "";
    /// The newer version and its release page, when there is one
    public string LatestVersion { get; private set; } = "";
    public string PageUrl { get; private set; } = "";

    const string Repository = "Hunnuz13/NotchHub";
    static readonly TimeSpan StallLimit = TimeSpan.FromSeconds(30);
    static readonly string Folder = Path.Combine(Path.GetTempPath(), "NotchHub-Update");
    static readonly HttpClient Http = CreateClient();
    CancellationTokenSource? cancel;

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

    /// The setup for this PC: ARM64 on ARM PCs, otherwise x64.
    static string AssetName => $"NotchHub-Setup-{(RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "arm64" : "x64")}.exe";

    /// Looks for a newer version and, if there is one, downloads and installs it. NotchHub then starts again by itself.
    public async void Check()
    {
        if (IsBusy) return;
        Set(Status.Checking);
        string url, digest;
        try
        {
            var json = await Http.GetStringAsync($"https://api.github.com/repos/{Repository}/releases/latest");
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var latest = (root.GetProperty("tag_name").GetString() ?? "").TrimStart('v', 'V');
            if (!IsNewer(latest, CurrentVersion)) { Set(Status.UpToDate); return; }
            LatestVersion = latest;
            PageUrl = root.GetProperty("html_url").GetString() ?? "";
            var asset = root.GetProperty("assets").EnumerateArray().FirstOrDefault(a => a.GetProperty("name").GetString() == AssetName);
            // The release is still being put together
            if (asset.ValueKind == JsonValueKind.Undefined) { Set(Status.InstallFailed); return; }
            url = asset.GetProperty("browser_download_url").GetString() ?? "";
            digest = asset.TryGetProperty("digest", out var d) ? d.GetString() ?? "" : "";
        }
        catch { Set(Status.Failed); return; }

        cancel = new CancellationTokenSource();
        Progress = 0; ProgressText = "";
        Set(Status.Downloading);
        try
        {
            var setup = await DownloadAsync(url, digest, cancel.Token);
            Set(Status.Installing);
            await InstallAsync(setup);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested) { Set(Status.Idle); return; }
        catch { }
        // The setup closes NotchHub, so getting here means that it did not install
        Set(Status.InstallFailed);
    }

    public void Cancel() => cancel?.Cancel();

    async Task<string> DownloadAsync(string url, string digest, CancellationToken token)
    {
        CleanUp();
        Directory.CreateDirectory(Folder);
        var path = Path.Combine(Folder, AssetName);
        // Gives up when nothing arrives for a while
        using var stall = CancellationTokenSource.CreateLinkedTokenSource(token);
        stall.CancelAfter(StallLimit);
        using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, stall.Token);
        response.EnsureSuccessStatusCode();
        long total = response.Content.Headers.ContentLength ?? 0, done = 0;
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var clock = Stopwatch.StartNew();
        var shown = TimeSpan.Zero;
        await using (var from = await response.Content.ReadAsStreamAsync(stall.Token))
        await using (var to = File.Create(path))
        {
            var buffer = new byte[128 * 1024];
            int n;
            while ((n = await from.ReadAsync(buffer, stall.Token)) > 0)
            {
                stall.CancelAfter(StallLimit);
                sha.AppendData(buffer, 0, n);
                await to.WriteAsync(buffer.AsMemory(0, n), stall.Token);
                done += n;
                if (total <= 0 || clock.Elapsed - shown < TimeSpan.FromMilliseconds(200)) continue;
                shown = clock.Elapsed;
                Progress = (double)done / total;
                ProgressText = Describe(done, total, clock.Elapsed.TotalSeconds);
                Progressed?.Invoke();
            }
        }
        // Only a complete, unchanged file is ever run
        if (total > 0 && done != total) throw new IOException("Incomplete download");
        if (!digest.Equals("sha256:" + Convert.ToHexString(sha.GetHashAndReset()), StringComparison.OrdinalIgnoreCase))
            throw new IOException("The download does not match the release");
        return path;
    }

    /// "12 of 82 MB · about 20 sec left"
    static string Describe(long done, long total, double seconds)
    {
        var text = L("{0} of {1} MB", (done / 1048576).ToString(), (total / 1048576).ToString());
        if (seconds < 1.5 || done == 0) return text;
        int left = (int)Math.Ceiling(seconds * (total - done) / done);
        return text + " · " + (left >= 90 ? L("about {0} min left", ((left + 30) / 60).ToString()) : L("about {0} sec left", left.ToString()));
    }

    /// Runs the setup over this copy without any windows; it closes NotchHub and starts the new version.
    /// A copy that was never installed (from the zip) gets the normal setup windows instead.
    static async Task InstallAsync(string setup)
    {
        bool installed = File.Exists(Path.Combine(AppContext.BaseDirectory, "unins000.exe"));
        var args = installed ? "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /UPDATED=1" : "";
        using var p = Process.Start(new ProcessStartInfo(setup, args) { UseShellExecute = true });
        if (p != null) await p.WaitForExitAsync();
    }

    /// Removes the setup left over from an earlier update.
    public static void CleanUp()
    {
        try { if (Directory.Exists(Folder)) Directory.Delete(Folder, true); } catch { }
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
