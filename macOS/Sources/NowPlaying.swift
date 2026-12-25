import AppKit
import SwiftUI

/// What is playing on this Mac right now (a video in a browser, Anghami, Spotify, Music…).
struct NowPlayingInfo: Equatable {
    var title: String
    var artist: String
    var bundleID: String
    var playing: Bool
    /// Seconds; 0 when the length is unknown (for example a live stream)
    var duration: Double
    /// Seconds played at `timestamp`
    var elapsed: Double
    var timestamp: Date
    var rate: Double
    var canPlayPause: Bool
    var canSeek: Bool
    var canPlay: Bool
    var canPause: Bool

    func position(at now: Date) -> Double {
        var p = elapsed
        if playing { p += now.timeIntervalSince(timestamp) * (rate > 0 ? rate : 1) }
        return duration > 0 ? min(max(0, p), duration) : max(0, p)
    }
}

/// Reads the system's Now Playing information and sends Play/Pause and seeking to the app that plays.
///
/// Since macOS 15.4 only Apple's own programs may read Now Playing, so this uses the open-source
/// MediaRemote Adapter (BSD 3-Clause, github.com/ungive/mediaremote-adapter): the system's /usr/bin/perl
/// loads a small framework bundled with NotchHub and streams the information as JSON lines.
final class NowPlaying: ObservableObject {
    static let shared = NowPlaying()

    @Published private(set) var info: NowPlayingInfo?
    /// False when the adapter cannot run on this Mac
    @Published private(set) var available = true

    private var process: Process?
    private var state: [String: Any] = [:]
    private var buffer = Data()
    private var failures = 0
    private var stopping = false

    private var script: URL? { Bundle.main.url(forResource: "mediaremote-adapter", withExtension: "pl") }
    private var framework: URL? {
        Bundle.main.privateFrameworksURL?.appendingPathComponent("MediaRemoteAdapter.framework")
    }

    func start() {
        guard process == nil else { return }
        guard let script, let framework, FileManager.default.fileExists(atPath: framework.path) else {
            available = false
            return
        }
        stopping = false
        let p = Process()
        // A small shell keeps watch: the stream stops as soon as NotchHub is gone, even after a crash or Force Quit
        p.executableURL = URL(fileURLWithPath: "/bin/sh")
        p.arguments = ["-c", Self.watch, "sh", String(ProcessInfo.processInfo.processIdentifier),
                       "/usr/bin/perl", script.path, framework.path, "stream", "--no-artwork", "--micros", "--allow-missing-title", "--debounce=60"]
        let out = Pipe()
        p.standardOutput = out
        p.standardError = FileHandle.nullDevice
        out.fileHandleForReading.readabilityHandler = { [weak self] h in
            let data = h.availableData
            if data.isEmpty { h.readabilityHandler = nil; return }
            DispatchQueue.main.async { self?.consume(data) }
        }
        p.terminationHandler = { [weak self] _ in
            DispatchQueue.main.async { self?.ended() }
        }
        do {
            try p.run()
            process = p
        } catch {
            available = false
        }
    }

    /// Runs the command after the parent's process id, and ends it when that process or the shell is told to stop
    private static let watch = """
        parent=$1; shift
        "$@" & child=$!
        trap 'kill $child 2>/dev/null; exit 0' TERM INT HUP
        while kill -0 "$parent" 2>/dev/null && kill -0 "$child" 2>/dev/null; do sleep 1; done
        kill $child 2>/dev/null
        wait $child
        """

    func stop() {
        stopping = true
        process?.terminate()
        process = nil
    }

    private func ended() {
        process = nil
        state = [:]
        buffer.removeAll()
        info = nil
        guard !stopping else { return }
        // Try again a few times, waiting longer each time
        failures += 1
        if failures <= 5 {
            DispatchQueue.main.asyncAfter(deadline: .now() + Double(failures * 3)) { [weak self] in self?.start() }
        } else {
            available = false
        }
    }

    private func consume(_ data: Data) {
        buffer.append(data)
        while let nl = buffer.firstIndex(of: 0x0A) {
            let line = buffer.subdata(in: buffer.startIndex..<nl)
            buffer.removeSubrange(buffer.startIndex...nl)
            guard !line.isEmpty,
                  let obj = try? JSONSerialization.jsonObject(with: line) as? [String: Any],
                  let payload = obj["payload"] as? [String: Any] else { continue }
            failures = 0
            available = true
            if obj["diff"] as? Bool == true {
                for (k, v) in payload {
                    if v is NSNull { state[k] = nil } else { state[k] = v }
                }
            } else {
                state = payload
            }
        }
        info = Self.parse(state)
    }

