import Foundation

enum CalcMethod: String, CaseIterable, Identifiable {
    case mwl, isna, egypt, makkah, karachi, gulf, kuwait, qatar, singapore, france, russia, morocco, tehran, jafari
    var id: String { rawValue }

    var title: String { L(englishTitle) }

    private var englishTitle: String {
        switch self {
        case .mwl: return "Muslim World League"
        case .isna: return "ISNA (North America)"
        case .egypt: return "Egyptian General Authority"
        case .makkah: return "Umm al-Qura, Makkah"
        case .karachi: return "University of Islamic Sciences, Karachi"
        case .gulf: return "Gulf Region (Dubai)"
        case .kuwait: return "Kuwait"
        case .qatar: return "Qatar"
        case .singapore: return "Singapore / Malaysia"
        case .france: return "UOIF (France)"
        case .russia: return "Spiritual Administration of Muslims of Russia"
        case .morocco: return "Morocco"
        case .tehran: return "Institute of Geophysics, Tehran"
        case .jafari: return "Shia Ithna-Ashari (Jafari)"
        }
    }

    /// fajr angle, isha angle (nil when isha is a fixed delay), isha minutes after maghrib, maghrib angle (nil = sunset)
    /// Umm al-Qura moves Isha from 90 to 120 minutes after Maghrib in Ramadan. Qatar also uses a fixed delay, but keeps 90.
    func params(ramadan: Bool) -> (fajr: Double, isha: Double?, ishaMinutes: Double, maghrib: Double?) {
        switch self {
        case .mwl: return (18, 17, 0, nil)
        case .isna: return (15, 15, 0, nil)
        case .egypt: return (19.5, 17.5, 0, nil)
        case .makkah: return (18.5, nil, ramadan ? 120 : 90, nil)
        case .karachi: return (18, 18, 0, nil)
        case .gulf: return (18.2, 18.2, 0, nil)
        case .kuwait: return (18, 17.5, 0, nil)
        case .qatar: return (18, nil, 90, nil)
        case .singapore: return (20, 18, 0, nil)
        case .france: return (12, 12, 0, nil)
        case .russia: return (16, 15, 0, nil)
        case .morocco: return (19, 17, 0, nil)
        case .tehran: return (17.7, 14, 0, 4.5)
        case .jafari: return (16, 14, 0, 4)
        }
    }
}

enum Prayer: String, CaseIterable, Identifiable {
    case fajr, sunrise, dhuhr, asr, maghrib, isha
    var id: String { rawValue }
    /// The name in the app language
    var name: String { Lang.isArabic ? arabic : englishName }

    var englishName: String {
        switch self {
        case .fajr: return "Fajr"
        case .sunrise: return "Sunrise"
        case .dhuhr: return "Dhuhr"
        case .asr: return "Asr"
        case .maghrib: return "Maghrib"
        case .isha: return "Isha"
        }
    }
    var arabic: String {
        switch self {
        case .fajr: return "الفجر"
        case .sunrise: return "الشروق"
        case .dhuhr: return "الظهر"
        case .asr: return "العصر"
        case .maghrib: return "المغرب"
        case .isha: return "العشاء"
        }
    }
    var symbol: String {
        switch self {
        case .fajr: return "sun.haze"
        case .sunrise: return "sunrise"
        case .dhuhr: return "sun.max"
        case .asr: return "sun.min"
        case .maghrib: return "sunset"
        case .isha: return "moon.stars"
        }
    }
}

/// Astronomical prayer time calculation (same formulas as the open PrayTimes algorithm).
enum PrayerCalculator {
    private static func rad(_ d: Double) -> Double { d * .pi / 180 }
    private static func deg(_ r: Double) -> Double { r * 180 / .pi }
    private static func dsin(_ d: Double) -> Double { sin(rad(d)) }
    private static func dcos(_ d: Double) -> Double { cos(rad(d)) }
    private static func dtan(_ d: Double) -> Double { tan(rad(d)) }
    private static func darcsin(_ x: Double) -> Double { deg(asin(x)) }
    private static func darccos(_ x: Double) -> Double { deg(acos(x)) }
    private static func darctan2(_ y: Double, _ x: Double) -> Double { deg(atan2(y, x)) }
    private static func darccot(_ x: Double) -> Double { deg(atan(1 / x)) }
    private static func fixAngle(_ a: Double) -> Double { a - 360 * floor(a / 360) }
    private static func fixHour(_ a: Double) -> Double { a - 24 * floor(a / 24) }
    private static func timeDiff(_ a: Double, _ b: Double) -> Double { fixHour(b - a) }

    private static func julian(_ year: Int, _ month: Int, _ day: Int) -> Double {
        var y = Double(year), m = Double(month)
        if m <= 2 { y -= 1; m += 12 }
        let a = floor(y / 100)
        let b = 2 - a + floor(a / 4)
        return floor(365.25 * (y + 4716)) + floor(30.6001 * (m + 1)) + Double(day) + b - 1524.5
    }

    private static func sunPosition(_ jd: Double) -> (decl: Double, eqt: Double) {
        let d = jd - 2451545.0
        let g = fixAngle(357.529 + 0.98560028 * d)
        let q = fixAngle(280.459 + 0.98564736 * d)
        let l = fixAngle(q + 1.915 * dsin(g) + 0.020 * dsin(2 * g))
        let e = 23.439 - 0.00000036 * d
        let ra = fixHour(darctan2(dcos(e) * dsin(l), dcos(l)) / 15)
        return (darcsin(dsin(e) * dsin(l)), q / 15 - ra)
    }

