import AppKit
import Combine
import SwiftUI

final class AppDelegate: NSObject, NSApplicationDelegate {
    private var notch: NotchController!
    private var statusItem: NSStatusItem!
    private var keepOpenItem: NSMenuItem!
    private var stopAthanItem: NSMenuItem!
    private var stopAthanSeparator: NSMenuItem!
    private var athanWatch: AnyCancellable?

    func applicationDidFinishLaunching(_ notification: Notification) {
        AppSettings.shared.applyTheme()
        _ = ClipboardStore.shared
        if let i = CommandLine.arguments.firstIndex(of: "--simulate-width"), i + 1 < CommandLine.arguments.count,
           let w = Double(CommandLine.arguments[i + 1]) {
            NotchLayout.simulatedScreenWidth = w   // testing aid
        }
        notch = NotchController()
        LocationProvider.shared.start()
        SystemMonitor.shared.startPowerWatch()
        PrayerReminder.shared.start()
        setupStatusItem()
        if CommandLine.arguments.contains("--show") { toggleKeepOpen() }
        // Testing aids: open Settings, or show a sample reminder inside the notch
        if CommandLine.arguments.contains("--settings") {
            SettingsWindowController.show()
            if let i = CommandLine.arguments.firstIndex(of: "--scroll"), i + 1 < CommandLine.arguments.count,
               let y = Double(CommandLine.arguments[i + 1]) {
                DispatchQueue.main.asyncAfter(deadline: .now() + 1) { SettingsWindowController.scroll(to: y) }
            }
        }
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
            DispatchQueue.main.asyncAfter(deadline: .now() + 1) { PrayerReminder.shared.showInNotch(title: "Dhuhr in 10 minutes", body: "11:53 AM · الظهر") }
        }
    }

    private func setupStatusItem() {
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
        if let button = statusItem.button {
            button.image = NSImage(systemSymbolName: "rectangle.topthird.inset.filled", accessibilityDescription: "NotchHub")
        }
        let menu = NSMenu()
        stopAthanItem = NSMenuItem(title: "Stop Athan", action: #selector(stopAthan), keyEquivalent: "")
        stopAthanItem.target = self
        stopAthanItem.image = NSImage(systemSymbolName: "stop.fill", accessibilityDescription: nil)
        stopAthanSeparator = .separator()
        menu.addItem(stopAthanItem)
        menu.addItem(stopAthanSeparator)
        keepOpenItem = NSMenuItem(title: "Keep Panel Open", action: #selector(toggleKeepOpen), keyEquivalent: "")
        keepOpenItem.target = self
        menu.addItem(keepOpenItem)
        let settings = NSMenuItem(title: "Settings…", action: #selector(openSettings), keyEquivalent: ",")
        settings.target = self
        menu.addItem(settings)
        menu.addItem(.separator())
        menu.addItem(NSMenuItem(title: "Quit NotchHub", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q"))
        statusItem.menu = menu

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

    @objc private func stopAthan() {
        AthanPlayer.shared.stop()
    }

    @objc private func toggleKeepOpen() {
        notch.setPinnedOpen(!notch.pinnedOpen)
        keepOpenItem.state = notch.pinnedOpen ? .on : .off
    }

    @objc private func openSettings() {
        SettingsWindowController.show()
    }
}