    private static func parse(_ s: [String: Any]) -> NowPlayingInfo? {
        // Audio without a title (a sound file in a browser, many web players, voice notes) still shows
        let given = (s["title"] as? String)?.trimmingCharacters(in: .whitespacesAndNewlines) ?? ""
        guard !given.isEmpty || s["playing"] != nil else { return nil }
        let title = given.isEmpty ? L("Untitled") : given
        let bundle = (s["parentApplicationBundleIdentifier"] as? String) ?? (s["bundleIdentifier"] as? String) ?? ""
        func num(_ k: String) -> Double { (s[k] as? NSNumber)?.doubleValue ?? 0 }
        var enabled: Set<Int>? = nil
        if let cmds = s["supportedCommands"] as? [[String: Any]] {
            enabled = Set(cmds.compactMap { c in (c["enabled"] as? Bool ?? true) ? (c["id"] as? NSNumber)?.intValue : nil })
        }
        let duration = num("durationMicros") / 1_000_000
        let stamp = num("timestampEpochMicros")
        return NowPlayingInfo(
            title: title,
            artist: (s["artist"] as? String) ?? "",
            bundleID: bundle,
            playing: s["playing"] as? Bool ?? false,
            duration: duration,
            elapsed: num("elapsedTimeMicros") / 1_000_000,
            timestamp: stamp > 0 ? Date(timeIntervalSince1970: stamp / 1_000_000) : Date(),
            rate: num("playbackRate"),
            canPlayPause: enabled.map { $0.contains(2) || $0.contains(0) || $0.contains(1) } ?? true,
            canSeek: duration > 0 && (enabled.map { $0.contains(24) } ?? true),
            canPlay: enabled.map { $0.contains(0) } ?? false,
            canPause: enabled.map { $0.contains(1) } ?? false)
    }

    // MARK: Controls

    func playPause() {
        guard var i = info else { return }
        // Play and Pause are more reliable than Toggle where the app offers them
        let command = i.playing ? (i.canPause ? 1 : 2) : (i.canPlay ? 0 : 2)
        run(["send", "\(command)"])
        // Show the change right away; the next update from the app confirms it
        let now = Date()
        i.elapsed = i.position(at: now)
        i.timestamp = now
        i.playing.toggle()
        info = i
    }

    func seek(to seconds: Double) {
        guard var i = info, i.canSeek else { return }
        let target = min(max(0, seconds), i.duration)
        run(["seek", "\(Int64(target * 1_000_000))"])
        i.elapsed = target
        i.timestamp = Date()
        info = i
    }

    private func run(_ args: [String]) {
        guard let script, let framework else { return }
        let p = Process()
        p.executableURL = URL(fileURLWithPath: "/usr/bin/perl")
        p.arguments = [script.path, framework.path] + args
        p.standardOutput = FileHandle.nullDevice
        p.standardError = FileHandle.nullDevice
        try? p.run()
    }

    // MARK: The app that plays

    private var names: [String: String] = [:]
    private var icons: [String: NSImage] = [:]

    func appName(_ bundleID: String) -> String {
        if let n = names[bundleID] { return n }
        var n = bundleID.split(separator: ".").last.map(String.init) ?? bundleID
        if let url = NSWorkspace.shared.urlForApplication(withBundleIdentifier: bundleID) {
            n = FileManager.default.displayName(atPath: url.path)
            if n.hasSuffix(".app") { n.removeLast(4) }
        }
        names[bundleID] = n
        return n
    }

    func appIcon(_ bundleID: String) -> NSImage? {
        if let i = icons[bundleID] { return i }
        guard let url = NSWorkspace.shared.urlForApplication(withBundleIdentifier: bundleID) else { return nil }
        let i = NSWorkspace.shared.icon(forFile: url.path)
        icons[bundleID] = i
        return i
    }
}

func formatPlayTime(_ s: Double) -> String {
    let t = Int(s.rounded(.down))
    return t >= 3600 ? String(format: "%d:%02d:%02d", t / 3600, t / 60 % 60, t % 60)
                     : String(format: "%d:%02d", t / 60, t % 60)
}

// MARK: - Card

/// A position being dragged to, 0…1; nil when not dragging
final class ScrubState: ObservableObject {
    @Published var value: Double?
}

struct NowPlayingSection: View {
    @ObservedObject var np = NowPlaying.shared
    @StateObject private var scrub = ScrubState()

    var body: some View {
        Card(title: L("Now Playing"), symbol: "play.circle.fill") {
            if let info = np.info {
                playing(info)
            } else {
                nothing
            }
        }
    }

    private var nothing: some View {
        VStack(spacing: 6) {
            Spacer(minLength: 0)
            Image(systemName: np.available ? "music.note.tv" : "exclamationmark.circle")
                .font(.system(size: 26, weight: .light))
                .foregroundStyle(.tertiary)
            Text(np.available ? L("Nothing playing") : L("Now Playing isn't available on this Mac"))
                .font(.system(size: 11.5, weight: .semibold))
                .foregroundStyle(.secondary)
                .multilineTextAlignment(.center)
            if np.available {
                Text(L("Play a video or music in any app or browser"))
                    .font(.system(size: 10))
                    .foregroundStyle(.tertiary)
                    .multilineTextAlignment(.center)
                    .fixedSize(horizontal: false, vertical: true)
            }
            Spacer(minLength: 0)
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity)
    }

