import AppKit
import SwiftUI
import ServiceManagement
import UniformTypeIdentifiers

enum AppTheme: String, CaseIterable, Identifiable {
    case system, light, dark
    var id: String { rawValue }
    var title: String {
        switch self {
        case .system: return "Match System"
        case .light: return "Light"
        case .dark: return "Dark"
        }
    }
    var appearance: NSAppearance? {
        switch self {
        case .system: return nil
        case .light: return NSAppearance(named: .aqua)
        case .dark: return NSAppearance(named: .darkAqua)
        }
    }
}

enum TempUnit: String, CaseIterable, Identifiable {
    case celsius, fahrenheit
    var id: String { rawValue }
    var title: String { self == .celsius ? "°C" : "°F" }
    func format(_ c: Double) -> String {
        let v = self == .celsius ? c : c * 9 / 5 + 32
        return "\(Int(v.rounded()))°"
    }
}

final class AppSettings: ObservableObject {
    static let shared = AppSettings()
    private let d = UserDefaults.standard

    @Published var theme: AppTheme { didSet { d.set(theme.rawValue, forKey: "theme"); applyTheme() } }
    @Published var method: CalcMethod { didSet { d.set(method.rawValue, forKey: "method") } }
    @Published var hanafiAsr: Bool { didSet { d.set(hanafiAsr, forKey: "hanafiAsr") } }
    @Published var useManualLocation: Bool { didSet { d.set(useManualLocation, forKey: "useManualLocation") } }
    @Published var manualLatitude: Double { didSet { d.set(manualLatitude, forKey: "manualLatitude") } }
    @Published var manualLongitude: Double { didSet { d.set(manualLongitude, forKey: "manualLongitude") } }
    @Published var manualCity: String { didSet { d.set(manualCity, forKey: "manualCity") } }
    @Published var tempUnit: TempUnit { didSet { d.set(tempUnit.rawValue, forKey: "tempUnit") } }
    @Published var historyLimit: Int { didSet { d.set(historyLimit, forKey: "historyLimit"); ClipboardStore.shared.trim() } }
    /// Main switch for every Athan and reminder
    @Published var remindersEnabled: Bool { didSet { d.set(remindersEnabled, forKey: "remindersEnabled") } }
    @Published var athanVoice: AthanVoice { didSet { d.set(athanVoice.rawValue, forKey: "athanVoice") } }
    @Published var prayerAlerts: [Prayer: AlertMode] {
        didSet { d.set(Dictionary(uniqueKeysWithValues: prayerAlerts.map { ($0.key.rawValue, $0.value.rawValue) }), forKey: "prayerAlerts") }
    }
    @Published var athanVolume: Double { didSet { d.set(athanVolume, forKey: "athanVolume"); AthanPlayer.shared.setVolume(athanVolume) } }
    @Published var reminderMinutes: Int { didSet { d.set(reminderMinutes, forKey: "reminderMinutes") } }
    @Published var hijriOffset: Int { didSet { d.set(hijriOffset, forKey: "hijriOffset") } }
    @Published var calendarMode: CalendarSystem { didSet { d.set(calendarMode.rawValue, forKey: "calendarMode") } }

    private init() {
        theme = AppTheme(rawValue: d.string(forKey: "theme") ?? "") ?? .system
        method = CalcMethod(rawValue: d.string(forKey: "method") ?? "") ?? .mwl
        hanafiAsr = d.bool(forKey: "hanafiAsr")
        useManualLocation = d.bool(forKey: "useManualLocation")
        manualLatitude = d.double(forKey: "manualLatitude")
        manualLongitude = d.double(forKey: "manualLongitude")
        manualCity = d.string(forKey: "manualCity") ?? ""
        tempUnit = TempUnit(rawValue: d.string(forKey: "tempUnit") ?? "") ?? .celsius
        let limit = d.integer(forKey: "historyLimit")
        historyLimit = limit == 0 ? 50 : limit
        remindersEnabled = d.object(forKey: "remindersEnabled") as? Bool ?? true
        athanVoice = AthanVoice(rawValue: d.string(forKey: "athanVoice") ?? "") ?? .makkah
        var alerts: [Prayer: AlertMode] = [:]
        for (k, v) in d.dictionary(forKey: "prayerAlerts") as? [String: String] ?? [:] {
            if let p = Prayer(rawValue: k), let m = AlertMode(rawValue: v) { alerts[p] = m }
        }
        prayerAlerts = alerts
        athanVolume = d.object(forKey: "athanVolume") as? Double ?? 0.8
        reminderMinutes = d.object(forKey: "reminderMinutes") as? Int ?? 10
        hijriOffset = d.integer(forKey: "hijriOffset")
        calendarMode = CalendarSystem(rawValue: d.string(forKey: "calendarMode") ?? "") ?? .gregorian
    }

