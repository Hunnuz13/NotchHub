using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Windows.Media.Control;

namespace NotchHub;

/// What one player is playing (a video in a browser tab, Spotify, VLC…).
public sealed record NowPlayingInfo(string Title, string Artist, string App, bool Playing, double Duration, double Elapsed,
                                    DateTime Timestamp, double Rate, bool CanPlayPause, bool CanSeek)
{
    /// Seconds played now; Duration 0 means the length is unknown (for example a live stream)
    public double Position(DateTime now)
    {
        double p = Elapsed;
        if (Playing) p += (now - Timestamp).TotalSeconds * (Rate > 0 ? Rate : 1);
        return Duration > 0 ? Math.Clamp(p, 0, Duration) : Math.Max(0, p);
    }
}

/// One row of the Now Playing card: a player Windows' media controls know (it shares its title),
/// or an app that only makes sound (WhatsApp voice notes, apps that share nothing).
public sealed class Player
{
    /// Set for players that share what they play
    public NowPlayingInfo? Info { get; internal set; }
    /// Set for apps that only make sound: the program's file
    public string? ExePath { get; internal set; }
    public string App { get; internal set; } = "";
    public bool Playing { get; internal set; }
    /// When it started playing, or was paused
    public DateTime Since { get; internal set; }
    /// A browser's video or sound, which NotchHub can play and pause; other apps can only be opened
    public bool Controllable { get; internal set; }

    internal GlobalSystemMediaTransportControlsSession? Session;
    internal TimeSpan StartOffset;
    internal DateTime LastHeard;
}

/// Reads Windows' media controls (the ones the volume flyout shows: one per app or browser tab) and the apps
/// that make sound, and sends Play/Pause and seeking to browsers.
public sealed class NowPlaying
{
    public static NowPlaying Shared { get; } = new();
    public event Action? Changed;

    /// False when Windows' media controls cannot be read
    public bool Available { get; private set; } = true;

    readonly List<Player> media = new();
    readonly List<Player> sound = new();
    GlobalSystemMediaTransportControlsSessionManager? manager;

    /// Browsers first, then everything else playing or paused: whatever plays first, the newest first
    public IReadOnlyList<Player> Players =>
        media.Where(p => p.Info != null).Concat(sound)
             .OrderByDescending(p => p.Controllable).ThenByDescending(p => p.Playing).ThenByDescending(p => p.Since).ToList();

    public async void Start()
    {
        if (Demo.Active) { media.AddRange(Demo.Players().Where(p => p.Info != null)); sound.AddRange(Demo.Players().Where(p => p.Info == null)); Raise(); return; }
        StartSoundWatch();
        if (manager != null) return;
        try
        {
            manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        }
        catch
        {
            Available = false;
            Raise();
            return;
        }
        manager.SessionsChanged += (_, _) => Application.Current?.Dispatcher.BeginInvoke(Attach);
        Attach();
    }

    // --- Players that share what they play ---

    void Attach()
    {
        IReadOnlyList<GlobalSystemMediaTransportControlsSession> sessions;
        try { sessions = manager?.GetSessions() ?? (IReadOnlyList<GlobalSystemMediaTransportControlsSession>)Array.Empty<GlobalSystemMediaTransportControlsSession>(); }
        catch { return; }
        var now = DateTime.Now;
        var old = media.ToList();
        foreach (var p in old) Unsubscribe(p);
        media.Clear();
        for (int i = 0; i < sessions.Count; i++)
        {
            var s = sessions[i];
            // Keep what was known about a player that is still there
            var p = old.FirstOrDefault(o => ReferenceEquals(o.Session, s)) ?? new Player { Since = now.AddMilliseconds(-i) };
            p.Session = s;
            s.MediaPropertiesChanged += OnMedia;
            s.PlaybackInfoChanged += OnPlayback;
            s.TimelinePropertiesChanged += OnTimeline;
            media.Add(p);
            _ = Refresh(p);
        }
        Raise();
    }

    void Unsubscribe(Player p)
    {
        if (p.Session is not { } s) return;
        try
        {
            s.MediaPropertiesChanged -= OnMedia;
            s.PlaybackInfoChanged -= OnPlayback;
            s.TimelinePropertiesChanged -= OnTimeline;
        }
        catch { }
    }

