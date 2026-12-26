import AppKit
import CoreAudio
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
    /// When it started playing or was paused: the card puts whatever started last first
    private(set) var since = Date()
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
        if Demo.active { info = Demo.nowPlaying(); return }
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
        let new = Self.parse(state)
        if let new, info == nil || info?.playing != new.playing || (new.playing && info?.title != new.title) { since = Date() }
        info = new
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
        since = now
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

    /// Play / Pause and the timeline are offered for browsers only
    static func isBrowser(_ bundleID: String) -> Bool {
        let id = bundleID.lowercased()
        let browsers = ["com.apple.safari", "com.google.chrome", "org.chromium.chromium", "com.microsoft.edgemac",
                        "org.mozilla.", "com.brave.browser", "com.operasoftware.opera", "com.vivaldi.vivaldi",
                        "company.thebrowser.browser", "app.zen-browser.zen", "com.kagi.kagimacos", "net.waterfox.waterfox"]
        return browsers.contains { id.hasPrefix($0) }
    }

    func open(_ bundleID: String) {
        guard let url = NSWorkspace.shared.urlForApplication(withBundleIdentifier: bundleID) else { return }
        NSWorkspace.shared.openApplication(at: url, configuration: NSWorkspace.OpenConfiguration())
    }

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

// MARK: - Apps that make sound without sharing what they play

/// An app playing sound that does not tell macOS what it plays (for example the Anghami app).
struct SoundApp: Equatable {
    let bundleID: String
    let name: String
    let url: URL
}

/// One app making sound, as the card lists it
struct SoundEntry: Equatable, Identifiable {
    let app: SoundApp
    /// When it started playing
    var since: Date
    var id: String { app.bundleID }
}

/// Finds apps playing sound through macOS's audio system (macOS 14.2 or newer; no permission needed).
final class SoundActivity: ObservableObject {
    static let shared = SoundActivity()

    /// Every app playing sound
    @Published private(set) var entries: [SoundEntry] = []

    private var timer: Timer?
    private var lastHeard: [String: Date] = [:]

