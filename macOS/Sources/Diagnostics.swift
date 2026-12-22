import Foundation

enum Diagnostics {
    static func run() {
        let m = SystemMonitor.shared
        Thread.sleep(forTimeInterval: 0.5)
        m.refresh()
        print("Battery: \(m.hasBattery ? "\(m.batteryPercent)%" : "none") charging=\(m.isCharging) power=\(m.onPower) remaining=\(m.minutesRemaining.map(String.init) ?? "-") cycles=\(m.cycleCount.map(String.init) ?? "-") health=\(m.healthPercent.map(String.init) ?? "-")")
        print("Battery temp: \(m.batteryTemp.map { String(format: "%.1f", $0) } ?? "-")  charge: \(m.currentMah.map(String.init) ?? "-")/\(m.fullChargeMah.map(String.init) ?? "-") mAh (design \(m.designMah.map(String.init) ?? "-"))")
        if let c = PowerLog.lastUnplug() { print("Last unplug (power log): \(c.date) at \(c.percent)% exact=\(c.exact)") } else { print("Last unplug (power log): none") }
        print("Memory: \(m.memUsed / 1_048_576) MB of \(m.memTotal / 1_048_576) MB  temp: \(m.memTemp.map { String(format: "%.1f", $0) } ?? "n/a") dedicated=\(m.memTempDedicated)")
        let h = HijriDate(Date())
        print("Hijri: \(h.english) | \(h.arabic)")
        print("Athan files: " + AthanVoice.allCases.map { "\($0.title)=\(AthanLibrary.file($0, fajr: false)?.lastPathComponent ?? "none")" }.joined(separator: ", "))
        print("CPU temp: \(m.cpuTemp.map { String(format: "%.1f", $0) } ?? "n/a")  usage: \(String(format: "%.0f", m.cpuUsage))%")
        let r = HIDTemperatureReader()
        let names = Dictionary(grouping: r.readAll(), by: \.name).map { "\($0.key)=\(String(format: "%.0f", $0.value.map(\.value).max()!))" }.sorted()
        print("Sensors (\(names.count)): \(names.joined(separator: ", "))")
        let sample = """
        2026-12-10 08:00:00 +0200 Assertions   Summary- [System: X] Using Batt(Charge: 30)
        2026-12-10 09:00:00 +0200 Assertions   Summary- [System: X] Using AC(Charge: 31)
        2026-12-10 11:00:00 +0200 Assertions   Summary- [System: X] Using AC(Charge: 100)
        2026-12-10 11:05:00 +0200 Assertions   Summary- [System: X] Using Batt(Charge: 100)
        2026-12-10 12:00:00 +0200 Assertions   Summary- [System: X] Using Batt(Charge: 90)
        """
        print("Power log parse test: \(PowerLog.parse(sample).map { "\($0.date) \($0.percent)% exact=\($0.exact)" } ?? "nil")")
        let f = DateFormatter(); f.dateFormat = "yyyy-MM-dd HH:mm"
        for (city, lat, lon, tz, method) in [("Makkah", 21.4225, 39.8262, "Asia/Riyadh", CalcMethod.makkah),
                                             ("Cairo", 30.0444, 31.2357, "Africa/Cairo", .egypt),
                                             ("London", 51.5074, -0.1278, "Europe/London", .mwl)] {
            let zone = TimeZone(identifier: tz)!
            f.timeZone = zone
            let t = PrayerCalculator.times(for: Date(), latitude: lat, longitude: lon, method: method, hanafi: false,
                                           hijriOffset: AppSettings.shared.hijriOffset, timeZone: zone)
            print(city + ": " + Prayer.allCases.map { "\($0.name) \(t[$0].map { f.string(from: $0).suffix(5) } ?? "-")" }.joined(separator: "  "))
        }
    }
}
