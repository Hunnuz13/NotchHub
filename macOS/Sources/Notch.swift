import AppKit
import SwiftUI

final class NotchState: ObservableObject {
    @Published var expanded = false
    @Published var notchHeight: CGFloat = 32
    @Published var panelSize = CGSize(width: 1080, height: 300)
    /// The panel is laid out at its design size, then scaled by this to fit the screen
    @Published var scale: CGFloat = 1
}

enum NotchLayout {
    static let contentHeight: CGFloat = 276
    static let shadowMargin: CGFloat = 24
    static let earRadius: CGFloat = 12

    /// Narrowest design width that still leaves the clipboard a usable column
    static let minDesignWidth: CGFloat = 1474
    /// Beyond this the clipboard column stops growing
    static let maxDesignWidth: CGFloat = 1690
    /// How big the panel is drawn for a screen of this width, in points. Between two steps the size changes
    /// gradually: 13"–14" laptops 100%, 15"–16" laptops about 110%, 17"–19" screens and wider up to 125%.
    static let scaleSteps: [(width: CGFloat, scale: CGFloat)] = [(1600, 1.0), (1680, 1.1), (1920, 1.25)]
    /// The open panel never covers more than this part of the screen's height
    static let maxHeightShare: CGFloat = 0.45

    /// Fits the panel to the screen, from 13" laptops to 19" displays and larger.
    static func fit(screen: CGSize, notchHeight: CGFloat) -> (scale: CGFloat, designWidth: CGFloat) {
        let available = screen.width - 40
        var scale: CGFloat
        if available < minDesignWidth {
            scale = available / minDesignWidth   // small screens: shrink so nothing is cut off
        } else {
            scale = scaleSteps.last!.scale
            for (a, b) in zip(scaleSteps, scaleSteps.dropFirst()) where screen.width < b.width {
                scale = screen.width <= a.width ? a.scale
                    : a.scale + (b.scale - a.scale) * (screen.width - a.width) / (b.width - a.width)
                break
            }
        }
        // Short screens (for example 1280 × 720): keep the panel from covering too much
        scale = min(scale, (screen.height * maxHeightShare - notchHeight) / contentHeight)
        scale = max(0.6, scale)
        let designWidth = min(maxDesignWidth, max(minDesignWidth, available / scale))
        return (scale, designWidth)
    }

    /// The notch on a display without one is a sixth of its width, in the middle: on a 24-inch wide display,
    /// from inch 10 to inch 14
    static func handleWidth(for screenWidth: CGFloat) -> CGFloat { screenWidth / 6 }

    /// Testing aid: lay the panel out as if the screen were this many points high
    static var simulatedScreenHeight: CGFloat?
    /// Testing aid: lay the panel out as if the screen were this many points wide
    static var simulatedScreenWidth: CGFloat?
}

final class NotchPanel: NSPanel {
    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }
}

/// The small notch drawn at the top center of displays that have no notch of their own, so you can see where the
/// panel opens. Clicks go through it.
final class NotchHandle {
    static let height: CGFloat = 8
    let window: NSPanel

    init() {
        window = NSPanel(contentRect: .zero, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        window.isOpaque = false
        window.backgroundColor = .clear
        window.hasShadow = false
        window.ignoresMouseEvents = true
        window.level = NSWindow.Level(rawValue: NSWindow.Level.mainMenu.rawValue + 3)
        // Every desktop, but not over full-screen apps such as videos and games
        window.collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle]
        let view = NSView()
        view.wantsLayer = true
        view.layer?.backgroundColor = NSColor(red: 0.04, green: 0.04, blue: 0.05, alpha: 1).cgColor
        view.layer?.cornerRadius = 7
        view.layer?.maskedCorners = [.layerMinXMinYCorner, .layerMaxXMinYCorner]   // the bottom corners
        // The light edge keeps it visible on dark menu bars
        view.layer?.borderColor = NSColor(white: 1, alpha: 0.3).cgColor
        view.layer?.borderWidth = 1
        window.contentView = view
    }

    func place(on screen: NSScreen) {
        let f = screen.frame
        let w = NotchLayout.handleWidth(for: f.width)
        window.setFrame(NSRect(x: f.midX - w / 2, y: f.maxY - Self.height, width: w, height: Self.height), display: true)
    }
}

final class FirstMouseHostingView<Content: View>: NSHostingView<Content> {
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
}