    func start() {
        guard timer == nil else { return }
        if Demo.active { entries = Demo.sound(); return }
        if #available(macOS 14.2, *) {
            timer = Timer.scheduledTimer(withTimeInterval: 1.5, repeats: true) { [weak self] _ in self?.poll() }
            poll()
        }
    }

    private func poll() {
        guard #available(macOS 14.2, *) else { return }
        let now = Date()
        var list = entries
        for app in Self.appsPlayingSound() {
            lastHeard[app.bundleID] = now
            if !list.contains(where: { $0.id == app.bundleID }) { list.append(SoundEntry(app: app, since: now)) }
        }
        // A short silence between two songs keeps an app shown
        list.removeAll { now.timeIntervalSince(lastHeard[$0.id] ?? .distantPast) > 4 }
        if list != entries { entries = list }
    }

    func open(_ id: String) {
        guard let app = entries.first(where: { $0.id == id })?.app else { return }
        NSWorkspace.shared.openApplication(at: app.url, configuration: NSWorkspace.OpenConfiguration())
    }

    /// Every app playing sound right now, each once
    @available(macOS 14.2, *)
    private static func appsPlayingSound() -> [SoundApp] {
        let system = AudioObjectID(kAudioObjectSystemObject)
        var addr = AudioObjectPropertyAddress(mSelector: kAudioHardwarePropertyProcessObjectList,
                                              mScope: kAudioObjectPropertyScopeGlobal, mElement: kAudioObjectPropertyElementMain)
        var size: UInt32 = 0
        guard AudioObjectGetPropertyDataSize(system, &addr, 0, nil, &size) == noErr, size > 0 else { return [] }
        var ids = [AudioObjectID](repeating: 0, count: Int(size) / MemoryLayout<AudioObjectID>.size)
        guard AudioObjectGetPropertyData(system, &addr, 0, nil, &size, &ids) == noErr else { return [] }
        let me = ProcessInfo.processInfo.processIdentifier
        var apps: [SoundApp] = []
        for id in ids {
            guard let running = read(id, kAudioProcessPropertyIsRunningOutput), running != 0,
                  let raw = read(id, kAudioProcessPropertyPID), case let pid = pid_t(bitPattern: raw), pid != me,
                  let app = outerApp(of: pid), app.bundleID != Bundle.main.bundleIdentifier,
                  !apps.contains(where: { $0.bundleID == app.bundleID }) else { continue }
            apps.append(app)
        }
        return apps
    }

    /// A 32-bit property of an audio process (whether it plays, its process id)
    private static func read(_ id: AudioObjectID, _ selector: AudioObjectPropertySelector) -> UInt32? {
        var addr = AudioObjectPropertyAddress(mSelector: selector, mScope: kAudioObjectPropertyScopeGlobal,
                                              mElement: kAudioObjectPropertyElementMain)
        var value: UInt32 = 0
        var size = UInt32(MemoryLayout<UInt32>.size)
        return AudioObjectGetPropertyData(id, &addr, 0, nil, &size, &value) == noErr ? value : nil
    }

    /// The app a process belongs to: helpers such as "Anghami Helper.app" live inside "Anghami.app"
    private static func outerApp(of pid: pid_t) -> SoundApp? {
        // Helpers are not apps of their own, so read the process's file path
        var buf = [CChar](repeating: 0, count: 4096)
        guard proc_pidpath(pid, &buf, UInt32(buf.count)) > 0 else { return nil }
        let path = String(cString: buf)
        guard let r = path.range(of: ".app/") else { return nil }
        let url = URL(fileURLWithPath: String(path[..<r.lowerBound]) + ".app")
        guard let bundle = Bundle(url: url), let id = bundle.bundleIdentifier else { return nil }
        var name = FileManager.default.displayName(atPath: url.path)
        if name.hasSuffix(".app") { name.removeLast(4) }
        return SoundApp(bundleID: id, name: name, url: url)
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

/// One row of the card: what macOS says is playing, or an app that only makes sound
enum PlayerItem: Identifiable {
    case media(NowPlayingInfo)
    case sound(SoundEntry)

    var id: String {
        switch self {
        case .media(let i): return "media:" + i.bundleID
        case .sound(let e): return "sound:" + e.id
        }
    }
    var playing: Bool {
        switch self {
        case .media(let i): return i.playing
        case .sound: return true
        }
    }
    var since: Date {
        switch self {
        case .media: return NowPlaying.shared.since
        case .sound(let e): return e.since
        }
    }
    /// A browser's video or sound, which NotchHub can play and pause
    var controllable: Bool {
        if case .media(let i) = self { return NowPlaying.isBrowser(i.bundleID) }
        return false
    }
}

struct NowPlayingSection: View {
    @ObservedObject var np = NowPlaying.shared
    @ObservedObject var sound = SoundActivity.shared
    @StateObject private var scrub = ScrubState()

    /// A browser first, then everything else playing or paused: whatever plays first, the newest first
    private var items: [PlayerItem] {
        var list: [PlayerItem] = []
        if let info = np.info { list.append(.media(info)) }
        // The app macOS already reports with its title is not listed twice
        for e in sound.entries where e.id != np.info?.bundleID { list.append(.sound(e)) }
        return list.sorted { a, b in
            if a.controllable != b.controllable { return a.controllable }
            return a.playing != b.playing ? a.playing : a.since > b.since
        }
    }

    var body: some View {
        Card(title: L("Now Playing"), symbol: "play.circle.fill") {
            let list = items
            if list.isEmpty {
                nothing
            } else if list.count == 1 {
                top(list[0], compact: false)
            } else {
                VStack(alignment: .leading, spacing: 0) {
                    top(list[0], compact: true)
                    Divider().padding(.top, 9).padding(.bottom, 4)
                    ForEach(Array(list.dropFirst().prefix(2))) { row($0) }
                    if list.count > 3 {
                        Text(L("+{0} more", list.count - 3))
                            .font(.system(size: 9.5, weight: .medium))
                            .foregroundStyle(.tertiary)
                            .padding(.top, 2)
                            .help(list.dropFirst(3).map(name).joined(separator: "\n"))
                    }
                }
            }
        }
    }

    @ViewBuilder private func top(_ item: PlayerItem, compact: Bool) -> some View {
        switch item {
        case .media(let info) where item.controllable: playing(info, compact: compact)
        default: appInfo(item, compact: compact)
        }
    }

    private func name(_ item: PlayerItem) -> String {
        switch item {
        case .media(let i): return np.appName(i.bundleID)
        case .sound(let e): return e.app.name
        }
    }

    private func icon(_ item: PlayerItem) -> NSImage? {
        switch item {
        case .media(let i): return i.bundleID.isEmpty ? nil : np.appIcon(i.bundleID)
        case .sound(let e): return NSWorkspace.shared.icon(forFile: e.app.url.path)
        }
    }

    private func open(_ item: PlayerItem) {
        switch item {
        case .media(let i): np.open(i.bundleID)
        case .sound(let e): sound.open(e.id)
        }
    }

    /// "Playing" or "Paused" for an app NotchHub does not control
    private func state(_ item: PlayerItem) -> String {
        switch item {
        case .media(let i): return i.playing ? L("Playing") : L("Paused")
        case .sound: return L("Playing sound")
        }
    }

    private func appLine(_ item: PlayerItem) -> some View {
        HStack(spacing: 5) {
            if let icon = icon(item) { Image(nsImage: icon).resizable().frame(width: 16, height: 16) }
            Text(name(item)).font(.system(size: 10, weight: .medium)).foregroundStyle(.secondary).lineLimit(1)
        }
    }

    /// A small row: the app, what it plays, and Play / Pause for a browser or Open for any other app
    private func row(_ item: PlayerItem) -> some View {
        HStack(spacing: 7) {
            if let icon = icon(item) {
                Image(nsImage: icon).resizable().frame(width: 18, height: 18)
            } else {
                Image(systemName: "music.note").font(.system(size: 12)).foregroundStyle(Palette.prayer).frame(width: 18)
            }
            VStack(alignment: .leading, spacing: 1) {
                Text(name(item)).font(.system(size: 10.5, weight: .medium)).lineLimit(1)
                Group {
                    if case .media(let i) = item, !(i.title == L("Untitled") && !item.controllable) {
                        Text(item.controllable ? i.title : i.title + " · " + state(item))
                    } else {
                        Text(state(item))
                    }
                }
                .font(.system(size: 9.5))
                .foregroundStyle(.secondary)
                .lineLimit(1)
            }
            .help({ if case .media(let i) = item { return i.artist.isEmpty ? i.title : i.title + "\n" + i.artist }; return name(item) }())
            Spacer(minLength: 4)
            if case .media(let i) = item, item.controllable {
                PlayPauseButton(playing: i.playing, enabled: i.canPlayPause, size: 24) { np.playPause() }
            } else {
                OpenAppButton(name: name(item)) { open(item) }
            }
        }
        .padding(.vertical, 2.5)
    }

    /// An app that is not a browser: what it plays (when it shares that) and an Open button
    private func appInfo(_ item: PlayerItem, compact: Bool) -> some View {
        VStack(alignment: .leading, spacing: 0) {
            appLine(item).padding(.bottom, compact ? 4 : 6)
            if case .media(let i) = item, i.title != L("Untitled") {
                Text(i.title)
                    .font(.system(size: 13, weight: .semibold))
                    .lineLimit(compact ? 2 : 3)
                    .fixedSize(horizontal: false, vertical: true)
                    .help(i.title)
                if !i.artist.isEmpty {
                    Text(i.artist).font(.system(size: 11)).foregroundStyle(.secondary).lineLimit(1).padding(.top, 2)
                }
            }
            HStack(spacing: 6) {
                if item.playing { AnimatedSpeaker().foregroundStyle(Palette.prayer) }
                Text(state(item)).font(.system(size: 11.5, weight: .semibold)).foregroundStyle(.secondary)
            }
            .padding(.top, 4)
            if !compact {
                Text(L("Play and pause it in {0}; NotchHub controls browsers only.", name(item)))
                    .font(.system(size: 10))
                    .foregroundStyle(.tertiary)
                    .fixedSize(horizontal: false, vertical: true)
                    .padding(.top, 4)
                Spacer(minLength: 6)
            }
            HStack {
                if !compact { Spacer() }
                Button(L("Open {0}", name(item))) { open(item) }
                    .buttonStyle(.borderless)
                    .font(.system(size: 10.5, weight: .medium))
                Spacer()
            }
            .padding(.top, compact ? 6 : 0)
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

    private func playing(_ info: NowPlayingInfo, compact: Bool) -> some View {
        VStack(alignment: .leading, spacing: 0) {
            if !info.bundleID.isEmpty { appLine(.media(info)).padding(.bottom, compact ? 4 : 6) }

            Text(info.title)
                .font(.system(size: 13, weight: .semibold))
                .lineLimit(compact ? 2 : 3)
                .fixedSize(horizontal: false, vertical: true)
                .help(info.title)
            if !info.artist.isEmpty {
                Text(info.artist)
                    .font(.system(size: 11))
                    .foregroundStyle(.secondary)
                    .lineLimit(1)
                    .padding(.top, 2)
            }

            if compact {
                // The button beside the timeline, to leave room for the other players below
                HStack(spacing: 10) {
                    PlayPauseButton(playing: info.playing, enabled: info.canPlayPause, size: 34) { np.playPause() }
                    timeline(info)
                }
                .padding(.top, 8)
            } else {
                Spacer(minLength: 6)

                HStack {
                    Spacer()
                    PlayPauseButton(playing: info.playing, enabled: info.canPlayPause) { np.playPause() }
                    Spacer()
                }
                .padding(.bottom, 8)

                timeline(info)
            }
        }
    }

    private func timeline(_ info: NowPlayingInfo) -> some View {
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

struct PlayPauseButton: View {
    let playing: Bool
    let enabled: Bool
    var size: CGFloat = 44
    let action: () -> Void
    @StateObject private var hover = HoverState()

    var body: some View {
        Button(action: action) {
            Image(systemName: playing ? "pause.fill" : "play.fill")
                .font(.system(size: (size * 0.39).rounded(), weight: .bold))
                .foregroundStyle(.white)
                .offset(x: playing ? 0 : size / 30)
                .frame(width: size, height: size)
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

/// A small round button that brings an app forward
struct OpenAppButton: View {
    let name: String
    let action: () -> Void
    @StateObject private var hover = HoverState()

    var body: some View {
        Button(action: action) {
            Image(systemName: "arrow.up.forward.app")
                .font(.system(size: 11, weight: .semibold))
                .foregroundStyle(.primary)
                .frame(width: 24, height: 24)
                .background(Circle().fill(Color.primary.opacity(hover.on ? 0.14 : 0.08)))
                .contentShape(Circle())
        }
        .buttonStyle(PressableStyle())
        .onHover { hover.on = $0 }
        .help(L("Open {0}", name))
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
