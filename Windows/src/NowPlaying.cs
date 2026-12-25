using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using Windows.Media.Control;

namespace NotchHub;

/// What is playing on this PC right now (a video in a browser, Anghami, Spotify…).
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

/// Reads Windows' media controls (the ones the volume flyout shows) and sends Play/Pause and seeking to the app that plays.
public sealed class NowPlaying
{
    public static NowPlaying Shared { get; } = new();
    public event Action? Changed;

    public NowPlayingInfo? Current { get; private set; }
    /// False when Windows' media controls cannot be read
    public bool Available { get; private set; } = true;

    GlobalSystemMediaTransportControlsSessionManager? manager;
    GlobalSystemMediaTransportControlsSession? session;
    /// Where the player's timeline starts; positions sent back are counted from here
    TimeSpan startOffset;

    public async void Start()
    {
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
        manager.CurrentSessionChanged += (_, _) => Attach();
        manager.SessionsChanged += (_, _) => Attach();
        Attach();
    }

    void Attach()
    {
        GlobalSystemMediaTransportControlsSession? s = null;
        try { s = manager?.GetCurrentSession(); } catch { }
        if (!ReferenceEquals(s, session))
        {
            if (session != null)
            {
                session.MediaPropertiesChanged -= OnMedia;
                session.PlaybackInfoChanged -= OnPlayback;
                session.TimelinePropertiesChanged -= OnTimeline;
            }
            session = s;
            if (s != null)
            {
                s.MediaPropertiesChanged += OnMedia;
                s.PlaybackInfoChanged += OnPlayback;
                s.TimelinePropertiesChanged += OnTimeline;
            }
        }
        _ = Refresh();
    }

    void OnMedia(GlobalSystemMediaTransportControlsSession s, MediaPropertiesChangedEventArgs e) => _ = Refresh();
    void OnPlayback(GlobalSystemMediaTransportControlsSession s, PlaybackInfoChangedEventArgs e) => _ = Refresh();
    void OnTimeline(GlobalSystemMediaTransportControlsSession s, TimelinePropertiesChangedEventArgs e) => _ = Refresh();

    async Task Refresh()
    {
        var s = session;
        NowPlayingInfo? info = null;
        if (s != null)
        {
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
                    startOffset = timeline.StartTime;
                    // Some players never fill in the time of the last update: then it is now
                    var updated = timeline.LastUpdatedTime.LocalDateTime;
                    var now = DateTime.Now;
                    if (updated.Year < 2000 || updated > now.AddMinutes(1)) updated = now;
                    info = new NowPlayingInfo(
                        string.IsNullOrWhiteSpace(props.Title) ? L("Untitled") : props.Title.Trim(), props.Artist?.Trim() ?? "", AppName(s.SourceAppUserModelId),
                        playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
                        duration, Math.Max(0, (timeline.Position - timeline.StartTime).TotalSeconds), updated,
                        playback.PlaybackRate ?? 1,
                        controls.IsPlayPauseToggleEnabled || controls.IsPlayEnabled || controls.IsPauseEnabled,
                        duration > 0 && controls.IsPlaybackPositionEnabled);
                }
            }
            catch { /* the player went away while being read */ }
        }
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            if (!ReferenceEquals(s, session)) return;
            Current = info;
            Raise();
        });
    }

    void Raise() => Changed?.Invoke();

    public async void PlayPause()
    {
        var s = session;
        if (s == null || Current is not { } c) return;
        var now = DateTime.Now;
        Current = c with { Playing = !c.Playing, Elapsed = c.Position(now), Timestamp = now };
        Raise();
        try { await s.TryTogglePlayPauseAsync(); } catch { }
    }

    public async void Seek(double seconds)
    {
        var s = session;
        if (s == null || Current is not { CanSeek: true } c) return;
        double target = Math.Clamp(seconds, 0, c.Duration);
        Current = c with { Elapsed = target, Timestamp = DateTime.Now };
        Raise();
        try { await s.TryChangePlaybackPositionAsync((startOffset + TimeSpan.FromSeconds(target)).Ticks); } catch { }
    }

    // --- The app that plays ---

    static readonly Dictionary<string, string> names = new(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string, string> known = new(StringComparer.OrdinalIgnoreCase)
    {
        ["chrome"] = "Google Chrome", ["msedge"] = "Microsoft Edge", ["firefox"] = "Firefox", ["opera"] = "Opera",
        ["brave"] = "Brave", ["vivaldi"] = "Vivaldi", ["spotify"] = "Spotify", ["anghami"] = "Anghami", ["vlc"] = "VLC",
    };

    static string AppName(string id)
    {
        if (string.IsNullOrEmpty(id)) return "";
        if (names.TryGetValue(id, out var n)) return n;
        n = "";
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041))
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
}