    /// `hijriOffset` is the user's Hijri date adjustment: it decides which days are Ramadan.
    static func times(for date: Date, latitude lat: Double, longitude lon: Double,
                      method: CalcMethod, hanafi: Bool, hijriOffset: Int, timeZone tz: TimeZone = .current) -> [Prayer: Date] {
        var cal = Calendar(identifier: .gregorian)
        cal.timeZone = tz
        let c = cal.dateComponents([.year, .month, .day], from: date)
        let start = cal.startOfDay(for: date)
        let jDate = julian(c.year!, c.month!, c.day!) - lon / (15 * 24)
        let tzHours = Double(tz.secondsFromGMT(for: start.addingTimeInterval(12 * 3600))) / 3600
        let p = method.params(ramadan: HijriDate(date, offset: hijriOffset, timeZone: tz).isRamadan)
        let asrFactor: Double = hanafi ? 2 : 1

        func midDay(_ t: Double) -> Double { fixHour(12 - sunPosition(jDate + t).eqt) }
        func sunAngleTime(_ angle: Double, _ t: Double, ccw: Bool = false) -> Double {
            let decl = sunPosition(jDate + t).decl
            let noon = midDay(t)
            let v = darccos((-dsin(angle) - dsin(decl) * dsin(lat)) / (dcos(decl) * dcos(lat))) / 15
            return noon + (ccw ? -v : v)
        }
        func asrTime(_ t: Double) -> Double {
            let decl = sunPosition(jDate + t).decl
            let angle = -darccot(asrFactor + dtan(abs(lat - decl)))
            return sunAngleTime(angle, t)
        }

        // initial guesses in hours
        var fajr = 5.0, sunrise = 6.0, dhuhr = 12.0, asr = 13.0, sunset = 18.0, maghrib = 18.0, isha = 18.0
        for _ in 0..<2 {
            fajr = sunAngleTime(p.fajr, fajr / 24, ccw: true)
            sunrise = sunAngleTime(0.833, sunrise / 24, ccw: true)
            dhuhr = midDay(dhuhr / 24)
            asr = asrTime(asr / 24)
            sunset = sunAngleTime(0.833, sunset / 24)
            maghrib = p.maghrib.map { sunAngleTime($0, maghrib / 24) } ?? sunset
            isha = p.isha.map { sunAngleTime($0, isha / 24) } ?? maghrib
        }

        let shift = tzHours - lon / 15
        fajr += shift; sunrise += shift; dhuhr += shift; asr += shift
        sunset += shift; maghrib += shift; isha += shift

        // High-latitude safety (angle-based rule)
        let night = timeDiff(sunset, sunrise)
        if !night.isNaN {
            let fajrPortion = p.fajr / 60 * night
            if fajr.isNaN || timeDiff(fajr, sunrise) > fajrPortion { fajr = sunrise - fajrPortion }
            if let ia = p.isha {
                let portion = ia / 60 * night
                if isha.isNaN || timeDiff(sunset, isha) > portion { isha = sunset + portion }
            }
            if let ma = p.maghrib {
                let portion = ma / 60 * night
                if maghrib.isNaN || timeDiff(sunset, maghrib) > portion { maghrib = sunset + portion }
            }
        }
        if p.isha == nil { isha = maghrib + p.ishaMinutes / 60 }

        var out: [Prayer: Date] = [:]
        let pairs: [(Prayer, Double)] = [(.fajr, fajr), (.sunrise, sunrise), (.dhuhr, dhuhr),
                                         (.asr, asr), (.maghrib, maghrib), (.isha, isha)]
        for (prayer, hours) in pairs where hours.isFinite {
            // round to the nearest minute
            let minutes = (hours * 60).rounded()
            out[prayer] = start.addingTimeInterval(minutes * 60)
        }
        return out
    }
}

struct PrayerSchedule {
    let today: [Prayer: Date]
    let next: Prayer
    let nextTime: Date

    init(now: Date, location: ResolvedLocation, settings: AppSettings) {
        let times = PrayerCalculator.times(for: now, latitude: location.latitude, longitude: location.longitude,
                                           method: settings.method, hanafi: settings.hanafiAsr,
                                           hijriOffset: settings.hijriOffset)
        today = times
        let upcoming = Prayer.allCases.filter { $0 != .sunrise }.first { (times[$0] ?? .distantPast) > now }
        if let n = upcoming, let t = times[n] {
            next = n; nextTime = t
        } else {
            let tomorrow = Calendar.current.date(byAdding: .day, value: 1, to: now)!
            let t = PrayerCalculator.times(for: tomorrow, latitude: location.latitude, longitude: location.longitude,
                                           method: settings.method, hanafi: settings.hanafiAsr,
                                           hijriOffset: settings.hijriOffset)
            next = .fajr; nextTime = t[.fajr] ?? tomorrow
        }
    }

    static func countdown(from now: Date, to target: Date) -> String {
        let s = max(0, Int(target.timeIntervalSince(now)))
        let h = s / 3600, m = (s % 3600) / 60
        if h > 0 { return Lang.hm(h, m) }
        if m > 0 { return Lang.minutes(m) }
        return Lang.seconds(s)
    }
}