/// With several displays, each one has its own hot zone at the top center: the panel opens on the display the
/// pointer is on, and closes as soon as the pointer leaves it or moves to another display.
final class NotchController {
    let state = NotchState()
    private(set) var pinnedOpen = false
    private let panel: NotchPanel
    private var timer: Timer?
    /// The display the panel is laid out on
    private var currentScreenID: CGDirectDisplayID?
    private var hoverStart: Date?
    /// The display the pointer is resting on while it waits to open the panel
    private var hoverScreenID: CGDirectDisplayID?
    /// The drawn notches, one per display without a notch of its own
    private var handles: [CGDirectDisplayID: NotchHandle] = [:]
    private var leaveStart: Date?
    /// While set, the panel stays open even without the pointer (a reminder is showing)
    private var flashUntil: Date?

    init() {
        panel = NotchPanel(contentRect: .zero, styleMask: [.borderless, .nonactivatingPanel],
                           backing: .buffered, defer: false)
        panel.isOpaque = false
        panel.backgroundColor = .clear
        panel.hasShadow = false
        panel.level = NSWindow.Level(rawValue: NSWindow.Level.mainMenu.rawValue + 3)
        panel.collectionBehavior = [.canJoinAllSpaces, .stationary, .fullScreenAuxiliary, .ignoresCycle]
        panel.ignoresMouseEvents = true
        panel.isMovable = false
        panel.contentView = FirstMouseHostingView(rootView: NotchRootView(state: state))
        if let screen = targetScreen() { layout(on: screen) }
        panel.orderFrontRegardless()
        syncHandles()

        // A display was connected, disconnected, moved or rescaled: lay the panel out again
        NotificationCenter.default.addObserver(forName: NSApplication.didChangeScreenParametersNotification,
                                               object: nil, queue: .main) { [weak self] _ in self?.screensChanged() }
        NotificationCenter.default.addObserver(forName: .notchHubFlash, object: nil, queue: .main) { [weak self] _ in
            self?.flash(seconds: 12)
        }
        let t = Timer(timeInterval: 1.0 / 30.0, repeats: true) { [weak self] _ in self?.tick() }
        RunLoop.main.add(t, forMode: .common)
        timer = t
    }

    private func targetScreen() -> NSScreen? {
        NSScreen.screens.first { $0.safeAreaInsets.top > 0 } ?? NSScreen.main ?? NSScreen.screens.first
    }

    private static func displayID(_ screen: NSScreen) -> CGDirectDisplayID? {
        (screen.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber)?.uint32Value
    }

    /// The display under the pointer. The pointer at the very top edge counts as on that display.
    private func screenUnder(_ p: NSPoint) -> NSScreen? {
        NSScreen.screens.first { $0.frame.contains(p) }
            ?? NSScreen.screens.first { NSRect(x: $0.frame.minX, y: $0.frame.minY, width: $0.frame.width, height: $0.frame.height + 1).contains(p) }
    }

    private static func notchHeight(of screen: NSScreen) -> CGFloat {
        screen.safeAreaInsets.top > 0 ? screen.safeAreaInsets.top : max(24, screen.frame.maxY - screen.visibleFrame.maxY)
    }

    /// The area at the top center of a display (the notch, where there is one) that opens the panel
    private func hotZone(of screen: NSScreen) -> NSRect {
        let f = screen.frame
        let notchHeight = Self.notchHeight(of: screen)
        let w = NotchLayout.handleWidth(for: f.width)
        var notch = NSRect(x: f.midX - w / 2, y: f.maxY - 6, width: w, height: 6)
        if screen.safeAreaInsets.top > 0, var l = screen.auxiliaryTopLeftArea, var r = screen.auxiliaryTopRightArea {
            if !f.contains(NSPoint(x: l.midX, y: l.midY)) { l = l.offsetBy(dx: f.minX, dy: f.minY); r = r.offsetBy(dx: f.minX, dy: f.minY) }
            notch = NSRect(x: l.maxX, y: f.maxY - notchHeight, width: r.minX - l.maxX, height: notchHeight)
        }
        let zone = NSRect(x: notch.minX - 6, y: notch.minY, width: notch.width + 12, height: notch.height + 4)
        // Never reaches into a display placed above this one
        return zone.intersection(NSRect(x: f.minX, y: f.minY, width: f.width, height: f.height + 1))
    }

    /// Keeps a drawn notch on every display that has no notch, except where the panel is open.
    private func syncHandles() {
        var seen = Set<CGDirectDisplayID>()
        for screen in NSScreen.screens where screen.safeAreaInsets.top == 0 {
            guard let id = Self.displayID(screen) else { continue }
            seen.insert(id)
            let handle = handles[id] ?? NotchHandle()
            handles[id] = handle
            handle.place(on: screen)
            if state.expanded && id == currentScreenID { handle.window.orderOut(nil) } else { handle.window.orderFrontRegardless() }
        }
        for (id, handle) in handles where !seen.contains(id) {
            handle.window.orderOut(nil)
            handles[id] = nil
        }
    }

