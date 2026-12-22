import Foundation

// Isha in Ramadan. Run with ./macOS/test.sh. The Windows tests (Tests/Windows) check the same days.
let riyadh = TimeZone(identifier: "Asia/Riyadh")!
var failures = 0

func ishaDelay(_ day: String, _ method: CalcMethod, offset: Int = 0, zone: TimeZone = riyadh, hour: Int = 0) -> Int {
    var cal = Calendar(identifier: .gregorian)
    cal.timeZone = zone
    let p = day.split(separator: "-").map { Int($0)! }
    let date = cal.date(from: DateComponents(year: p[0], month: p[1], day: p[2], hour: hour))!
    let t = PrayerCalculator.times(for: date, latitude: 21.4225, longitude: 39.8262, method: method,
                                   hanafi: false, hijriOffset: offset, timeZone: zone)
    return Int((t[.isha]!.timeIntervalSince(t[.maghrib]!) / 60).rounded())
}

func check(_ name: String, _ actual: Int, _ expected: Int) {
    if actual != expected { failures += 1 }
    print("\(actual == expected ? "ok  " : "FAIL") \(name): \(actual) minutes" + (actual == expected ? "" : ", expected \(expected)"))
}

// Ramadan 1447 has 30 days (18 Feb – 19 Mar 2026), Ramadan 1448 has 29 (8 Feb – 8 Mar 2027)
let days = [("2026-02-17", 90, "day before Ramadan 1447"), ("2026-02-18", 120, "1 Ramadan 1447"),
            ("2026-03-19", 120, "30 Ramadan 1447"), ("2026-03-20", 90, "1 Shawwal 1447"),
            ("2027-02-07", 90, "day before Ramadan 1448"), ("2027-02-08", 120, "1 Ramadan 1448"),
            ("2027-03-08", 120, "29 Ramadan 1448"), ("2027-03-09", 90, "1 Shawwal 1448")]
for (day, minutes, name) in days {
    check("Umm al-Qura, \(name)", ishaDelay(day, .makkah), minutes)
    check("Qatar, \(name)", ishaDelay(day, .qatar), 90)
}

// The Hijri date adjustment moves both ends of Ramadan
for (offset, first, last) in [(-2, "2027-02-10", "2027-03-10"), (-1, "2027-02-09", "2027-03-09"),
                              (1, "2027-02-07", "2027-03-07"), (2, "2027-02-06", "2027-03-06")] {
    check("adjusted by \(offset), first day", ishaDelay(first, .makkah, offset: offset), 120)
    check("adjusted by \(offset), last day", ishaDelay(last, .makkah, offset: offset), 120)
}
check("adjusted by -1, day before", ishaDelay("2027-02-08", .makkah, offset: -1), 90)
check("adjusted by -1, day after", ishaDelay("2027-03-10", .makkah, offset: -1), 90)
check("adjusted by 1, day before", ishaDelay("2027-02-06", .makkah, offset: 1), 90)
check("adjusted by 1, day after", ishaDelay("2027-03-08", .makkah, offset: 1), 90)

// The day is the calendar day in the given time zone, at any hour and wherever this computer is
for id in ["Pacific/Kiritimati", "Pacific/Pago_Pago"] {
    let zone = TimeZone(identifier: id)!
    for hour in [0, 23] {
        check("\(id) \(hour):00, day before", ishaDelay("2027-02-07", .makkah, zone: zone, hour: hour), 90)
        check("\(id) \(hour):00, 1 Ramadan", ishaDelay("2027-02-08", .makkah, zone: zone, hour: hour), 120)
    }
}

// No other method depends on Ramadan
for method in CalcMethod.allCases where method != .makkah {
    let same = method.params(ramadan: true) == method.params(ramadan: false)
    if !same { failures += 1 }
    print("\(same ? "ok  " : "FAIL") \(method.rawValue) is the same in Ramadan")
}

print(failures == 0 ? "All tests passed" : "\(failures) tests failed")
exit(failures == 0 ? 0 : 1)