    /// Five prayers default to the Athan; sunrise defaults to off.
    func alertMode(_ prayer: Prayer) -> AlertMode {
        prayerAlerts[prayer] ?? (prayer == .sunrise ? .off : .athan)
    }

    func setAlertMode(_ mode: AlertMode, for prayer: Prayer) {
        prayerAlerts[prayer] = mode
    }

    /// Athan → Notify → Off → Athan (sunrise: Notify ↔ Off)
    func cycleAlertMode(for prayer: Prayer) {
        let choices = AlertMode.choices(for: prayer)
        let i = choices.firstIndex(of: alertMode(prayer)) ?? 0
        setAlertMode(choices[(i + 1) % choices.count], for: prayer)
    }

    func applyTheme() {
        NSApp.appearance = theme.appearance
    }
}

struct ResolvedLocation {
    let latitude: Double
    let longitude: Double
    let name: String
}

func resolvedLocation(_ s: AppSettings, _ p: LocationProvider) -> ResolvedLocation? {
    if s.useManualLocation {
        guard s.manualLatitude != 0 || s.manualLongitude != 0 else { return nil }
        return ResolvedLocation(latitude: s.manualLatitude, longitude: s.manualLongitude,
                                name: s.manualCity.isEmpty ? "Custom location" : s.manualCity)
    }
    guard let c = p.coordinate else { return nil }
    return ResolvedLocation(latitude: c.latitude, longitude: c.longitude, name: p.city ?? "Current location")
}

// MARK: - Settings window

final class SettingsWindowController {
    private static var window: NSWindow?

    static func show() {
        if window == nil {
            let w = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 500, height: 680),
                             styleMask: [.titled, .closable], backing: .buffered, defer: false)
            w.title = "NotchHub Settings"
            w.isReleasedWhenClosed = false
            w.contentView = NSHostingView(rootView: SettingsView())
            w.center()
            window = w
        }
        NSApp.activate(ignoringOtherApps: true)
        window?.makeKeyAndOrderFront(nil)
    }
}

extension SettingsWindowController {
    /// Testing aid: scrolls the settings form down to `y` points.
    static func scroll(to y: Double) {
        func find(_ v: NSView) -> NSScrollView? {
            if let s = v as? NSScrollView { return s }
            for sub in v.subviews { if let s = find(sub) { return s } }
            return nil
        }
        guard let view = NSApp.windows.first(where: { $0.title == "NotchHub Settings" })?.contentView,
              let scroll = find(view) else { return }
        scroll.contentView.scroll(to: NSPoint(x: 0, y: y))
        scroll.reflectScrolledClipView(scroll.contentView)
    }
}

final class SettingsUIState: ObservableObject {
    @Published var citySearch = ""
    @Published var searchMessage = ""
    @Published var launchAtLogin = SMAppService.mainApp.status == .enabled
    @Published var loginError = ""
    @Published var athanMessage = ""
    @Published var refresh = 0   // bumped after a recording is added or removed
}

struct SettingsView: View {
    @ObservedObject var settings = AppSettings.shared
    @ObservedObject var location = LocationProvider.shared
    @ObservedObject var player = AthanPlayer.shared
    @ObservedObject var reminder = PrayerReminder.shared
    @StateObject private var ui = SettingsUIState()

