import AppKit
import AVFoundation
import UserNotifications

enum AthanVoice: String, CaseIterable, Identifiable {
    case makkah, madinah, aqsa
    var id: String { rawValue }
    var title: String {
        switch self {
        case .makkah: return L("Makkah")
        case .madinah: return L("Madinah")
        case .aqsa: return L("Al-Aqsa")
        }
    }
    var arabic: String {
        switch self {
        case .makkah: return "المسجد الحرام"
        case .madinah: return "المسجد النبوي"
        case .aqsa: return "المسجد الأقصى"
        }
    }
}

/// What happens at a prayer's time.
enum AlertMode: String, CaseIterable, Identifiable {
    case athan, notify, off
    var id: String { rawValue }
    var title: String {
        switch self {
        case .athan: return L("Athan")
        case .notify: return L("Notify")
        case .off: return L("Off")
        }
    }
    var symbol: String {
        switch self {
        case .athan: return "speaker.wave.2.fill"
        case .notify: return "bell.fill"
        case .off: return "bell.slash"
        }
    }
    static func choices(for prayer: Prayer) -> [AlertMode] {
        prayer == .sunrise ? [.notify, .off] : allCases
    }
}

extension Notification.Name {
    /// Asks the notch to open briefly, to show a reminder when notifications are not allowed.
    static let notchHubFlash = Notification.Name("NotchHubFlash")
}

/// Opens the matching page of System Settings.
enum PrivacySettings {
    static func openLocation() {
        open("x-apple.systempreferences:com.apple.preference.security?Privacy_LocationServices")
    }
    static func openNotifications() {
        open("x-apple.systempreferences:com.apple.Notifications-Settings.extension")
    }
    private static func open(_ s: String) {
        if let url = URL(string: s) { NSWorkspace.shared.open(url) }
    }
}

/// Athan recordings live in ~/Library/Application Support/NotchHub/Adhan, one file per voice:
/// makkah.mp3, madinah.mp3, aqsa.mp3 — and optionally makkah_fajr.mp3 etc. for Fajr.
/// Files placed in the app bundle's Resources/Adhan folder are used as a fallback.
enum AthanLibrary {
    static let extensions = ["mp3", "m4a", "aac", "wav", "aiff", "caf"]

    static var folder: URL {
        let base = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
        return base.appendingPathComponent("NotchHub/Adhan", isDirectory: true)
    }

    private static func baseName(_ voice: AthanVoice, fajr: Bool) -> String {
        fajr ? "\(voice.rawValue)_fajr" : voice.rawValue
    }

    /// The exact file for this slot, without falling back from Fajr to the regular one.
    static func file(_ voice: AthanVoice, fajr: Bool) -> URL? {
        let name = baseName(voice, fajr: fajr)
        let dirs = [folder, Bundle.main.resourceURL?.appendingPathComponent("Adhan")].compactMap { $0 }
        for dir in dirs {
            for ext in extensions {
                let url = dir.appendingPathComponent(name).appendingPathExtension(ext)
                if FileManager.default.fileExists(atPath: url.path) { return url }
            }
        }
        return nil
    }

    /// The file to play: the Fajr recording for Fajr when there is one, otherwise the regular one.
    static func playable(_ voice: AthanVoice, for prayer: Prayer?) -> URL? {
        if prayer == .fajr, let f = file(voice, fajr: true) { return f }
        return file(voice, fajr: false)
    }

    static func install(_ source: URL, voice: AthanVoice, fajr: Bool) throws {
        try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        remove(voice, fajr: fajr)
        let ext = source.pathExtension.lowercased()
        let dest = folder.appendingPathComponent(baseName(voice, fajr: fajr)).appendingPathExtension(ext)
        try FileManager.default.copyItem(at: source, to: dest)
    }

    static func remove(_ voice: AthanVoice, fajr: Bool) {
        for ext in extensions {
            try? FileManager.default.removeItem(at: folder.appendingPathComponent(baseName(voice, fajr: fajr)).appendingPathExtension(ext))
        }
    }
}

final class AthanPlayer: NSObject, ObservableObject, AVAudioPlayerDelegate {
    static let shared = AthanPlayer()

    @Published private(set) var isPlaying = false
    /// The prayer the Athan is playing for; nil for a preview
    @Published private(set) var prayer: Prayer?

    private var player: AVAudioPlayer?

    /// Returns false when no recording is set up for this voice (a short alert sound plays instead).
    @discardableResult
    func play(_ voice: AthanVoice, for prayer: Prayer?) -> Bool {
        stop()
        guard let url = AthanLibrary.playable(voice, for: prayer),
              let p = try? AVAudioPlayer(contentsOf: url) else {
            NSSound(named: "Glass")?.play()
            return false
        }
        p.delegate = self
        p.volume = Float(AppSettings.shared.athanVolume)
        p.prepareToPlay()
        guard p.play() else { return false }
        player = p
        self.prayer = prayer
        isPlaying = true
        return true
    }

    func stop() {
        player?.stop()
        player = nil
        prayer = nil
        isPlaying = false
    }

