import AppKit
import CryptoKit

/// Checks NotchHub's GitHub releases for a newer version and installs it: it downloads the app, checks it,
/// puts it in place of this copy and opens it again.
final class UpdateChecker: NSObject, ObservableObject, URLSessionDownloadDelegate {
    static let shared = UpdateChecker()

    enum State: Equatable {
        case idle, checking, upToDate, failed
        case downloading(version: String)
        case installing(version: String)
        /// The update could not be put in place; the DMG can still be installed by hand
        case installFailed(version: String, download: URL)
    }

    @Published private(set) var state: State = .idle
    /// How much is downloaded, 0–1, and the same in words with the time left
    @Published private(set) var progress: Double = 0
    @Published private(set) var progressText = ""

    var isBusy: Bool {
        switch state {
        case .checking, .downloading, .installing: return true
        default: return false
        }
    }

    static let repository = "Hunnuz13/NotchHub"
    /// The app, zipped, is what gets installed; the DMG is for installing by hand
    static let zipName = "NotchHub-macOS.zip"
    static let dmgName = "NotchHub-macOS.dmg"
    static var currentVersion: String {
        Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "0"
    }

    private struct Release { let version: String; let zip: URL; let digest: String; let dmg: URL }
    private var release: Release?
    private var started = Date()
    private var lastShown = Date.distantPast
    private lazy var session = URLSession(configuration: .default, delegate: self, delegateQueue: .main)
    private var task: URLSessionDownloadTask?

    func check() {
        guard !isBusy else { return }
        state = .checking
        var request = URLRequest(url: URL(string: "https://api.github.com/repos/\(Self.repository)/releases/latest")!)
        request.setValue("application/vnd.github+json", forHTTPHeaderField: "Accept")
        request.setValue("NotchHub", forHTTPHeaderField: "User-Agent")
        request.cachePolicy = .reloadIgnoringLocalCacheData
        request.timeoutInterval = 15
        URLSession.shared.dataTask(with: request) { data, response, _ in
            let status = (response as? HTTPURLResponse)?.statusCode
            DispatchQueue.main.async { self.found(data, status: status) }
        }.resume()
    }

    private func found(_ data: Data?, status: Int?) {
        guard status == 200, let data,
              let json = try? JSONSerialization.jsonObject(with: data) as? [String: Any],
              let tag = json["tag_name"] as? String,
              let page = (json["html_url"] as? String).flatMap(URL.init(string:)) else { state = .failed; return }
        let latest = tag.hasPrefix("v") ? String(tag.dropFirst()) : tag
        guard Self.isNewer(latest, than: Self.currentVersion) else { state = .upToDate; return }
        let assets = json["assets"] as? [[String: Any]] ?? []
        func asset(_ name: String) -> [String: Any]? { assets.first { $0["name"] as? String == name } }
        let dmg = (asset(Self.dmgName)?["browser_download_url"] as? String).flatMap(URL.init(string:)) ?? page
        guard let zip = asset(Self.zipName),
              let url = (zip["browser_download_url"] as? String).flatMap(URL.init(string:)),
              let digest = zip["digest"] as? String else {
            state = .installFailed(version: latest, download: dmg)   // the release is still being put together
            return
        }
        release = Release(version: latest, zip: url, digest: digest, dmg: dmg)
        progress = 0
        progressText = ""
        started = Date()
        state = .downloading(version: latest)
        task = session.downloadTask(with: url)
        task?.resume()
    }

    func cancel() {
        task?.cancel()
        task = nil
        state = .idle
    }

    // MARK: Download

    func urlSession(_ session: URLSession, downloadTask: URLSessionDownloadTask, didWriteData bytesWritten: Int64,
                    totalBytesWritten done: Int64, totalBytesExpectedToWrite total: Int64) {
        guard total > 0, Date().timeIntervalSince(lastShown) > 0.2 else { return }
        lastShown = Date()
        progress = Double(done) / Double(total)
        var text = L("{0} of {1} MB", String(done / 1_048_576), String(total / 1_048_576))
        let seconds = Date().timeIntervalSince(started)
        if seconds > 1.5, done > 0 {
            let left = Int((seconds * Double(total - done) / Double(done)).rounded(.up))
            text += " · " + (left >= 90 ? L("about {0} min left", String((left + 30) / 60)) : L("about {0} sec left", String(left)))
        }
        progressText = text
    }