    private func screensChanged() {
        defer { syncHandles() }
        let screens = NSScreen.screens
        if let id = currentScreenID, let same = screens.first(where: { Self.displayID($0) == id }) {
            layout(on: same)
        } else {
            // The display the panel was on is gone
            if state.expanded && !pinnedOpen { collapse() }
            if let screen = screenUnder(NSEvent.mouseLocation) ?? targetScreen() { layout(on: screen) }
        }
    }

    private func layout(on screen: NSScreen) {
        currentScreenID = Self.displayID(screen)
        let f = screen.frame
        let notchHeight = Self.notchHeight(of: screen)
        let fit = NotchLayout.fit(screen: CGSize(width: NotchLayout.simulatedScreenWidth ?? f.width,
                                                 height: NotchLayout.simulatedScreenHeight ?? f.height),
                                  notchHeight: notchHeight)
        let shapeWidth = fit.designWidth * fit.scale
        let shapeHeight = notchHeight + NotchLayout.contentHeight * fit.scale
        state.notchHeight = notchHeight
        state.scale = fit.scale
        state.panelSize = CGSize(width: shapeWidth, height: shapeHeight)
        let w = shapeWidth + NotchLayout.shadowMargin * 2
        let h = shapeHeight + NotchLayout.shadowMargin
        panel.setFrame(NSRect(x: f.midX - w / 2, y: f.maxY - h, width: w, height: h), display: true)
        syncHandles()
    }

    private func tick() {
        let p = NSEvent.mouseLocation
        let now = Date()
        if !state.expanded {
            if let screen = NSScreen.screens.first(where: { hotZone(of: $0).contains(p) }) {
                let id = Self.displayID(screen)
                if let start = hoverStart, hoverScreenID == id {
                    if now.timeIntervalSince(start) > 0.12 { expand(on: screen) }
                } else {
                    hoverStart = now
                    hoverScreenID = id
                }
            } else {
                hoverStart = nil
                hoverScreenID = nil
            }
        } else if !pinnedOpen {
            let here = screenUnder(p)
            let onPanelScreen = here.map { Self.displayID($0) == currentScreenID } ?? true
            if let until = flashUntil {
                // A reminder stays open for a while, and follows the pointer to the display in use
                if now < until {
                    if !onPanelScreen, let here { layout(on: here) }
                    return
                }
                flashUntil = nil
            }
            if !onPanelScreen { collapse(); return }
            let f = panel.frame
            let visible = NSRect(x: f.minX + NotchLayout.shadowMargin, y: f.minY + NotchLayout.shadowMargin,
                                 width: f.width - NotchLayout.shadowMargin * 2, height: f.height - NotchLayout.shadowMargin)
            if visible.insetBy(dx: -8, dy: -8).contains(p) {
                leaveStart = nil
            } else if let start = leaveStart {
                if now.timeIntervalSince(start) > 0.3 { collapse() }
            } else { leaveStart = now }
        }
    }

    private func expand(on screen: NSScreen? = nil) {
        hoverStart = nil
        hoverScreenID = nil
        leaveStart = nil
        if let screen { layout(on: screen) }
        panel.ignoresMouseEvents = false
        panel.orderFrontRegardless()
        state.expanded = true
        SystemMonitor.shared.start()
        LocationProvider.shared.start()
        syncHandles()
    }

    private func collapse() {
        leaveStart = nil
        state.expanded = false
        panel.ignoresMouseEvents = true
        SystemMonitor.shared.stop()
        // Back once the panel has folded away
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.35) { [weak self] in
            if self?.state.expanded == false { self?.syncHandles() }
        }
    }

    /// Opens the panel for a while so a reminder can be seen; the pointer is not needed.
    func flash(seconds: TimeInterval) {
        flashUntil = Date().addingTimeInterval(seconds)
        if !state.expanded { expand(on: screenUnder(NSEvent.mouseLocation) ?? targetScreen()) }
    }

    /// Testing aid: clicks the panel at a screen point (top-left origin, in points), as a real click would.
    func testClick(x: CGFloat, y: CGFloat) {
        guard let screen = panel.screen ?? targetScreen() else { return }
        let cocoa = NSPoint(x: x, y: screen.frame.maxY - y)
        let p = panel.convertPoint(fromScreen: cocoa)
        for type in [NSEvent.EventType.leftMouseDown, .leftMouseUp] {
            if let e = NSEvent.mouseEvent(with: type, location: p, modifierFlags: [], timestamp: ProcessInfo.processInfo.systemUptime,
                                          windowNumber: panel.windowNumber, context: nil, eventNumber: 0,
                                          clickCount: 1, pressure: type == .leftMouseDown ? 1 : 0) {
                panel.sendEvent(e)
            }
        }
    }

    func setPinnedOpen(_ on: Bool) {
        pinnedOpen = on
        if on { expand() } else { collapse() }
    }
}