    void OnMedia(GlobalSystemMediaTransportControlsSession s, MediaPropertiesChangedEventArgs e) => RefreshSession(s);
    void OnPlayback(GlobalSystemMediaTransportControlsSession s, PlaybackInfoChangedEventArgs e) => RefreshSession(s);
    void OnTimeline(GlobalSystemMediaTransportControlsSession s, TimelinePropertiesChangedEventArgs e) => RefreshSession(s);

    void RefreshSession(GlobalSystemMediaTransportControlsSession s) =>
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            if (media.FirstOrDefault(p => ReferenceEquals(p.Session, s)) is { } p) _ = Refresh(p);
        });

    async Task Refresh(Player p)
    {
        var s = p.Session;
        if (s == null) return;
        NowPlayingInfo? info = null;
        TimeSpan offset = default;
        try
        {
            var props = await s.TryGetMediaPropertiesAsync();
            var playback = s.GetPlaybackInfo();
            var timeline = s.GetTimelineProperties();
            var status = playback.PlaybackStatus;
            bool active = status == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing
                          || status == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused;
            // Audio without a title (a sound file in a browser, many web players, voice notes) still shows
            if (props != null && (!string.IsNullOrWhiteSpace(props.Title) || active))
            {
                var controls = playback.Controls;
                double duration = Math.Max(0, (timeline.EndTime - timeline.StartTime).TotalSeconds);
                offset = timeline.StartTime;
                // Some players never fill in the time of the last update: then it is now
                var updated = timeline.LastUpdatedTime.LocalDateTime;
                var now = DateTime.Now;
                if (updated.Year < 2000 || updated > now.AddMinutes(1)) updated = now;
                info = new NowPlayingInfo(
                    string.IsNullOrWhiteSpace(props.Title) ? L("Untitled") : props.Title.Trim(), props.Artist?.Trim() ?? "", AppName(s.SourceAppUserModelId),
                    status == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
                    duration, Math.Max(0, (timeline.Position - timeline.StartTime).TotalSeconds), updated,
                    playback.PlaybackRate ?? 1,
                    controls.IsPlayPauseToggleEnabled || controls.IsPlayEnabled || controls.IsPauseEnabled,
                    duration > 0 && controls.IsPlaybackPositionEnabled);
            }
        }
        catch { /* the player went away while being read */ }
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            if (!media.Contains(p) || !ReferenceEquals(p.Session, s)) return;
            var before = p.Info;
            p.Info = info;
            p.StartOffset = offset;
            if (info != null)
            {
                p.App = info.App;
                p.Controllable = IsBrowser(s.SourceAppUserModelId, info.App);
                // A player moves up when it starts playing, and its place is kept while it plays
                if (before == null || before.Playing != info.Playing || (info.Playing && before.Title != info.Title)) p.Since = DateTime.Now;
                p.Playing = info.Playing;
            }
            Raise();
        });
    }

    void Raise() => Changed?.Invoke();

    public void PlayPause(Player p)
    {
        if (p.Controllable) PlayPauseMedia(p);
    }

    async void PlayPauseMedia(Player p)
    {
        var s = p.Session;
        if (s == null || p.Info is not { } c) return;
        bool pause = c.Playing;
        // Show the change right away; the player's next update confirms it
        var now = DateTime.Now;
        p.Info = c with { Playing = !pause, Elapsed = c.Position(now), Timestamp = now };
        p.Playing = !pause;
        p.Since = now;
        Raise();
        try
        {
            // Pause and Play are more reliable than Toggle where the player offers them
            bool done = pause ? await s.TryPauseAsync() : await s.TryPlayAsync();
            if (!done) await s.TryTogglePlayPauseAsync();
        }
        catch { }
    }

    public async void Seek(Player p, double seconds)
    {
        var s = p.Session;
        if (s == null || !p.Controllable || p.Info is not { CanSeek: true } c) return;
        double target = Math.Clamp(seconds, 0, c.Duration);
        p.Info = c with { Elapsed = target, Timestamp = DateTime.Now };
        Raise();
        try { await s.TryChangePlaybackPositionAsync((p.StartOffset + TimeSpan.FromSeconds(target)).Ticks); } catch { }
    }

    // --- Opening an app ---

    /// Brings the app forward: its window when it has one, else Windows starts (or shows) it
    public void Open(Player p)
    {
        try
        {
            var path = p.ExePath;
            var aumid = p.Session?.SourceAppUserModelId ?? "";
            var name = path != null ? System.IO.Path.GetFileNameWithoutExtension(path)
                     : System.IO.Path.GetFileNameWithoutExtension((aumid.Contains('!') ? aumid[(aumid.LastIndexOf('!') + 1)..] : aumid).Replace('\\', '/').Split('/')[^1]);
            if (name.Length > 0)
                foreach (var proc in System.Diagnostics.Process.GetProcessesByName(name))
                    if (proc.MainWindowHandle != IntPtr.Zero) { Native.BringForward(proc.MainWindowHandle); return; }
            if (path != null)
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
            else if (aumid.Length > 0)
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", "shell:AppsFolder\\" + aumid) { UseShellExecute = true });
        }
        catch { }
    }

    // --- Apps that only make sound ---

    Thread? soundThread;

    void StartSoundWatch()
    {
        if (soundThread != null) return;
        soundThread = new Thread(() =>
        {
            var me = Environment.ProcessId;
            while (true)
            {
                Dictionary<string, (string Name, bool Audible)>? apps = null;
                try { apps = SoundSessions.AppsWithSound(me); } catch { }
                if (apps != null) Application.Current?.Dispatcher.BeginInvoke(() => Merge(apps));
                Thread.Sleep(1500);
            }
        }) { IsBackground = true, Name = "NotchHub sound watch" };
        // Windows' audio sessions are read from a thread of their own
        soundThread.SetApartmentState(ApartmentState.MTA);
        soundThread.Start();
    }

    /// Takes the apps making sound right now (program file → name, audible) into the list
    void Merge(Dictionary<string, (string Name, bool Audible)> apps)
    {
        var now = DateTime.Now;
        bool changed = false;
        foreach (var (path, (name, audible)) in apps)
        {
            if (!audible) continue;
            // A player Windows' media controls already show for this app covers it while it plays
            if (media.Any(m => m.Info is { Playing: true } && SameApp(m, path, name))) continue;
            var p = sound.FirstOrDefault(s => string.Equals(s.ExePath, path, StringComparison.OrdinalIgnoreCase));
            if (p == null)
            {
                sound.Add(p = new Player { ExePath = path, App = name, Playing = true, Since = now });
                changed = true;
            }
            p.LastHeard = now;
        }
        // A short silence between two songs keeps an app shown
        changed |= sound.RemoveAll(p => (now - p.LastHeard).TotalSeconds > 4) > 0;
        // An app that now shares what it plays is shown from Windows' media controls instead
        changed |= sound.RemoveAll(p => media.Any(m => m.Info is { Playing: true } && SameApp(m, p.ExePath!, p.App))) > 0;
        if (changed) Raise();
    }

    static string Plain(string s) => new(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    /// Whether a player Windows' media controls know and a program making sound are the same app
    static bool SameApp(Player m, string exePath, string name)
    {
        var id = Plain(m.Session?.SourceAppUserModelId ?? "");
        var exe = Plain(System.IO.Path.GetFileNameWithoutExtension(exePath));
        return (exe.Length > 2 && id.Contains(exe)) || (Plain(name).Length > 2 && Plain(m.App) == Plain(name));
    }

    /// Play / Pause and the timeline are offered for browsers only
    static bool IsBrowser(string aumid, string app)
    {
        var id = Plain(aumid);
        var name = Plain(app);
        string[] ids = { "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "chromium", "thebrowsercompany", "zenbrowser", "librewolf", "waterfox" };
        string[] names = { "googlechrome", "chrome", "microsoftedge", "edge", "firefox", "brave", "opera", "operagx", "vivaldi", "arc", "chromium", "zen", "librewolf", "waterfox" };
        return ids.Any(id.Contains) || names.Contains(name);
    }

    // --- The app's name ---

    static readonly Dictionary<string, string> names = new(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string, string> known = new(StringComparer.OrdinalIgnoreCase)
    {
        ["chrome"] = "Google Chrome", ["msedge"] = "Microsoft Edge", ["firefox"] = "Firefox", ["opera"] = "Opera",
        ["brave"] = "Brave", ["vivaldi"] = "Vivaldi", ["spotify"] = "Spotify", ["anghami"] = "Anghami", ["vlc"] = "VLC",
        ["whatsapp"] = "WhatsApp",
    };

    static string AppName(string id)
    {
        if (string.IsNullOrEmpty(id)) return "";
        if (names.TryGetValue(id, out var n)) return n;
        n = MozillaName(id) ?? "";
        if (n.Length == 0 && OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041))
        {
            try { n = Windows.ApplicationModel.AppInfo.GetFromAppUserModelId(id).DisplayInfo.DisplayName; } catch { }
        }
        if (string.IsNullOrWhiteSpace(n))
        {
            // "chrome.exe", "Anghami.exe", "SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify" → a readable name
            var part = id.Contains('!') ? id[(id.LastIndexOf('!') + 1)..] : id;
            part = System.IO.Path.GetFileNameWithoutExtension(part.Replace('\\', '/').Split('/')[^1]);
            n = known.TryGetValue(part, out var k) ? k : part;
            foreach (var (key, name) in known)
                if (id.Contains(key, StringComparison.OrdinalIgnoreCase)) { n = name; break; }
        }
        names[id] = n;
        return n;
    }

    /// Firefox (and browsers built from it: LibreWolf, Waterfox, Zen…) show in Windows' media controls under a code
    /// such as "308046B0AF4A39CB" instead of their name. The browser keeps that code in the registry next to the
    /// folder it is installed in: Software\Mozilla\Firefox\TaskBarIDs → "C:\Program Files\Mozilla Firefox" = the code.
    static string? MozillaName(string id)
    {
        if (id.Length != 16 || !id.All(Uri.IsHexDigit)) return null;
        string[] vendors = { "Mozilla", "LibreWolf", "Waterfox", "Zen", "Floorp", "Mercury" };
        foreach (var root in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine })
            foreach (var vendor in vendors)
            {
                try
                {
                    using var key = root.OpenSubKey($@"Software\{vendor}");
                    if (key == null) continue;
                    foreach (var product in key.GetSubKeyNames())
                    {
                        using var ids = key.OpenSubKey($@"{product}\TaskBarIDs");
                        if (ids == null) continue;
                        foreach (var folder in ids.GetValueNames())
                            if (string.Equals(ids.GetValue(folder) as string, id, StringComparison.OrdinalIgnoreCase))
                                return BrowserIn(folder, product);
                    }
                }
                catch { }
            }
        return null;
    }

    /// The browser installed in this folder: "Firefox" for firefox.exe, else the product's name
    static string BrowserIn(string folder, string product)
    {
        foreach (var (exe, name) in new[] { ("firefox", "Firefox"), ("librewolf", "LibreWolf"), ("waterfox", "Waterfox"), ("zen", "Zen") })
            if (System.IO.File.Exists(System.IO.Path.Combine(folder, exe + ".exe"))) return name;
        return product;
    }

    static readonly Dictionary<string, string> exeNames = new(StringComparer.OrdinalIgnoreCase);

    /// A readable name for a program file: its description ("WhatsApp", "Anghami"), else its file name.
    /// Called from the sound watch's own thread
    internal static string ExeName(string path)
    {
        lock (exeNames)
        {
            if (exeNames.TryGetValue(path, out var n)) return n;
            var file = System.IO.Path.GetFileNameWithoutExtension(path);
            n = known.TryGetValue(file, out var k) ? k : "";
            if (n.Length == 0)
            {
                try
                {
                    var v = System.Diagnostics.FileVersionInfo.GetVersionInfo(path);
                    n = !string.IsNullOrWhiteSpace(v.FileDescription) ? v.FileDescription.Trim()
                      : !string.IsNullOrWhiteSpace(v.ProductName) ? v.ProductName.Trim() : "";
                }
                catch { }
            }
            if (n.Length == 0) n = file;
            exeNames[path] = n;
            return n;
        }
    }
}