    var body: some View {
        Form {
            Section("Appearance") {
                Picker("Theme", selection: $settings.theme) {
                    ForEach(AppTheme.allCases) { Text($0.title).tag($0) }
                }
                .pickerStyle(.segmented)
                Picker("Temperature", selection: $settings.tempUnit) {
                    ForEach(TempUnit.allCases) { Text($0.title).tag($0) }
                }
                .pickerStyle(.segmented)
            }

            Section("Prayer Times") {
                Picker("Calculation method", selection: $settings.method) {
                    ForEach(CalcMethod.allCases) { Text($0.title).tag($0) }
                }
                Picker("Asr", selection: $settings.hanafiAsr) {
                    Text("Standard (Shafi, Maliki, Hanbali)").tag(false)
                    Text("Hanafi").tag(true)
                }
                Picker("Location", selection: $settings.useManualLocation) {
                    Text("Automatic").tag(false)
                    Text("Choose a city").tag(true)
                }
                .pickerStyle(.segmented)

                if settings.useManualLocation {
                    HStack {
                        TextField("City, country", text: $ui.citySearch)
                            .onSubmit(findCity)
                        Button("Find", action: findCity)
                    }
                    if !settings.manualCity.isEmpty {
                        LabeledContent("Selected", value: settings.manualCity)
                    }
                    if !ui.searchMessage.isEmpty {
                        Text(ui.searchMessage).font(.caption).foregroundStyle(.secondary)
                    }
                } else {
                    LabeledContent("Current", value: location.city ?? "Unknown")
                    if !location.status.isEmpty {
                        Text(location.status).font(.caption).foregroundStyle(.secondary)
                    }
                    if location.denied {
                        Button("Open Location Settings") { PrivacySettings.openLocation() }
                    } else {
                        Button("Refresh location") { location.start(force: true) }
                    }
                }
            }

            Section("Hijri Date") {
                Stepper(value: $settings.hijriOffset, in: -2...2) {
                    LabeledContent("Adjust by", value: settings.hijriOffset == 0 ? "No change"
                                   : "\(settings.hijriOffset > 0 ? "+" : "")\(settings.hijriOffset) day\(abs(settings.hijriOffset) == 1 ? "" : "s")")
                }
                let h = HijriDate(Date(), offset: settings.hijriOffset)
                LabeledContent("Today", value: "\(h.english)  ·  \(h.arabic)")
                Text("Based on the Umm al-Qura calendar. Adjust it if your country's moon sighting differs.")
                    .font(.caption).foregroundStyle(.secondary)
            }

            Section("Prayer Alerts") {
                Toggle(isOn: $settings.remindersEnabled) {
                    Text("Prayer alerts")
                    Text("Turn off to silence every Athan and reminder.")
                }
                if settings.remindersEnabled {
                    ForEach(Prayer.allCases) { p in
                        Picker(selection: Binding(get: { settings.alertMode(p) },
                                                  set: { settings.setAlertMode($0, for: p) })) {
                            ForEach(AlertMode.choices(for: p)) { Text($0.title).tag($0) }
                        } label: {
                            HStack(spacing: 6) {
                                Image(systemName: p.symbol).frame(width: 18)
                                Text(p.name)
                                Text(p.arabic).foregroundStyle(.secondary)
                            }
                        }
                        .pickerStyle(.segmented)
                    }
                    Text("Athan plays the call to prayer. Notify shows a banner with a short sound. Sunrise has no Athan; Notify tells you Fajr time has ended.")
                        .font(.caption).foregroundStyle(.secondary)
                    Picker("Remind me before", selection: $settings.reminderMinutes) {
                        Text("Off").tag(0)
                        ForEach([5, 10, 15, 20, 30], id: \.self) { Text("\($0) minutes").tag($0) }
                    }
                    notificationStatusRow
                }
            }

            Section("Athan Voice") {
                Picker("Athan", selection: $settings.athanVoice) {
                    ForEach(AthanVoice.allCases) { Text($0.title).tag($0) }
                }
                .pickerStyle(.segmented)
                athanFileRow(fajr: false)
                athanFileRow(fajr: true)
                HStack {
                    Text("Volume")
                    Slider(value: $settings.athanVolume, in: 0.1...1)
                }
                if !ui.athanMessage.isEmpty {
                    Text(ui.athanMessage).font(.caption).foregroundStyle(.secondary)
                }
                HStack {
                    Text("Recordings are kept in the Adhan folder.").font(.caption).foregroundStyle(.secondary)
                    Spacer()
                    Button("Open folder") {
                        try? FileManager.default.createDirectory(at: AthanLibrary.folder, withIntermediateDirectories: true)
                        NSWorkspace.shared.open(AthanLibrary.folder)
                    }
                    .controlSize(.small)
                }
            }

            Section("Clipboard") {
                Stepper("Keep last \(settings.historyLimit) items", value: $settings.historyLimit, in: 10...300, step: 10)
                Text("Pinned items are always kept. Copies from password managers are ignored.")
                    .font(.caption).foregroundStyle(.secondary)
                Button("Clear history (keeps pinned)", role: .destructive) {
                    ClipboardStore.shared.clearUnpinned()
                }
            }

            Section("General") {
                Toggle("Open at login", isOn: $ui.launchAtLogin)
                    .onChange(of: ui.launchAtLogin) { on in
                        do {
                            if on { try SMAppService.mainApp.register() } else { try SMAppService.mainApp.unregister() }
                            ui.loginError = ""
                        } catch {
                            ui.loginError = "Could not change this: \(error.localizedDescription)"
                        }
                    }
                if !ui.loginError.isEmpty {
                    Text(ui.loginError).font(.caption).foregroundStyle(.red)
                }
                Button("Quit NotchHub") { NSApp.terminate(nil) }
            }
        }
        .formStyle(.grouped)
        .frame(width: 500, height: 680)
        .onAppear {
            reminder.refreshPermission()
            location.refreshPermission()
        }
    }

