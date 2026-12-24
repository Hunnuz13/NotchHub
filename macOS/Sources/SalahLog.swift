import Foundation

/// Which of the five daily prayers were prayed on each day, kept on this Mac.
/// Each prayer is 20% of the day; Sunrise is not a prayer and is not counted.
final class SalahLog: ObservableObject {
    static let shared = SalahLog()
    static let prayers: [Prayer] = [.fajr, .dhuhr, .asr, .maghrib, .isha]

    private let d = UserDefaults.standard
    private let storeKey = "salahLog"
    /// "2026-12-25" → ["fajr", "dhuhr"]
    @Published private(set) var days: [String: [String]]
    /// False while showing sample days for testing, so nothing is saved
    private var persist = true

    private init() {
        days = (d.dictionary(forKey: storeKey) as? [String: [String]]) ?? [:]
    }

    /// Always the Gregorian date on this Mac's clock, whatever calendar the system shows
    private static let gregorian: Calendar = {
        var c = Calendar(identifier: .gregorian)
        c.timeZone = .current
        return c
    }()

    static func key(_ day: Date) -> String {
        var cal = gregorian
        cal.timeZone = .current
        let c = cal.dateComponents([.year, .month, .day], from: day)
        return String(format: "%04d-%02d-%02d", c.year ?? 0, c.month ?? 0, c.day ?? 0)
    }

    func isDone(_ p: Prayer, on day: Date) -> Bool {
        days[Self.key(day)]?.contains(p.rawValue) ?? false
    }

    func count(on day: Date) -> Int {
        Self.prayers.filter { isDone($0, on: day) }.count
    }

    /// 0, 20, 40, 60, 80 or 100
    func percent(on day: Date) -> Int { count(on: day) * 20 }

    func toggle(_ p: Prayer, on day: Date) {
        guard Self.prayers.contains(p) else { return }
        let k = Self.key(day)
        var list = days[k] ?? []
        if let i = list.firstIndex(of: p.rawValue) { list.remove(at: i) } else { list.append(p.rawValue) }
        if list.isEmpty { days[k] = nil } else { days[k] = list }
        if persist { d.set(days, forKey: storeKey) }
    }

    /// Testing aid: show these days instead of the saved ones, without saving anything
    func showSample(_ sample: [String: [String]]) {
        persist = false
        days = sample
    }

    /// A prayer can be ticked once its time has come: any time on a past day, after its time today, never ahead.
    static func canTick(_ p: Prayer, day: Date, time: Date?, now: Date) -> Bool {
        guard prayers.contains(p) else { return false }
        let cal = Calendar.current
        let today = cal.startOfDay(for: now), that = cal.startOfDay(for: day)
        if that < today { return true }
        if that > today { return false }
        return (time ?? .distantFuture) <= now
    }
}
