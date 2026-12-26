import AppKit

/// Testing aid for the README pictures: `--demo` fills the panel with sample data — a sample clipboard,
/// Makkah as the place, a sample video and sample Salah ticks — instead of what is on this Mac.
/// Nothing is read from or saved to the Mac's own clipboard history, location or settings.
enum Demo {
    static let active = CommandLine.arguments.contains("--demo")

    /// The samples are made before the panel's language is set, so read it from the command line
    static var arabic: Bool {
        let args = CommandLine.arguments
        return args.contains("--render-arabic") ? true : args.contains("--render-english") ? false : Lang.isArabic
    }

    static var location: ResolvedLocation {
        ResolvedLocation(latitude: 21.4225, longitude: 39.8262, name: L("Makkah, Saudi Arabia"))
    }

    static func clipboard() -> [ClipItem] {
        let now = Date()
        let texts: [(String, Double, Bool)] = arabic
            ? [("سبحان الله وبحمده، سبحان الله العظيم", 2, true),
               ("اجتماع الفريق الساعة 4:30 عصرًا", 9, false),
               ("https://github.com/Hunnuz13/NotchHub", 25, false),
               ("قائمة المشتريات: تمر، حليب، خبز", 70, false),
               ("رقم الحجز: 7Q4-K29", 180, false)]
            : [("SubhanAllahi wa bihamdihi, SubhanAllahil Azeem", 2, true),
               ("Team meeting at 4:30 PM", 9, false),
               ("https://github.com/Hunnuz13/NotchHub", 25, false),
               ("Shopping: dates, milk, bread", 70, false),
               ("Booking reference: 7Q4-K29", 180, false)]
        return texts.map { ClipItem(kind: .text, text: $0.0, date: now.addingTimeInterval(-$0.1 * 60), pinned: $0.2) }
    }

    static func nowPlaying() -> NowPlayingInfo {
        NowPlayingInfo(title: arabic ? "سورة الملك — تلاوة هادئة" : "Surah Al-Mulk — calm recitation",
                       artist: arabic ? "تلاوات يومية" : "Daily Recitations", bundleID: "com.apple.Safari",
                       playing: true, duration: 734, elapsed: 205, timestamp: Date(), rate: 1,
                       canPlayPause: true, canSeek: true, canPlay: true, canPause: true)
    }

    /// Apps making sound: Anghami when it is installed, and Music
    static func sound() -> [SoundEntry] {
        let now = Date()
        return ["/Applications/Anghami.app", "/System/Applications/Music.app"].enumerated().compactMap { i, path in
            let url = URL(fileURLWithPath: path)
            guard let id = Bundle(url: url)?.bundleIdentifier else { return nil }
            var name = FileManager.default.displayName(atPath: path)
            if name.hasSuffix(".app") { name.removeLast(4) }
            return SoundEntry(app: SoundApp(bundleID: id, name: name, url: url), since: now.addingTimeInterval(Double(-i)))
        }
    }

    static func salah() {
        let cal = Calendar.current
        func k(_ back: Int) -> String { SalahLog.key(cal.date(byAdding: .day, value: -back, to: Date())!) }
        SalahLog.shared.showSample([k(0): ["fajr", "dhuhr"], k(1): ["fajr", "dhuhr", "asr", "maghrib", "isha"],
                                    k(2): ["fajr", "asr", "isha"], k(3): ["fajr", "dhuhr", "asr", "maghrib", "isha"],
                                    k(5): ["maghrib"], k(6): ["fajr", "dhuhr", "asr", "maghrib", "isha"]])
    }
}
