import AppKit

/// Checks NotchHub's GitHub releases for a newer version.
final class UpdateChecker: ObservableObject {
    static let shared = UpdateChecker()

    enum State: Equatable {
        case idle, checking, upToDate, failed
        case available(version: String, download: URL, page: URL)
    }

    @Published private(set) var state: State = .idle

    static let repository = "Hunnuz13/NotchHub"
    /// The download to offer, the first one the release has
    static let assetNames = ["NotchHub-macOS.dmg", "NotchHub-macOS.zip"]
    static var currentVersion: String {
        Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "0"
    }

    func check() {
        guard state != .checking else { return }
        state = .checking
        var request = URLRequest(url: URL(string: "https://api.github.com/repos/\(Self.repository)/releases/latest")!)
        request.setValue("application/vnd.github+json", forHTTPHeaderField: "Accept")
        request.setValue("NotchHub", forHTTPHeaderField: "User-Agent")
        request.cachePolicy = .reloadIgnoringLocalCacheData
        request.timeoutInterval = 15
        URLSession.shared.dataTask(with: request) { data, response, _ in
            let result = Self.parse(data, status: (response as? HTTPURLResponse)?.statusCode)
            DispatchQueue.main.async { self.state = result }
        }.resume()
    }

    private static func parse(_ data: Data?, status: Int?) -> State {
        guard status == 200, let data,
              let json = try? JSONSerialization.jsonObject(with: data) as? [String: Any],
              let tag = json["tag_name"] as? String,
              let page = (json["html_url"] as? String).flatMap(URL.init(string:)) else { return .failed }
        let latest = tag.hasPrefix("v") ? String(tag.dropFirst()) : tag
        guard isNewer(latest, than: currentVersion) else { return .upToDate }
        let assets = json["assets"] as? [[String: Any]] ?? []
        let download = assetNames.lazy.compactMap { name in
            assets.first { $0["name"] as? String == name }
                .flatMap { ($0["browser_download_url"] as? String).flatMap(URL.init(string:)) }
        }.first ?? page
        return .available(version: latest, download: download, page: page)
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