    private func playing(_ info: NowPlayingInfo) -> some View {
        VStack(alignment: .leading, spacing: 0) {
            if !info.bundleID.isEmpty { HStack(spacing: 5) {
                if let icon = np.appIcon(info.bundleID) {
                    Image(nsImage: icon).resizable().frame(width: 16, height: 16)
                }
                Text(np.appName(info.bundleID))
                    .font(.system(size: 10, weight: .medium))
                    .foregroundStyle(.secondary)
                    .lineLimit(1)
            }
            .padding(.bottom, 6) }

            Text(info.title)
                .font(.system(size: 13, weight: .semibold))
                .lineLimit(3)
                .fixedSize(horizontal: false, vertical: true)
                .help(info.title)
            if !info.artist.isEmpty {
                Text(info.artist)
                    .font(.system(size: 11))
                    .foregroundStyle(.secondary)
                    .lineLimit(1)
                    .padding(.top, 2)
            }

            Spacer(minLength: 6)

            HStack {
                Spacer()
                PlayPauseButton(playing: info.playing, enabled: info.canPlayPause) { np.playPause() }
                Spacer()
            }
            .padding(.bottom, 8)

            TimelineView(.periodic(from: .now, by: 0.5)) { ctx in
                let pos = scrub.value.map { $0 * info.duration } ?? info.position(at: ctx.date)
                VStack(spacing: 3) {
                    if info.duration > 0 {
                        Scrubber(value: pos / info.duration, enabled: info.canSeek,
                                 onChange: { scrub.value = $0 },
                                 onCommit: { v in np.seek(to: v * info.duration); scrub.value = nil })
                        HStack {
                            Text(verbatim: formatPlayTime(pos))
                            Spacer()
                            Text(verbatim: formatPlayTime(info.duration))
                        }
                        .font(.system(size: 9.5, weight: .medium, design: .rounded))
                        .monospacedDigit()
                        .foregroundStyle(.secondary)
                    } else {
                        HStack(spacing: 4) {
                            Circle().fill(Palette.red).frame(width: 6, height: 6)
                            Text(L("Live")).font(.system(size: 10, weight: .semibold)).foregroundStyle(.secondary)
                            Spacer()
                            Text(verbatim: formatPlayTime(pos))
                                .font(.system(size: 9.5, weight: .medium, design: .rounded))
                                .monospacedDigit()
                                .foregroundStyle(.secondary)
                        }
                    }
                }
                // A timeline runs left to right in every language
                .environment(\.layoutDirection, .leftToRight)
            }
        }
    }
}

struct PlayPauseButton: View {
    let playing: Bool
    let enabled: Bool
    let action: () -> Void
    @StateObject private var hover = HoverState()

    var body: some View {
        Button(action: action) {
            Image(systemName: playing ? "pause.fill" : "play.fill")
                .font(.system(size: 17, weight: .bold))
                .foregroundStyle(.white)
                .offset(x: playing ? 0 : 1.5)
                .frame(width: 44, height: 44)
                .background(Circle().fill(Palette.prayer.opacity(hover.on ? 0.82 : 1)))
                .contentShape(Circle())
        }
        .buttonStyle(PressableStyle())
        .disabled(!enabled)
        .opacity(enabled ? 1 : 0.4)
        .onHover { hover.on = $0 }
        .help(playing ? L("Pause") : L("Play"))
    }
}

/// A timeline you can click or drag to jump to any point, like a video player's.
struct Scrubber: View {
    let value: Double
    let enabled: Bool
    let onChange: (Double) -> Void
    let onCommit: (Double) -> Void
    @StateObject private var drag = ScrubState()
    @StateObject private var hover = HoverState()

    var body: some View {
        GeometryReader { g in
            let v = min(max(0, drag.value ?? value), 1)
            let active = enabled && (hover.on || drag.value != nil)
            ZStack(alignment: .leading) {
                Capsule().fill(Palette.track).frame(height: active ? 6 : 4)
                Capsule().fill(Palette.prayer).frame(width: max(0, g.size.width * v), height: active ? 6 : 4)
                Circle()
                    .fill(Palette.prayer)
                    .overlay(Circle().strokeBorder(.white, lineWidth: 1.5))
                    .frame(width: 12, height: 12)
                    .offset(x: g.size.width * v - 6)
                    .opacity(active ? 1 : 0)
            }
            .frame(maxHeight: .infinity)
            .contentShape(Rectangle())
            .gesture(DragGesture(minimumDistance: 0)
                .onChanged { e in
                    guard enabled, g.size.width > 0 else { return }
                    let f = min(max(0, e.location.x / g.size.width), 1)
                    drag.value = f
                    onChange(f)
                }
                .onEnded { e in
                    guard enabled, g.size.width > 0 else { return }
                    let f = min(max(0, e.location.x / g.size.width), 1)
                    drag.value = nil
                    onCommit(f)
                })
            .animation(.easeOut(duration: 0.12), value: active)
        }
        .frame(height: 14)
        .onHover { hover.on = $0 }
        .help(enabled ? L("Drag to move through the video or song") : L("This app doesn't allow jumping"))
    }
}