    func setVolume(_ v: Double) { player?.volume = Float(v) }

    func audioPlayerDidFinishPlaying(_ player: AVAudioPlayer, successfully flag: Bool) {
        DispatchQueue.main.async { self.stop() }
    }
}

/// Plays the Athan at each enabled prayer time and posts reminders, whether the panel is open or not.
struct ReminderBanner: Equatable {
    let title: String
    let body: String
    let until: Date
}

final class PrayerReminder: NSObject, ObservableObject, UNUserNotificationCenterDelegate {
    static let shared = PrayerReminder()

    /// Whether macOS lets NotchHub show notification banners
    @Published private(set) var notificationStatus: UNAuthorizationStatus = .notDetermined
    @Published private(set) var bannersEnabled = true
    /// Shown inside the notch when notifications are not allowed
    @Published var banner: ReminderBanner?

    var notificationsAllowed: Bool {
        (notificationStatus == .authorized || notificationStatus == .provisional) && bannersEnabled
    }

    private var timer: Timer?
    private var fired = Set<String>()
    private static let stopAction = "STOP_ATHAN"
    private static let athanCategory = "ATHAN"
    /// Only fire within this many seconds after the moment, so waking the Mac from sleep
    /// hours later does not start an old Athan.
    private static let window: TimeInterval = 120

    func start() {
        let center = UNUserNotificationCenter.current()
        center.delegate = self
        center.requestAuthorization(options: [.alert, .sound]) { [weak self] _, _ in self?.refreshPermission() }
        updateCategories()

        guard timer == nil else { return }
        let t = Timer(timeInterval: 10, repeats: true) { [weak self] _ in self?.tick() }
        RunLoop.main.add(t, forMode: .common)
        timer = t
        tick()
    }

    /// The "Stop Athan" button on notifications, in the app language.
    func updateCategories() {
        let stop = UNNotificationAction(identifier: Self.stopAction, title: L("Stop Athan"), options: [])
        UNUserNotificationCenter.current().setNotificationCategories([UNNotificationCategory(identifier: Self.athanCategory, actions: [stop],
                                                                 intentIdentifiers: [], options: [])])
    }

    func refreshPermission() {
        UNUserNotificationCenter.current().getNotificationSettings { st in
            DispatchQueue.main.async {
                if self.notificationStatus != st.authorizationStatus { self.notificationStatus = st.authorizationStatus }
                let banners = st.alertSetting != .disabled
                if self.bannersEnabled != banners { self.bannersEnabled = banners }
            }
        }
    }

    /// Asks again for notifications; macOS only asks once, so after a "Don't Allow" this opens System Settings.
    func askForNotifications() {
        if notificationStatus == .notDetermined {
            UNUserNotificationCenter.current().requestAuthorization(options: [.alert, .sound]) { [weak self] _, _ in
                self?.refreshPermission()
            }
        } else {
            PrivacySettings.openNotifications()
        }
    }

    private func tick() {
        refreshPermission()
        let s = AppSettings.shared
        guard s.remindersEnabled, let loc = resolvedLocation(s, LocationProvider.shared) else { return }
        let now = Date()
        let times = PrayerCalculator.times(for: now, latitude: loc.latitude, longitude: loc.longitude,
                                           method: s.method, hanafi: s.hanafiAsr)
        let day = Calendar.current.dateComponents([.year, .month, .day], from: now)
        let dayKey = "\(day.year!)-\(day.month!)-\(day.day!)"
        fired = fired.filter { $0.hasPrefix(dayKey) }
        if let b = banner, b.until < now { banner = nil }

        for prayer in Prayer.allCases {
            let mode = s.alertMode(prayer)
            guard mode != .off, let time = times[prayer] else { continue }

            if s.reminderMinutes > 0 {
                let before = time.addingTimeInterval(-Double(s.reminderMinutes) * 60)
                let key = "\(dayKey)-\(prayer.rawValue)-before"
                if now >= before && now < before + Self.window && !fired.contains(key) {
                    fired.insert(key)
                    let mins = Lang.isArabic ? Lang.arabicMinutes(s.reminderMinutes) : "\(s.reminderMinutes)"
                    let clock = time.formatted(Date.FormatStyle(date: .omitted, time: .shortened).locale(Lang.locale))
                    alert(title: L("{0} in {1} minutes", prayer.name, mins),
                          body: Lang.isArabic ? clock : "\(clock) · \(prayer.arabic)", athan: false)
                }
            }

            let key = "\(dayKey)-\(prayer.rawValue)-due"
            guard now >= time && now < time + Self.window && !fired.contains(key) else { continue }
            fired.insert(key)
            if prayer == .sunrise {
                alert(title: L("Sunrise · Fajr time has ended"),
                      body: Lang.isArabic ? "Sunrise · Fajr time has ended" : "الشروق · انتهى وقت صلاة الفجر", athan: false)
            } else if mode == .athan {
                let played = AthanPlayer.shared.play(s.athanVoice, for: prayer)
                alert(title: L("It's time for {0}", prayer.name),
                      body: played ? L("Athan {0}", s.athanVoice.title) : L("Add an Athan recording in Settings"),
                      athan: true)
            } else {
                alert(title: L("It's time for {0}", prayer.name), body: otherLanguageLine(prayer), athan: false)
            }
        }
    }