    @ViewBuilder private var notificationStatusRow: some View {
        if !reminder.notificationsAllowed {
            HStack(alignment: .top, spacing: 8) {
                Image(systemName: "exclamationmark.triangle.fill").foregroundStyle(.orange)
                VStack(alignment: .leading, spacing: 4) {
                    Text(reminder.notificationStatus == .notDetermined
                         ? "NotchHub has not been allowed to send notifications yet."
                         : "Notifications are turned off for NotchHub.")
                    Text("The Athan still plays. Reminders open the notch and show there instead.")
                        .font(.caption).foregroundStyle(.secondary)
                    Button(reminder.notificationStatus == .notDetermined ? "Allow Notifications" : "Open Notification Settings") {
                        reminder.askForNotifications()
                    }
                    .controlSize(.small)
                }
            }
        }
    }

    @ViewBuilder private func athanFileRow(fajr: Bool) -> some View {
        let voice = settings.athanVoice
        let file = AthanLibrary.file(voice, fajr: fajr)
        let _ = ui.refresh
        HStack {
            VStack(alignment: .leading, spacing: 2) {
                Text(fajr ? "\(voice.title) · Fajr (optional)" : "\(voice.title) · \(voice.arabic)")
                Text(file?.lastPathComponent ?? (fajr ? "Not set — the regular Athan is used" : "No recording yet"))
                    .font(.caption).foregroundStyle(file == nil ? .orange : .secondary)
            }
            Spacer()
            if file != nil {
                Button {
                    if player.isPlaying { player.stop() } else { player.play(voice, for: fajr ? .fajr : nil) }
                } label: {
                    Image(systemName: player.isPlaying ? "stop.fill" : "play.fill")
                }
                .help(player.isPlaying ? "Stop" : "Preview")
                Button("Remove") {
                    player.stop()
                    AthanLibrary.remove(voice, fajr: fajr)
                    ui.refresh += 1
                }
            }
            Button(file == nil ? "Choose file…" : "Replace…") { chooseAthan(voice, fajr: fajr) }
        }
        .controlSize(.small)
    }

    private func chooseAthan(_ voice: AthanVoice, fajr: Bool) {
        let panel = NSOpenPanel()
        panel.allowedContentTypes = [.audio]
        panel.allowsMultipleSelection = false
        panel.message = "Choose the \(voice.title) Athan recording\(fajr ? " for Fajr" : "")"
        NSApp.activate(ignoringOtherApps: true)
        guard panel.runModal() == .OK, let url = panel.url else { return }
        do {
            try AthanLibrary.install(url, voice: voice, fajr: fajr)
            ui.athanMessage = "Added \(url.lastPathComponent) as the \(voice.title) Athan\(fajr ? " for Fajr" : "")."
        } catch {
            ui.athanMessage = "Could not add this file: \(error.localizedDescription)"
        }
        ui.refresh += 1
    }

    private func findCity() {
        let q = ui.citySearch.trimmingCharacters(in: .whitespaces)
        guard !q.isEmpty else { return }
        ui.searchMessage = "Searching…"
        CLGeocoderHelper.find(q) { result in
            switch result {
            case .success(let r):
                settings.manualLatitude = r.latitude
                settings.manualLongitude = r.longitude
                settings.manualCity = r.name
                ui.searchMessage = String(format: "Found: %.4f, %.4f", r.latitude, r.longitude)
            case .failure:
                ui.searchMessage = "City not found. Try \"City, Country\"."
            }
        }
    }
}
