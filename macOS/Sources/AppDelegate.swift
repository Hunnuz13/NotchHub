import AppKit
import Combine
import SwiftUI

final class AppDelegate: NSObject, NSApplicationDelegate {
    private var notch: NotchController!
    private var statusItem: NSStatusItem!
    private var stopAthanItem: NSMenuItem!
    private var stopAthanSeparator: NSMenuItem!
    private var athanWatch: AnyCancellable?
    private var languageWatch: AnyCancellable?
    private var settingsItem: NSMenuItem!
    private var quitItem: NSMenuItem!

    func applicationWillTerminate(_ notification: Notification) {
        NowPlaying.shared.stop()
    }

    func applicationDidFinishLaunching(_ notification: Notification) {
        AppSettings.shared.applyTheme()
        _ = ClipboardStore.shared
        if let i = CommandLine.arguments.firstIndex(of: "--simulate-width"), i + 1 < CommandLine.arguments.count,
           let w = Double(CommandLine.arguments[i + 1]) {
            NotchLayout.simulatedScreenWidth = w   // testing aid
        }
        if let i = CommandLine.arguments.firstIndex(of: "--simulate-height"), i + 1 < CommandLine.arguments.count,
           let h = Double(CommandLine.arguments[i + 1]) {
            NotchLayout.simulatedScreenHeight = h   // testing aid
        }
        notch = NotchController()
        LocationProvider.shared.start()
        SystemMonitor.shared.startPowerWatch()
        PrayerReminder.shared.start()
        NowPlaying.shared.start()
        SoundActivity.shared.start()
        setupStatusItem()
        setupEditMenu()
        // Opened again by Check for Updates: say so in the notch
        if CommandLine.arguments.contains("--updated") {
            DispatchQueue.main.asyncAfter(deadline: .now() + 1) {
                PrayerReminder.shared.showInNotch(title: "NotchHub \(UpdateChecker.currentVersion)",
                                                 body: L("NotchHub was updated to version {0}.", UpdateChecker.currentVersion), seconds: 8)
            }
        }
        if CommandLine.arguments.contains("--show") { notch.setPinnedOpen(true) }   // testing aid
        // Testing aids: open Settings, or show a sample reminder inside the notch
        if CommandLine.arguments.contains("--settings") {
            SettingsWindowController.show()
            if let i = CommandLine.arguments.firstIndex(of: "--scroll"), i + 1 < CommandLine.arguments.count,
               let y = Double(CommandLine.arguments[i + 1]) {
                DispatchQueue.main.asyncAfter(deadline: .now() + 1) { SettingsWindowController.scroll(to: y) }
            }
        }
        // Testing aid: --render-panel FILE.png draws the open panel into an image and quits
        // (with --render-arabic, --render-dark, --render-salah for sample ticks kept in memory only)
        if let i = CommandLine.arguments.firstIndex(of: "--render-panel"), i + 1 < CommandLine.arguments.count {
            let args = CommandLine.arguments
            if args.contains("--render-arabic") { Lang.testArabic = true }
            if args.contains("--render-english") { Lang.testArabic = false }
            if args.contains("--render-salah") {
                let cal = Calendar.current
                func k(_ back: Int) -> String { SalahLog.key(cal.date(byAdding: .day, value: -back, to: Date())!) }
                SalahLog.shared.showSample([k(0): ["fajr", "dhuhr"], k(1): ["fajr", "dhuhr", "asr", "maghrib", "isha"],
                                            k(2): ["fajr", "asr", "isha"], k(3): ["fajr", "dhuhr", "asr", "maghrib", "isha"],
                                            k(5): ["maghrib"]])
            }
            let path = args[i + 1], dark = args.contains("--render-dark")
            DispatchQueue.main.asyncAfter(deadline: .now() + 4) {
                MainActor.assumeIsolated { Self.renderPanel(to: path, dark: dark) }
                exit(0)
            }
        }
        if Demo.active { Demo.salah() }
        // Testing aid for the README pictures: --render-window FILE.png draws the open panel the way it looks on
        // screen, buttons and menus included (with --render-arabic / --render-english, --render-dark, --demo)
        if let i = CommandLine.arguments.firstIndex(of: "--render-window"), i + 1 < CommandLine.arguments.count {
            let args = CommandLine.arguments
            if args.contains("--render-arabic") { Lang.testArabic = true }
            if args.contains("--render-english") { Lang.testArabic = false }
            let path = args[i + 1], dark = args.contains("--render-dark")
            DispatchQueue.main.asyncAfter(deadline: .now() + 2) {
                MainActor.assumeIsolated { Self.renderWindow(to: path, dark: dark) }
            }
        }
        // Testing aid: start "Check for Updates" right away
        if CommandLine.arguments.contains("--check-updates") { UpdateChecker.shared.check() }
        // Testing aid: --select-day N clicks day N of this month; --hijri shows the Hijri calendar
        if CommandLine.arguments.contains("--hijri") { AppSettings.shared.calendarMode = .hijri }
        if let i = CommandLine.arguments.firstIndex(of: "--select-day"), i + 1 < CommandLine.arguments.count,
           let n = Int(CommandLine.arguments[i + 1]) {
            var c = Calendar.current.dateComponents([.year, .month], from: Date())
            c.day = n
            CalendarUIState.shared.selected = Calendar.current.date(from: c)
        }
        // Testing aid: --click X Y [X Y …] clicks those screen points (top-left origin), one per second
        if let i = CommandLine.arguments.firstIndex(of: "--click") {
            let nums = CommandLine.arguments[(i + 1)...].compactMap { Double($0) }
            for k in stride(from: 0, to: nums.count - 1, by: 2) {
                DispatchQueue.main.asyncAfter(deadline: .now() + 1.5 + Double(k / 2)) {
                    self.notch.testClick(x: nums[k], y: nums[k + 1])
                }
            }
        }
        if CommandLine.arguments.contains("--test-reminder") {
            DispatchQueue.main.asyncAfter(deadline: .now() + 1) { PrayerReminder.shared.showInNotch(title: L("{0} in {1} minutes", Prayer.dhuhr.name, Lang.isArabic ? Lang.arabicMinutes(10) : "10"), body: "11:53 AM · الظهر") }
        }
    }