    func urlSession(_ session: URLSession, downloadTask: URLSessionDownloadTask, didFinishDownloadingTo location: URL) {
        guard let release, (downloadTask.response as? HTTPURLResponse)?.statusCode == 200 else { return }
        // The file is removed when this returns, so keep it
        let zip = FileManager.default.temporaryDirectory.appendingPathComponent("NotchHub-Update-\(UUID().uuidString).zip")
        do { try FileManager.default.moveItem(at: location, to: zip) } catch { return }
        state = .installing(version: release.version)
        task = nil
        DispatchQueue.global(qos: .userInitiated).async {
            let ok = Self.install(zip: zip, digest: release.digest, version: release.version)
            try? FileManager.default.removeItem(at: zip)
            DispatchQueue.main.async {
                if ok { Self.relaunch() } else { self.state = .installFailed(version: release.version, download: release.dmg) }
            }
        }
    }

    func urlSession(_ session: URLSession, task: URLSessionTask, didCompleteWithError error: Error?) {
        // Cancelled, offline, or the file could not be kept
        guard let release, case .downloading = state else { return }
        if (error as? URLError)?.code == .cancelled { return }
        state = .installFailed(version: release.version, download: release.dmg)
    }

    // MARK: Install

    /// Checks the download and puts the new app where this one is. Runs off the main thread.
    private static func install(zip: URL, digest: String, version: String) -> Bool {
        let fm = FileManager.default
        let app = Bundle.main.bundleURL
        // A copy opened from the DMG or from Downloads (moved aside by macOS) cannot replace itself
        guard app.pathExtension == "app", !app.path.contains("/AppTranslocation/"), !app.path.hasPrefix("/Volumes/"),
              fm.isWritableFile(atPath: app.deletingLastPathComponent().path) else { return false }
        // Only a complete, unchanged file is ever opened
        guard let data = try? Data(contentsOf: zip, options: .mappedIfSafe),
              "sha256:" + SHA256.hash(data: data).map({ String(format: "%02x", $0) }).joined() == digest.lowercased() else { return false }
        guard let work = try? fm.url(for: .itemReplacementDirectory, in: .userDomainMask, appropriateFor: app, create: true) else { return false }
        defer { try? fm.removeItem(at: work) }
        guard run("/usr/bin/ditto", ["-x", "-k", zip.path, work.path]) else { return false }
        let new = work.appendingPathComponent("NotchHub.app")
        guard let bundle = Bundle(url: new),
              bundle.bundleIdentifier == Bundle.main.bundleIdentifier,
              bundle.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String == version,
              run("/usr/bin/codesign", ["--verify", "--deep", "--strict", new.path]) else { return false }
        do {
            _ = try fm.replaceItemAt(app, withItemAt: new, backupItemName: nil, options: .usingNewMetadataOnly)
            return true
        } catch { return false }
    }

    private static func run(_ tool: String, _ args: [String]) -> Bool {
        let p = Process()
        p.executableURL = URL(fileURLWithPath: tool)
        p.arguments = args
        p.standardOutput = FileHandle.nullDevice
        p.standardError = FileHandle.nullDevice
        do { try p.run() } catch { return false }
        p.waitUntilExit()
        return p.terminationStatus == 0
    }

    /// Quits and opens the new version once this one has closed.
    private static func relaunch() {
        let p = Process()
        p.executableURL = URL(fileURLWithPath: "/bin/sh")
        p.arguments = ["-c", "while kill -0 \"$1\" 2>/dev/null; do sleep 0.2; done; /usr/bin/open \"$2\" --args --updated",
                       "sh", String(ProcessInfo.processInfo.processIdentifier), Bundle.main.bundleURL.path]
        try? p.run()
        NSApp.terminate(nil)
    }

    /// Compares versions such as "1.10.0" and "1.9.2" number by number.
    static func isNewer(_ a: String, than b: String) -> Bool {
        func parts(_ s: String) -> [Int] { s.split(separator: ".").map { Int($0.prefix { $0.isNumber }) ?? 0 } }
        let x = parts(a), y = parts(b)
        for i in 0..<max(x.count, y.count) {
            let l = i < x.count ? x[i] : 0, r = i < y.count ? y[i] : 0
            if l != r { return l > r }
        }
        return false
    }
}
