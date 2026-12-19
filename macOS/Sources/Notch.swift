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
    static let minDesignWidth: CGFloat = 1264
    /// Beyond this the clipboard column stops growing
    static let maxDesignWidth: CGFloat = 1480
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

    /// Testing aid: lay the panel out as if the screen were this many points high
    static var simulatedScreenHeight: CGFloat?
    /// Testing aid: lay the panel out as if the screen were this many points wide
    static var simulatedScreenWidth: CGFloat?
}

final class NotchPanel: NSPanel {
    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }
}

final class FirstMouseHostingView<Content: View>: NSHostingView<Content> {
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
}

final class NotchController {
    let state = NotchState()
    private(set) var pinnedOpen = false
    private let panel: NotchPanel
    private var timer: Timer?
    private var hotZone = NSRect.zero
    private var hoverStart: Date?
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
        layout()
        panel.orderFrontRegardless()

        NotificationCenter.default.addObserver(forName: NSApplication.didChangeScreenParametersNotification,
                                               object: nil, queue: .main) { [weak self] _ in self?.layout() }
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

    private func layout() {
        guard let screen = targetScreen() else { return }
        let f = screen.frame
        let hasNotch = screen.safeAreaInsets.top > 0
        let notchHeight = hasNotch ? screen.safeAreaInsets.top : max(24, f.maxY - screen.visibleFrame.maxY)

        var notch = NSRect(x: f.midX - 100, y: f.maxY - 6, width: 200, height: 6)
        if hasNotch, var l = screen.auxiliaryTopLeftArea, var r = screen.auxiliaryTopRightArea {
            if !f.contains(NSPoint(x: l.midX, y: l.midY)) { l = l.offsetBy(dx: f.minX, dy: f.minY); r = r.offsetBy(dx: f.minX, dy: f.minY) }
            notch = NSRect(x: l.maxX, y: f.maxY - notchHeight, width: r.minX - l.maxX, height: notchHeight)
        }
        hotZone = NSRect(x: notch.minX - 6, y: notch.minY, width: notch.width + 12, height: notch.height + 4)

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
    }

    private func tick() {
        let p = NSEvent.mouseLocation
        let now = Date()
        if !state.expanded {
            if hotZone.contains(p) {
                if let start = hoverStart {
                    if now.timeIntervalSince(start) > 0.12 { expand() }
                } else { hoverStart = now }
            } else { hoverStart = nil }
        } else if !pinnedOpen {
            if let until = flashUntil {
                if now < until { return }
                flashUntil = nil
            }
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

    private func expand() {
        hoverStart = nil
        leaveStart = nil
        panel.ignoresMouseEvents = false
        panel.orderFrontRegardless()
        state.expanded = true
        SystemMonitor.shared.start()
        LocationProvider.shared.start()
    }

    private func collapse() {
        leaveStart = nil
        state.expanded = false
        panel.ignoresMouseEvents = true
        SystemMonitor.shared.stop()
    }

    /// Opens the panel for a while so a reminder can be seen; the pointer is not needed.
    func flash(seconds: TimeInterval) {
        flashUntil = Date().addingTimeInterval(seconds)
        if !state.expanded { expand() }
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