    private func setupStatusItem() {
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
        if let button = statusItem.button {
            button.image = NSImage(systemSymbolName: "rectangle.topthird.inset.filled", accessibilityDescription: "NotchHub")
        }
        let menu = NSMenu()
        stopAthanItem = NSMenuItem(title: L("Stop Athan"), action: #selector(stopAthan), keyEquivalent: "")
        stopAthanItem.target = self
        stopAthanItem.image = NSImage(systemSymbolName: "stop.fill", accessibilityDescription: nil)
        stopAthanSeparator = .separator()
        menu.addItem(stopAthanItem)
        menu.addItem(stopAthanSeparator)
        settingsItem = NSMenuItem(title: "", action: #selector(openSettings), keyEquivalent: ",")
        settingsItem.target = self
        menu.addItem(settingsItem)
        menu.addItem(.separator())
        quitItem = NSMenuItem(title: "", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")
        menu.addItem(quitItem)
        statusItem.menu = menu

        // Menu and notification titles follow the app language
        languageWatch = AppSettings.shared.$language.receive(on: RunLoop.main).sink { [weak self] _ in
            guard let self else { return }
            self.stopAthanItem.title = L("Stop Athan")
            self.settingsItem.title = L("Settings…")
            self.quitItem.title = L("Quit NotchHub")
            menu.userInterfaceLayoutDirection = Lang.isArabic ? .rightToLeft : .leftToRight
            PrayerReminder.shared.updateCategories()
        }

        // While the Athan plays, show a speaker in the menu bar and a Stop item in the menu
        athanWatch = AthanPlayer.shared.$isPlaying.receive(on: RunLoop.main).sink { [weak self] playing in
            guard let self else { return }
            self.stopAthanItem.isHidden = !playing
            self.stopAthanSeparator.isHidden = !playing
            self.statusItem.button?.image = NSImage(
                systemSymbolName: playing ? "speaker.wave.2.fill" : "rectangle.topthird.inset.filled",
                accessibilityDescription: "NotchHub")
        }
    }

    /// NotchHub has no menu bar of its own, but ⌘X, ⌘C, ⌘V, ⌘A and ⌘Z in text fields
    /// (such as the city search in Settings) only work through an Edit menu.
    /// Testing aid: the panel at its narrowest design width, drawn at 2× into a PNG
    @MainActor private static func renderPanel(to path: String, dark: Bool) {
        let view = PanelView(notchHeight: 0, sideInset: 14)
            .environment(\.locale, Lang.locale)
            .environment(\.layoutDirection, Lang.layoutDirection)
            .environment(\.colorScheme, dark ? .dark : .light)
            .frame(width: NotchLayout.minDesignWidth, height: NotchLayout.contentHeight)
            .background(Palette.panel)
        let renderer = ImageRenderer(content: view)
        renderer.scale = 2
        var cg: CGImage?
        NSAppearance(named: dark ? .darkAqua : .aqua)!.performAsCurrentDrawingAppearance { cg = renderer.cgImage }
        guard let cg, let png = NSBitmapImageRep(cgImage: cg).representation(using: .png, properties: [:]) else { return }
        try? png.write(to: URL(fileURLWithPath: path))
    }

    /// The panel in an invisible window, drawn into a PNG at the screen's resolution
    @MainActor private static func renderWindow(to path: String, dark: Bool) {
        let appearance = NSAppearance(named: dark ? .darkAqua : .aqua)!
        let size = NSSize(width: NotchLayout.minDesignWidth, height: NotchLayout.contentHeight)
        let view = PanelView(notchHeight: 0, sideInset: 14)
            .environment(\.locale, Lang.locale)
            .environment(\.layoutDirection, Lang.layoutDirection)
            .environment(\.colorScheme, dark ? .dark : .light)
            .frame(width: size.width, height: size.height)
            .background(Palette.panel)
        let host = NSHostingView(rootView: view)
        host.frame = NSRect(origin: .zero, size: size)
        host.appearance = appearance
        let window = NSWindow(contentRect: host.frame, styleMask: [.borderless], backing: .buffered, defer: false)
        window.appearance = appearance
        window.contentView = host
        window.alphaValue = 0
        window.ignoresMouseEvents = true
        window.orderFrontRegardless()
        DispatchQueue.main.asyncAfter(deadline: .now() + 1.5) {
            host.layoutSubtreeIfNeeded()
            if let rep = host.bitmapImageRepForCachingDisplay(in: host.bounds) {
                host.cacheDisplay(in: host.bounds, to: rep)
                try? rep.representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: path))
            }
            exit(0)
        }
    }

    private func setupEditMenu() {
        let main = NSMenu()
        let editItem = NSMenuItem()
        main.addItem(editItem)
        let edit = NSMenu(title: "Edit")
        edit.addItem(withTitle: "Undo", action: Selector(("undo:")), keyEquivalent: "z")
        edit.addItem(withTitle: "Redo", action: Selector(("redo:")), keyEquivalent: "z").keyEquivalentModifierMask = [.command, .shift]
        edit.addItem(.separator())
        edit.addItem(withTitle: "Cut", action: #selector(NSText.cut(_:)), keyEquivalent: "x")
        edit.addItem(withTitle: "Copy", action: #selector(NSText.copy(_:)), keyEquivalent: "c")
        edit.addItem(withTitle: "Paste", action: #selector(NSText.paste(_:)), keyEquivalent: "v")
        edit.addItem(withTitle: "Select All", action: #selector(NSText.selectAll(_:)), keyEquivalent: "a")
        edit.addItem(.separator())
        edit.addItem(withTitle: "Close Window", action: #selector(NSWindow.performClose(_:)), keyEquivalent: "w")
        editItem.submenu = edit
        NSApp.mainMenu = main
    }

    @objc private func stopAthan() {
        AthanPlayer.shared.stop()
    }


    @objc private func openSettings() {
        SettingsWindowController.show()
    }
}