    /// The same message in the other language, as the second line
    private func otherLanguageLine(_ prayer: Prayer) -> String {
        Lang.isArabic ? "It's time for \(prayer.englishName)" : "حان الآن موعد صلاة \(prayer.arabic)"
    }

    func showInNotch(title: String, body: String, seconds: TimeInterval = 30) {
        banner = ReminderBanner(title: title, body: body, until: Date().addingTimeInterval(seconds))
        NotificationCenter.default.post(name: .notchHubFlash, object: nil)
    }

    /// A notification banner when allowed; otherwise the notch opens and shows the reminder itself.
    private func alert(title: String, body: String, athan: Bool) {
        if notificationsAllowed {
            notify(title: title, body: body, athan: athan)
            return
        }
        if !athan { NSSound(named: "Glass")?.play() }
        showInNotch(title: title, body: body, seconds: athan ? 120 : 30)
    }

    private func notify(title: String, body: String, athan: Bool) {
        let content = UNMutableNotificationContent()
        content.title = title
        content.body = body
        if athan { content.categoryIdentifier = Self.athanCategory } else { content.sound = .default }
        UNUserNotificationCenter.current().add(UNNotificationRequest(identifier: UUID().uuidString, content: content, trigger: nil))
    }

    func userNotificationCenter(_ center: UNUserNotificationCenter, willPresent notification: UNNotification,
                                withCompletionHandler completionHandler: @escaping (UNNotificationPresentationOptions) -> Void) {
        completionHandler([.banner, .list])
    }

    func userNotificationCenter(_ center: UNUserNotificationCenter, didReceive response: UNNotificationResponse,
                                withCompletionHandler completionHandler: @escaping () -> Void) {
        if response.actionIdentifier == Self.stopAction {
            DispatchQueue.main.async { AthanPlayer.shared.stop() }
        }
        completionHandler()
    }
}

// MARK: - Hijri date

struct HijriDate {
    let day: Int
    let month: Int
    let year: Int

    static let monthsEnglish = ["Muharram", "Safar", "Rabi al-Awwal", "Rabi al-Thani", "Jumada al-Ula", "Jumada al-Akhirah",
                                "Rajab", "Sha'ban", "Ramadan", "Shawwal", "Dhu al-Qa'dah", "Dhu al-Hijjah"]
    static let monthsArabic = ["محرم", "صفر", "ربيع الأول", "ربيع الآخر", "جمادى الأولى", "جمادى الآخرة",
                               "رجب", "شعبان", "رمضان", "شوال", "ذو القعدة", "ذو الحجة"]

    /// `offset` shifts the date by whole days to match local moon sighting.
    init(_ date: Date, offset: Int = 0) {
        let cal = Calendar(identifier: .islamicUmmAlQura)
        let shifted = cal.date(byAdding: .day, value: offset, to: date) ?? date
        let c = cal.dateComponents([.day, .month, .year], from: shifted)
        day = c.day ?? 1
        month = c.month ?? 1
        year = c.year ?? 1
    }

    var monthEnglish: String { Self.monthsEnglish[(month - 1) % 12] }
    var monthArabic: String { Self.monthsArabic[(month - 1) % 12] }
    static let monthsShort = ["Muh.", "Saf.", "Rab. I", "Rab. II", "Jum. I", "Jum. II",
                              "Rajab", "Sha.", "Ram.", "Shaw.", "Dhul-Q.", "Dhul-H."]
    var monthShort: String { Self.monthsShort[(month - 1) % 12] }

    /// Month names in the app language
    static var monthsLocal: [String] { Lang.isArabic ? monthsArabic : monthsEnglish }
    var monthLocal: String { Lang.isArabic ? monthArabic : monthEnglish }
    var monthShortLocal: String { Lang.isArabic ? monthArabic : monthShort }
    /// "10 Rajab 1448 AH", or "10 رجب 1448 هـ" in Arabic (Western digits)
    var local: String { Lang.isArabic ? "\(day) \(monthArabic) \(year) هـ" : english }
    /// Both dates on one line, the app language first: "10 Rajab 1448 AH  ·  ١٠ رجب ١٤٤٨ هـ"
    var bothLanguages: String {
        // The English date is kept left-to-right inside an Arabic line
        Lang.isArabic ? "\(local)  ·  \u{2066}\(english)\u{2069}" : "\(english)  ·  \(arabic)"
    }
    var english: String { "\(day) \(monthEnglish) \(year) AH" }
    var arabic: String { "\(Self.arabicDigits(day)) \(monthArabic) \(Self.arabicDigits(year)) هـ" }

    static func arabicDigits(_ n: Int) -> String {
        let digits = Array("٠١٢٣٤٥٦٧٨٩")
        return String(String(n).map { c in c.wholeNumberValue.map { digits[$0] } ?? c })
    }
}