/// Windows' audio sessions: which programs have sound playing, on every speaker or headphone.
static class SoundSessions
{
    const int eRender = 0, DEVICE_STATE_ACTIVE = 1, CLSCTX_ALL = 23, AudioSessionStateActive = 1;
    static IMMDeviceEnumerator? enumerator;

    /// Program file → (name, whether sound can be heard right now)
    public static Dictionary<string, (string Name, bool Audible)> AppsWithSound(int me)
    {
        var result = new Dictionary<string, (string, bool)>(StringComparer.OrdinalIgnoreCase);
        enumerator ??= (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
        if (enumerator.EnumAudioEndpoints(eRender, DEVICE_STATE_ACTIVE, out var devices) != 0 || devices == null) return result;
        var held = new List<object> { devices };
        try
        {
            devices.GetCount(out int count);
            var managerId = typeof(IAudioSessionManager2).GUID;
            for (int d = 0; d < count; d++)
            {
                if (devices.Item(d, out var device) != 0 || device == null) continue;
                held.Add(device);
                if (device.Activate(ref managerId, CLSCTX_ALL, IntPtr.Zero, out var o) != 0 || o == null) continue;
                held.Add(o);
                if (o is not IAudioSessionManager2 manager || manager.GetSessionEnumerator(out var sessions) != 0 || sessions == null) continue;
                held.Add(sessions);
                sessions.GetCount(out int n);
                for (int i = 0; i < n; i++)
                {
                    if (sessions.GetSession(i, out var so) != 0 || so == null) continue;
                    held.Add(so);
                    if (so is not IAudioSessionControl2 session) continue;
                    if (session.GetState(out int state) != 0 || state != AudioSessionStateActive) continue;
                    // S_OK means it is the system sounds session (Windows' own beeps)
                    if (session.IsSystemSoundsSession() == 0) continue;
                    if (session.GetProcessId(out uint pid) != 0 || pid == 0 || pid == me) continue;
                    float peak = 0;
                    if (so is IAudioMeterInformation meter) meter.GetPeakValue(out peak);
                    var path = Native.ProcessPath(pid);
                    if (path == null) continue;
                    bool audible = peak > 0.0005f;
                    if (result.TryGetValue(path, out var had)) audible |= had.Item2;
                    result[path] = (NowPlaying.ExeName(path), audible);
                }
            }
        }
        finally
        {
            // Let go of Windows' audio objects right away rather than when memory is next cleaned up
            foreach (var h in held) try { Marshal.ReleaseComObject(h); } catch { }
        }
        return result;
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumeratorCom { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int Item(int index, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionManager2
    {
        [PreserveSig] int GetAudioSessionControl(IntPtr sessionGuid, int flags, out IntPtr control);
        [PreserveSig] int GetSimpleAudioVolume(IntPtr sessionGuid, int flags, out IntPtr volume);
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessions);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session);
    }

    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionControl2
    {
        // IAudioSessionControl
        [PreserveSig] int GetState(out int state);
        [PreserveSig] int GetDisplayName(out IntPtr name);
        [PreserveSig] int SetDisplayName(IntPtr name, IntPtr context);
        [PreserveSig] int GetIconPath(out IntPtr path);
        [PreserveSig] int SetIconPath(IntPtr path, IntPtr context);
        [PreserveSig] int GetGroupingParam(out Guid grouping);
        [PreserveSig] int SetGroupingParam(IntPtr grouping, IntPtr context);
        [PreserveSig] int RegisterAudioSessionNotification(IntPtr client);
        [PreserveSig] int UnregisterAudioSessionNotification(IntPtr client);
        // IAudioSessionControl2
        [PreserveSig] int GetSessionIdentifier(out IntPtr id);
        [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr id);
        [PreserveSig] int GetProcessId(out uint pid);
        [PreserveSig] int IsSystemSoundsSession();
        [PreserveSig] int SetDuckingPreference([MarshalAs(UnmanagedType.Bool)] bool optOut);
    }

    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioMeterInformation
    {
        [PreserveSig] int GetPeakValue(out float peak);
    }
}
