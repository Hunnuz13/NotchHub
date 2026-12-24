import AppKit
import SwiftUI

// MARK: - Colors (follow Light / Dark automatically)

extension Color {
    static func adaptive(light: NSColor, dark: NSColor) -> Color {
        Color(nsColor: NSColor(name: nil) { ap in
            ap.bestMatch(from: [.darkAqua, .aqua]) == .darkAqua ? dark : light
        })
    }
}

enum Palette {
    static let panel = Color.adaptive(light: NSColor(white: 0.955, alpha: 1),
                                      dark: NSColor(red: 0.035, green: 0.035, blue: 0.045, alpha: 1))
    static let card = Color.adaptive(light: .white, dark: NSColor(white: 0.115, alpha: 1))
    static let cardStroke = Color.adaptive(light: NSColor(white: 0, alpha: 0.07), dark: NSColor(white: 1, alpha: 0.07))
    static let row = Color.adaptive(light: NSColor(white: 0, alpha: 0.035), dark: NSColor(white: 1, alpha: 0.045))
    static let rowHover = Color.adaptive(light: NSColor(white: 0, alpha: 0.075), dark: NSColor(white: 1, alpha: 0.09))
    static let track = Color.adaptive(light: NSColor(white: 0, alpha: 0.08), dark: NSColor(white: 1, alpha: 0.1))
    static let green = Color(red: 0.16, green: 0.72, blue: 0.47)
    static let orange = Color(red: 0.98, green: 0.62, blue: 0.16)
    static let red = Color(red: 0.94, green: 0.29, blue: 0.27)
    static let prayer = Color(red: 0.13, green: 0.64, blue: 0.56)
}

// MARK: - Root & shape

struct NotchShape: Shape {
    var ear: CGFloat = NotchLayout.earRadius
    var bottom: CGFloat = 26

    func path(in r: CGRect) -> Path {
        var p = Path()
        p.move(to: CGPoint(x: r.minX, y: r.minY))
        p.addQuadCurve(to: CGPoint(x: r.minX + ear, y: r.minY + ear), control: CGPoint(x: r.minX + ear, y: r.minY))
        p.addLine(to: CGPoint(x: r.minX + ear, y: r.maxY - bottom))
        p.addQuadCurve(to: CGPoint(x: r.minX + ear + bottom, y: r.maxY), control: CGPoint(x: r.minX + ear, y: r.maxY))
        p.addLine(to: CGPoint(x: r.maxX - ear - bottom, y: r.maxY))
        p.addQuadCurve(to: CGPoint(x: r.maxX - ear, y: r.maxY - bottom), control: CGPoint(x: r.maxX - ear, y: r.maxY))
        p.addLine(to: CGPoint(x: r.maxX - ear, y: r.minY + ear))
        p.addQuadCurve(to: CGPoint(x: r.maxX, y: r.minY), control: CGPoint(x: r.maxX - ear, y: r.minY))
        p.closeSubpath()
        return p
    }
}

struct NotchRootView: View {
    @ObservedObject var state: NotchState
    @ObservedObject var settings = AppSettings.shared

    var body: some View {
        VStack(spacing: 0) {
            if state.expanded {
                // Lay out at design size, then scale to the screen; the notch area itself is not scaled
                PanelView(notchHeight: state.notchHeight / state.scale,
                          sideInset: NotchLayout.earRadius / state.scale + 14)
                    .environment(\.locale, Lang.locale)
                    .environment(\.layoutDirection, Lang.layoutDirection)
                    .id(settings.language)
                    .frame(width: state.panelSize.width / state.scale, height: state.panelSize.height / state.scale)
                    .scaleEffect(state.scale, anchor: .topLeading)
                    .frame(width: state.panelSize.width, height: state.panelSize.height, alignment: .topLeading)
                    .background(
                        NotchShape()
                            .fill(Palette.panel)
                            .shadow(color: .black.opacity(0.28), radius: 14, y: 6)
                    )
                    .transition(.scale(scale: 0.35, anchor: .top).combined(with: .opacity))
            }
            Spacer(minLength: 0)
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .top)
        .animation(.spring(response: 0.36, dampingFraction: 0.8), value: state.expanded)
    }
}

struct PanelView: View {
    let notchHeight: CGFloat
    var sideInset: CGFloat = NotchLayout.earRadius + 14

    var body: some View {
        HStack(alignment: .top, spacing: 10) {
            ChipSection().frame(width: 196)
            BatterySection().frame(width: 240)
            TimeDateSection().frame(width: 250)
            PrayerSection().frame(width: 256)
            NowPlayingSection().frame(width: 200)
            ClipboardSection().frame(maxWidth: .infinity)
        }
        .padding(.top, notchHeight + 6)
        .padding(.bottom, 14)
        .padding(.horizontal, sideInset)
    }
}

// MARK: - Card

struct Card<Content: View, Trailing: View>: View {
    let title: String
    let symbol: String
    @ViewBuilder var trailing: Trailing
    @ViewBuilder var content: Content

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            HStack(spacing: 5) {
                Image(systemName: symbol).font(.system(size: 10, weight: .semibold))
                Text(title.uppercased()).font(.system(size: 10, weight: .semibold)).tracking(Lang.tracking(0.6))
                Spacer(minLength: 4)
                trailing
            }
            .foregroundStyle(.secondary)
            .frame(height: 14)
            content
            Spacer(minLength: 0)
        }
        .padding(12)
        .frame(maxHeight: .infinity, alignment: .top)
        .background(RoundedRectangle(cornerRadius: 16, style: .continuous).fill(Palette.card))
        .overlay(RoundedRectangle(cornerRadius: 16, style: .continuous).strokeBorder(Palette.cardStroke))
    }
}

extension Card where Trailing == EmptyView {
    init(title: String, symbol: String, @ViewBuilder content: () -> Content) {
        self.init(title: title, symbol: symbol, trailing: { EmptyView() }, content: content)
    }
}

struct RingGauge<Center: View>: View {
    let value: Double   // 0...1
    let color: Color
    @ViewBuilder var center: Center

    var body: some View {
        ZStack {
            Circle().stroke(Palette.track, lineWidth: 6)
            Circle()
                .trim(from: 0, to: max(0.001, min(1, value)))
                .stroke(color, style: StrokeStyle(lineWidth: 6, lineCap: .round))
                .rotationEffect(.degrees(-90))
                .animation(.easeOut(duration: 0.5), value: value)
            center
        }
        .frame(width: 58, height: 58)
    }
}

// MARK: - Battery

struct StatTile: View {
    let label: String
    let value: String
    var tint: Color? = nil

    var body: some View {
        VStack(alignment: .leading, spacing: 1) {
            Text(label.uppercased())
                .font(.system(size: 8.5, weight: .semibold)).tracking(Lang.tracking(0.3))
                .foregroundStyle(.tertiary)
                .lineLimit(1).minimumScaleFactor(0.75)
            Text(value)
                .font(.system(size: 11.5, weight: .semibold, design: .rounded))
                .monospacedDigit()
                .foregroundStyle(tint ?? .primary)
                .lineLimit(1).minimumScaleFactor(0.7)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
        .padding(.horizontal, 7)
        .padding(.vertical, 4.5)
        .background(RoundedRectangle(cornerRadius: 8, style: .continuous).fill(Palette.row))
    }
}

func formatMinutes(_ m: Int) -> String { m >= 60 ? Lang.hm(m / 60, m % 60) : Lang.minutes(m) }

func tempColor(_ t: Double?) -> Color {
    guard let t else { return .gray }
    if t >= 85 { return Palette.red }
    if t >= 65 { return Palette.orange }
    return Palette.green
}

struct BatterySection: View {
    @ObservedObject var mon = SystemMonitor.shared
    @ObservedObject var settings = AppSettings.shared

    var body: some View {
        Card(title: L("Battery"), symbol: "battery.75percent") {
            if !mon.hasBattery {
                Text(L("This Mac has no battery.")).font(.system(size: 11)).foregroundStyle(.secondary)
            } else {
                VStack(alignment: .leading, spacing: 9) {
                    HStack(spacing: 12) {
                        RingGauge(value: Double(mon.batteryPercent) / 100, color: batteryColor) {
                            VStack(spacing: 0) {
                                if mon.isCharging || mon.onPower {
                                    Image(systemName: "bolt.fill").font(.system(size: 9, weight: .bold)).foregroundStyle(Palette.green)
                                }
                                Text("\(mon.batteryPercent)%")
                                    .font(.system(size: 14, weight: .bold, design: .rounded))
                                    .monospacedDigit()
                            }
                        }
                        VStack(alignment: .leading, spacing: 3) {
                            Text(stateTitle).font(.system(size: 12.5, weight: .semibold))
                            Text(timeLine).font(.system(size: 11)).foregroundStyle(.secondary).monospacedDigit()
                            if let used = usedSinceCharge {
                                Text(used).font(.system(size: 10)).foregroundStyle(.tertiary)
                            }
                        }
                        .lineLimit(1).minimumScaleFactor(0.8)
                        Spacer(minLength: 0)
                    }

                    Grid(horizontalSpacing: 6, verticalSpacing: 6) {
                        GridRow {
                            StatTile(label: mon.isCharging ? L("Time to full") : L("Time left"), value: timeValue)
                            StatTile(label: L("Last charged"), value: lastChargedValue)
                        }
                        GridRow {
                            StatTile(label: L("Since full charge"), value: capacityValue)
                            StatTile(label: L("Health"), value: mon.healthPercent.map { "\($0)%" } ?? "—", tint: healthColor)
                        }
                        GridRow {
                            StatTile(label: L("Cycle count"), value: mon.cycleCount.map { "\($0)" } ?? "—")
                            StatTile(label: L("Temperature"), value: mon.batteryTemp.map { settings.tempUnit.format($0) } ?? "—",
                                     tint: batteryTempColor)
                        }
                    }
                }
            }
        }
    }

    private var batteryColor: Color {
        if mon.isCharging || mon.onPower { return Palette.green }
        if mon.batteryPercent <= 20 { return Palette.red }
        if mon.batteryPercent <= 40 { return Palette.orange }
        return Palette.green
    }

    private var stateTitle: String {
        if mon.isCharging { return L("Charging") }
        if mon.onPower { return mon.isCharged || mon.batteryPercent >= 99 ? L("Fully charged") : L("Plugged in · not charging") }
        return L("On battery")
    }

    private var timeLine: String {
        guard let m = mon.minutesRemaining else {
            return mon.onPower && !mon.isCharging ? L("Power adapter connected") : L("Estimating time…")
        }
        return mon.isCharging ? L("{0} until full", formatMinutes(m)) : L("{0} remaining", formatMinutes(m))
    }

    private var timeValue: String {
        if let m = mon.minutesRemaining { return formatMinutes(m) }
        if mon.onPower && !mon.isCharging { return L("On power") }
        return L("Estimating…")
    }

    /// How much of the battery has been used since it was last unplugged.
    private var usedSinceCharge: String? {
        guard !mon.onPower, let c = mon.lastCharge, c.exact, c.percent > mon.batteryPercent else { return nil }
        return L("Used {0}% since unplugged", c.percent - mon.batteryPercent)
    }

    private var lastChargedValue: String {
        if mon.isCharging { return L("Charging now") }
        if mon.onPower { return L("Plugged in") }
        guard let c = mon.lastCharge else { return "—" }
        let ago = Date().timeIntervalSince(c.date)
        if ago < 60 { return c.exact ? "\(L("just now")) · \(c.percent)%" : L("just now") }
        let span: String
        if ago < 3600 { span = Lang.minutes(Int(ago / 60)) }
        else if ago < 86400 { span = Lang.hm(Int(ago / 3600), Int(ago.truncatingRemainder(dividingBy: 3600) / 60)) }
        else { let d = Int(ago / 86400); span = Lang.isArabic ? Lang.arabicDays(d) : "\(d)d" }
        return c.exact ? "\(L("{0} ago", span)) · \(c.percent)%" : L("Over {0} ago", span)
    }

    private var capacityValue: String {
        guard let cur = mon.currentMah, let full = mon.fullChargeMah else { return "—" }
        let n = IntegerFormatStyle<Int>.number.locale(Lang.locale)
        return "\(cur.formatted(n)) / \(full.formatted(n)) mAh"
    }

    private var healthColor: Color? {
        guard let h = mon.healthPercent else { return nil }
        if h < 70 { return Palette.red }
        if h < 80 { return Palette.orange }
        return Palette.green
    }

    private var batteryTempColor: Color? {
        guard let t = mon.batteryTemp else { return nil }
        if t >= 45 { return Palette.red }
        if t >= 38 { return Palette.orange }
        return nil
    }
}

// MARK: - CPU & Memory

struct UsageBar: View {
    let value: Double   // 0...100
    let color: Color

    var body: some View {
        HStack(spacing: 6) {
            GeometryReader { g in
                ZStack(alignment: .leading) {
                    Capsule().fill(Palette.track)
                    Capsule().fill(color)
                        .frame(width: max(4, g.size.width * min(1, value / 100)))
                        .animation(.easeOut(duration: 0.4), value: value)
                }
            }
            .frame(height: 5)
            Text("\(Int(value.rounded()))%")
                .font(.system(size: 10, weight: .medium)).monospacedDigit()
                .foregroundStyle(.secondary)
                .frame(width: 30, alignment: .trailing)
        }
    }
}

struct ChipSection: View {
    @ObservedObject var mon = SystemMonitor.shared
    @ObservedObject var settings = AppSettings.shared

    var body: some View {
        Card(title: L("CPU & RAM"), symbol: "cpu") {
            VStack(alignment: .leading, spacing: 10) {
                row(title: L("CPU"), temp: mon.cpuTemp, detail: thermalText, usage: mon.cpuUsage, barColor: .accentColor,
                    tempHelp: L("CPU temperature"))

                Divider().opacity(0.6)

                row(title: L("RAM"), temp: mon.memTemp, detail: memoryText, usage: memPercent, barColor: memColor,
                    tempHelp: mon.memTempDedicated ? L("RAM temperature")
                        : L("This Mac's RAM is built into the chip, so this is the chip sensor next to it."))
            }
        }
    }

    private func row(title: String, temp: Double?, detail: String, usage: Double, barColor: Color, tempHelp: String) -> some View {
        HStack(spacing: 12) {
            RingGauge(value: (temp ?? 0) / 105, color: tempColor(temp)) {
                VStack(spacing: 0) {
                    Text(temp.map { settings.tempUnit.format($0) } ?? "—")
                        .font(.system(size: 14, weight: .bold, design: .rounded))
                        .monospacedDigit()
                    Text(L("TEMP")).font(.system(size: 7, weight: .semibold)).foregroundStyle(.tertiary)
                }
            }
            .help(tempHelp)
            VStack(alignment: .leading, spacing: 4) {
                Text(title).font(.system(size: 12.5, weight: .semibold))
                Text(detail).font(.system(size: 10.5)).foregroundStyle(.secondary).monospacedDigit()
                    .lineLimit(1).minimumScaleFactor(0.8)
                UsageBar(value: usage, color: barColor)
            }
        }
    }

    private var memPercent: Double {
        mon.memTotal > 0 ? Double(mon.memUsed) / Double(mon.memTotal) * 100 : 0
    }

    private var memColor: Color {
        if memPercent >= 90 { return Palette.red }
        if memPercent >= 75 { return Palette.orange }
        return Palette.prayer
    }

    private var memoryText: String {
        let gb = 1_073_741_824.0
        return L("{0} of {1} GB used", String(format: "%.1f", Double(mon.memUsed) / gb), String(format: "%.0f", Double(mon.memTotal) / gb))
    }

    private var thermalText: String {
        switch mon.thermalState {
        case .nominal: return L("Normal")
        case .fair: return L("Warm")
        case .serious: return L("Hot · slowing down")
        case .critical: return L("Very hot")
        @unknown default: return ""
        }
    }
}

// MARK: - Prayer times

// MARK: - Time & Date

enum CalendarSystem: String, CaseIterable, Identifiable {
    case gregorian, hijri
    var id: String { rawValue }
    var title: String { self == .gregorian ? L("Milady") : L("Hijri") }
}

/// One month of the chosen calendar, as the Gregorian dates it covers.
struct MonthModel {
    let index: Int          // year * 12 + (month - 1), in the chosen calendar
    let days: [Date]
    let title: String
    let subtitle: String

    var year: Int { index / 12 }
    var month: Int { index % 12 + 1 }

    private static var greg: Calendar { Calendar.current }
    private static var hijriCal: Calendar {
        var c = Calendar(identifier: .islamicUmmAlQura)
        c.timeZone = .current
        return c
    }

    static func index(of date: Date, _ system: CalendarSystem, hijriOffset: Int) -> Int {
        switch system {
        case .gregorian:
            let c = greg.dateComponents([.year, .month], from: date)
            return c.year! * 12 + c.month! - 1
        case .hijri:
            let h = HijriDate(date, offset: hijriOffset)
            return h.year * 12 + h.month - 1
        }
    }

    init(index: Int, system: CalendarSystem, hijriOffset: Int) {
        self.index = index
        let y = index / 12, m = index % 12 + 1
        let g = Self.greg
        let start: Date
        let count: Int
        switch system {
        case .gregorian:
            start = g.date(from: DateComponents(year: y, month: m, day: 1))!
            count = g.range(of: .day, in: .month, for: start)!.count
        case .hijri:
            // Day 1 in Umm al-Qura, moved back by the user's adjustment
            let hc = Self.hijriCal
            let first = hc.date(from: DateComponents(year: y, month: m, day: 1))!
            start = g.date(byAdding: .day, value: -hijriOffset, to: g.startOfDay(for: first))!
            count = hc.range(of: .day, in: .month, for: first)!.count
        }
        days = (0..<count).map { g.date(byAdding: .day, value: $0, to: start)! }

        let first = days.first!, last = days.last!
        switch system {
        case .gregorian:
            title = first.formatted(.dateTime.month(.wide).year().locale(Lang.locale))
            let a = HijriDate(first, offset: hijriOffset), b = HijriDate(last, offset: hijriOffset)
            if a.month == b.month { subtitle = "\(a.monthLocal) \(a.year)" }
            else if a.year == b.year { subtitle = "\(a.monthShortLocal) – \(b.monthShortLocal) \(b.year)" }
            else { subtitle = "\(a.monthShortLocal) \(a.year) – \(b.monthShortLocal) \(b.year)" }
        case .hijri:
            title = "\(HijriDate.monthsLocal[m - 1]) \(y)"
            let ga = g.dateComponents([.year, .month], from: first), gb = g.dateComponents([.year, .month], from: last)
            let short = Lang.isArabic ? Lang.calendar.monthSymbols : Lang.calendar.shortMonthSymbols
            if ga.month == gb.month { subtitle = "\(short[ga.month! - 1]) \(ga.year!)" }
            else if ga.year == gb.year { subtitle = "\(short[ga.month! - 1]) – \(short[gb.month! - 1]) \(gb.year!)" }
            else { subtitle = "\(short[ga.month! - 1]) \(ga.year!) – \(short[gb.month! - 1]) \(gb.year!)" }
        }
    }
}

func relativeDays(_ days: Int) -> String {
    switch days {
    case 0: return L("Today")
    case 1: return L("Tomorrow")
    case -1: return L("Yesterday")
    case let d where d > 0: return L("In {0}", Lang.isArabic ? Lang.arabicDays(d) : "\(d) days")
    default: return Lang.isArabic ? L("{0} days ago", Lang.arabicDays(-days)) : "\(-days) days ago"
    }
}

/// A green "↶ Today" button that goes back to today's date.
struct TodayButton: View {
    let action: () -> Void
    @StateObject private var hover = HoverState()

    var body: some View {
        Button(action: action) {
            HStack(spacing: 3) {
                Image(systemName: "arrow.uturn.backward").font(.system(size: 8.5, weight: .bold))
                Text(L("Today")).font(.system(size: 9.5, weight: .bold))
            }
            .foregroundStyle(.white)
            .padding(.horizontal, 8)
            .padding(.vertical, 3)
            .background(Capsule().fill(Palette.prayer.opacity(hover.on ? 0.8 : 1)))
            .contentShape(Capsule())
        }
        .buttonStyle(PressableStyle())
        .onHover { hover.on = $0 }
        .help(L("Back to today"))
    }
}

final class CalendarUIState: ObservableObject {
    static let shared = CalendarUIState()

    func backToToday() {
        selected = nil
        monthIndex = nil
    }

    /// The month shown; nil means the month of today
    @Published var monthIndex: Int?
    /// The day clicked; nil means today
    @Published var selected: Date?
}

struct TimeDateSection: View {
    @ObservedObject var settings = AppSettings.shared
    @ObservedObject private var ui = CalendarUIState.shared

    private static let weekdayArabic: DateFormatter = {
        let f = DateFormatter()
        f.locale = Locale(identifier: "ar")
        f.dateFormat = "EEEE"
        return f
    }()

    var body: some View {
        Card(title: L("Time & Date"), symbol: "calendar", trailing: {
            Text(TimeZone.current.abbreviation() ?? "").font(.system(size: 9.5, weight: .medium))
        }) {
            TimelineView(.periodic(from: .now, by: 1)) { ctx in
                let now = ctx.date
                VStack(alignment: .leading, spacing: 4) {
                    HStack(alignment: .firstTextBaseline, spacing: 5) {
                        Text(now, format: .dateTime.hour().minute())
                            .font(.system(size: 22, weight: .bold, design: .rounded))
                        Text(now, format: .dateTime.second(.twoDigits))
                            .font(.system(size: 11, weight: .semibold, design: .rounded))
                            .foregroundStyle(.secondary)
                        Spacer(minLength: 2)
                        systemSwitch
                    }
                    .monospacedDigit()
                    .lineLimit(1)

                    dateStrip(today: now)

                    MonthCalendar(today: now, system: settings.calendarMode, hijriOffset: settings.hijriOffset, ui: ui)
                }
            }
        }
    }

    /// Milady | Hijri
    private var systemSwitch: some View {
        HStack(spacing: 0) {
            ForEach(CalendarSystem.allCases) { sys in
                let on = settings.calendarMode == sys
                Text(sys.title)
                    .font(.system(size: 9.5, weight: .semibold))
                    .foregroundStyle(on ? Color.white : .secondary)
                    .padding(.horizontal, 7)
                    .padding(.vertical, 3)
                    .background(Capsule().fill(on ? Palette.prayer : .clear))
                    .contentShape(Capsule())
                    .onTapGesture { switchTo(sys) }
            }
        }
        .padding(2)
        .background(Capsule().fill(Palette.row))
        .help(L("Show the month as Milady (Gregorian) or Hijri"))
    }

    private func switchTo(_ sys: CalendarSystem) {
        guard settings.calendarMode != sys else { return }
        settings.calendarMode = sys
        // Keep the clicked day in view; otherwise go back to this month
        ui.monthIndex = ui.selected.map { MonthModel.index(of: $0, sys, hijriOffset: settings.hijriOffset) }
    }

    /// The full Milady and Hijri date of the clicked day (or today).
    private func dateStrip(today: Date) -> some View {
        let cal = Calendar.current
        let day = ui.selected ?? today
        let h = HijriDate(day, offset: settings.hijriOffset)
        let diff = cal.dateComponents([.day], from: cal.startOfDay(for: today), to: cal.startOfDay(for: day)).day ?? 0
        return VStack(alignment: .leading, spacing: 1) {
            HStack(spacing: 4) {
                Text(day, format: .dateTime.weekday(.wide).day().month(.wide).year())
                    .font(.system(size: 11, weight: .semibold))
                Spacer(minLength: 2)
                if diff == 0 {
                    Text(L("Today")).font(.system(size: 9.5, weight: .semibold)).foregroundStyle(Palette.prayer)
                } else {
                    TodayButton { ui.backToToday() }
                        .help(L("{0} — back to today", relativeDays(diff)))
                }
            }
            HStack(spacing: 6) {
                // The app language first, the other language on the far side
                if Lang.isArabic {
                    Text(verbatim: h.local).fontWeight(.semibold)
                    Spacer(minLength: 2)
                    Text(verbatim: h.english)
                } else {
                    Text(verbatim: h.english).fontWeight(.semibold)
                    Spacer(minLength: 2)
                    Text(verbatim: "\(Self.weekdayArabic.string(from: day)) \(h.arabic)")
                }
            }
            .font(.system(size: 11))
            .foregroundStyle(Palette.prayer)
        }
        .lineLimit(1).minimumScaleFactor(0.75)
        .padding(.horizontal, 7)
        .padding(.vertical, 4)
        .background(RoundedRectangle(cornerRadius: 7, style: .continuous).fill(Palette.prayer.opacity(0.13)))
    }
}

/// A round arrow button for changing the month, highlighted under the pointer.
struct MonthArrow: View {
    let symbol: String
    let help: String
    let action: () -> Void
    @StateObject private var hover = HoverState()

    var body: some View {
        Button(action: action) {
            Image(systemName: symbol)
                .font(.system(size: 10, weight: .bold))
                .foregroundStyle(hover.on ? Color.white : Palette.prayer)
                .frame(width: 24, height: 24)
                .background(Circle().fill(hover.on ? Palette.prayer : Palette.prayer.opacity(0.14)))
                .contentShape(Circle())
        }
        .buttonStyle(PressableStyle())
        .onHover { hover.on = $0 }
        .animation(.easeOut(duration: 0.12), value: hover.on)
        .help(help)
    }
}

/// Shrinks slightly while pressed.
struct PressableStyle: ButtonStyle {
    func makeBody(configuration: Configuration) -> some View {
        configuration.label
            .scaleEffect(configuration.isPressed ? 0.88 : 1)
            .animation(.easeOut(duration: 0.1), value: configuration.isPressed)
    }
}

/// A month grid in either calendar, with the other calendar's day under each date.
struct MonthCalendar: View {
    let today: Date
    let system: CalendarSystem
    let hijriOffset: Int
    @ObservedObject var ui: CalendarUIState
    @ObservedObject var log = SalahLog.shared

    private var cal: Calendar { Lang.calendar }

    var body: some View {
        let todayIndex = MonthModel.index(of: today, system, hijriOffset: hijriOffset)
        let model = MonthModel(index: ui.monthIndex ?? todayIndex, system: system, hijriOffset: hijriOffset)
        let lead = (cal.component(.weekday, from: model.days[0]) - cal.firstWeekday + 7) % 7
        let cells: [Date?] = Array(repeating: nil, count: lead) + model.days.map { Optional($0) }
        let rows = (cells.count + 6) / 7

        VStack(spacing: 2) {
            HStack(spacing: 6) {
                MonthArrow(symbol: "chevron.backward", help: L("Previous month")) { ui.monthIndex = model.index - 1 }
                Spacer(minLength: 0)
                VStack(spacing: 0) {
                    monthMenu(model, todayIndex: todayIndex)
                    Text(verbatim: model.subtitle)
                        .font(.system(size: 9, weight: .semibold))
                        .foregroundStyle(Palette.prayer)
                        .lineLimit(1).minimumScaleFactor(0.6)
                }
                Spacer(minLength: 0)
                MonthArrow(symbol: "chevron.forward", help: L("Next month")) { ui.monthIndex = model.index + 1 }
            }
            .padding(.bottom, 1)

            HStack(spacing: 0) {
                ForEach(0..<7, id: \.self) { i in
                    Text(cal.veryShortWeekdaySymbols[(i + cal.firstWeekday - 1) % 7])
                        .font(.system(size: 8.5, weight: .semibold))
                        .foregroundStyle(.tertiary)
                        .frame(maxWidth: .infinity)
                }
            }

            ForEach(0..<rows, id: \.self) { r in
                HStack(spacing: 0) {
                    ForEach(0..<7, id: \.self) { c in
                        let i = r * 7 + c
                        if i < cells.count, let day = cells[i] {
                            dayCell(day)
                        } else {
                            Color.clear.frame(maxWidth: .infinity, maxHeight: .infinity)
                        }
                    }
                }
                .frame(height: rows > 5 ? 14 : 17)
            }
        }
    }

    /// Click the month name to jump to any month of that year.
    private func monthMenu(_ model: MonthModel, todayIndex: Int) -> some View {
        let names = system == .gregorian ? cal.monthSymbols : HijriDate.monthsLocal
        return Menu {
            ForEach(0..<12, id: \.self) { m in
                Button {
                    ui.monthIndex = model.year * 12 + m
                } label: {
                    if m + 1 == model.month { Label(names[m], systemImage: "checkmark") } else { Text(names[m]) }
                }
            }
            Divider()
            Button(L("Previous year ({0})", String(model.year - 1))) { ui.monthIndex = model.index - 12 }
            Button(L("Next year ({0})", String(model.year + 1))) { ui.monthIndex = model.index + 12 }
            Divider()
            Button(L("This month")) { ui.monthIndex = nil }
        } label: {
            // One Text, so the menu keeps the arrow after the name
            (Text(verbatim: model.title + " ").font(.system(size: 11.5, weight: .semibold)).foregroundColor(.primary)
             + Text(Image(systemName: "chevron.down")).font(.system(size: 7, weight: .bold)).foregroundColor(.secondary))
                .lineLimit(1).minimumScaleFactor(0.75)
        }
        .menuStyle(.borderlessButton)
        .menuIndicator(.hidden)
        .fixedSize()
        .help(L("Choose a month"))
    }

    private func dayCell(_ day: Date) -> some View {
        let isToday = cal.isDate(day, inSameDayAs: today)
        let isSelected = ui.selected.map { cal.isDate(day, inSameDayAs: $0) } ?? false
        let h = HijriDate(day, offset: hijriOffset)
        let gDay = cal.component(.day, from: day)
        let isFriday = cal.component(.weekday, from: day) == 6

        // Main number in the chosen calendar, the other calendar underneath.
        // The first day of a month in the small row shows that month's name.
        let main: String, small: String, smallIsMonth: Bool
        switch system {
        case .gregorian:
            main = "\(gDay)"
            smallIsMonth = h.day == 1
            small = smallIsMonth ? h.monthShortLocal : "\(h.day)"
        case .hijri:
            main = "\(h.day)"
            smallIsMonth = gDay == 1
            small = smallIsMonth ? cal.shortMonthSymbols[cal.component(.month, from: day) - 1] : "\(gDay)"
        }

        return VStack(spacing: -2) {
            Text(verbatim: main)
                .font(.system(size: 10.5, weight: isToday || isSelected ? .bold : .medium, design: .rounded))
                .foregroundStyle(isToday ? Color.white : (isFriday ? Palette.prayer : .primary))
            Text(verbatim: small)
                .font(.system(size: 7.5, weight: smallIsMonth ? .bold : .regular, design: .rounded))
                .foregroundStyle(isToday ? Color.white.opacity(0.85) : (smallIsMonth ? Palette.prayer : .secondary))
                .lineLimit(1).minimumScaleFactor(0.6)
        }
        .monospacedDigit()
        .frame(maxWidth: .infinity, maxHeight: .infinity)
        .background(RoundedRectangle(cornerRadius: 5, style: .continuous).fill(isToday ? Palette.prayer : .clear))
        .overlay(RoundedRectangle(cornerRadius: 5, style: .continuous)
            .strokeBorder(isToday ? Color.white.opacity(0.9) : Palette.prayer, lineWidth: 1.5)
            .opacity(isSelected ? 1 : 0))
        .overlay(alignment: .topTrailing) { salahDot(day, isToday: isToday) }
        .contentShape(Rectangle())
        .onTapGesture {
            ui.selected = isSelected || isToday ? nil : cal.startOfDay(for: day)
        }
        .help("\(day.formatted(Date.FormatStyle(date: .complete, time: .omitted).locale(Lang.locale)))\n"
              + h.bothLanguages + salahHelp(day))
    }

    /// Green when all five prayers were ticked that day, orange when some were
    @ViewBuilder private func salahDot(_ day: Date, isToday: Bool) -> some View {
        let n = log.count(on: day)
        if n > 0 {
            Circle()
                .fill(n == 5 ? Palette.green : Palette.orange)
                .overlay(Circle().strokeBorder(isToday ? Color.white : .clear, lineWidth: 0.8))
                .frame(width: 4.5, height: 4.5)
                .offset(x: -1.5, y: 1.5)
        }
    }

    private func salahHelp(_ day: Date) -> String {
        let n = log.count(on: day)
        return n > 0 ? "\n" + L("Prayed {0} of 5", "\(n)") + " · \(n * 20)%" : ""
    }
}

struct PrayerSection: View {
    @ObservedObject var settings = AppSettings.shared
    @ObservedObject var location = LocationProvider.shared
    @ObservedObject var athan = AthanPlayer.shared
    @ObservedObject var reminder = PrayerReminder.shared
    @ObservedObject var calendar = CalendarUIState.shared
    @ObservedObject var log = SalahLog.shared

    var body: some View {
        Card(title: L("Prayer Times"), symbol: "moon.stars.fill", trailing: {
            if let loc = resolvedLocation(settings, location) {
                HStack(spacing: 3) {
                    Image(systemName: "location.fill").font(.system(size: 7.5))
                    Text(loc.name).lineLimit(1).truncationMode(.tail)
                }
                .font(.system(size: 9.5, weight: .medium))
            }
        }) {
            TimelineView(.periodic(from: .now, by: 1)) { ctx in
                VStack(alignment: .leading, spacing: 2) {
                    if let loc = resolvedLocation(settings, location) {
                        let schedule = PrayerSchedule(now: ctx.date, location: loc, settings: settings)
                        // A day clicked in the calendar shows that day's times
                        let otherDay = calendar.selected.flatMap { Calendar.current.isDate($0, inSameDayAs: ctx.date) ? nil : $0 }
                        let times = otherDay.map {
                            PrayerCalculator.times(for: $0, latitude: loc.latitude, longitude: loc.longitude,
                                                   method: settings.method, hanafi: settings.hanafiAsr)
                        } ?? schedule.today

                        if let b = reminder.banner, b.until > ctx.date {
                            reminderBanner(b)
                        } else if let day = otherDay {
                            otherDayLine(day, now: ctx.date)
                                .padding(.bottom, 4)
                        } else {
                            statusLine(schedule: schedule, now: ctx.date)
                                .padding(.bottom, 4)
                        }

                        // Salah progress of the day shown (today or a past day); none for days ahead
                        let day = otherDay ?? ctx.date
                        let notAhead = Calendar.current.startOfDay(for: day) <= Calendar.current.startOfDay(for: ctx.date)
                        if notAhead {
                            SalahProgress(count: log.count(on: day), isToday: otherDay == nil)
                                .padding(.bottom, 3)
                        }

                        ForEach(Prayer.allCases) { p in
                            PrayerRow(prayer: p, time: times[p],
                                      isNext: otherDay == nil && p == schedule.next
                                        && Calendar.current.isDate(schedule.nextTime, inSameDayAs: ctx.date),
                                      isPast: otherDay == nil && (times[p] ?? .distantFuture) < ctx.date,
                                      mode: settings.alertMode(p), alertsOn: settings.remindersEnabled,
                                      tick: SalahLog.prayers.contains(p) && notAhead
                                        ? SalahTick(done: log.isDone(p, on: day),
                                                    enabled: SalahLog.canTick(p, day: day, time: times[p], now: ctx.date),
                                                    toggle: { log.toggle(p, on: day) })
                                        : nil)
                        }
                    } else {
                        Text(location.status.isEmpty ? L("Waiting for your location…") : L(location.status))
                            .font(.system(size: 11)).foregroundStyle(.secondary)
                            .fixedSize(horizontal: false, vertical: true)
                        HStack {
                            if location.denied {
                                Button(L("Open Location Settings")) { PrivacySettings.openLocation() }
                            }
                            Button(L("Choose a city…")) { SettingsWindowController.show() }
                        }
                        .controlSize(.small)
                    }
                }
            }
        }
    }

    /// "Thu, 18 Feb · In 61 days" with a button back to today
    private func otherDayLine(_ day: Date, now: Date) -> some View {
        let cal = Calendar.current
        let diff = cal.dateComponents([.day], from: cal.startOfDay(for: now), to: cal.startOfDay(for: day)).day ?? 0
        let h = HijriDate(day, offset: settings.hijriOffset)
        return HStack(spacing: 5) {
            Image(systemName: "calendar").font(.system(size: 10))
            VStack(alignment: .leading, spacing: 0) {
                (Text(day, format: .dateTime.weekday(.abbreviated).day().month(.abbreviated))
                 + Text(verbatim: " · \(h.day) \(h.monthLocal)"))
                    .font(.system(size: 10.5, weight: .semibold))
                Text(relativeDays(diff)).font(.system(size: 9)).foregroundStyle(.secondary)
            }
            .lineLimit(1).minimumScaleFactor(0.75)
            Spacer(minLength: 4)
            TodayButton { calendar.backToToday() }
        }
        .foregroundStyle(Palette.prayer)
    }

    private func reminderBanner(_ b: ReminderBanner) -> some View {
        HStack(spacing: 6) {
            Image(systemName: "bell.badge.fill").font(.system(size: 11))
            VStack(alignment: .leading, spacing: 0) {
                Text(b.title).font(.system(size: 11, weight: .semibold))
                Text(b.body).font(.system(size: 10)).opacity(0.85)
            }
            .lineLimit(1).minimumScaleFactor(0.8)
            Spacer(minLength: 2)
            Button { reminder.banner = nil } label: {
                Image(systemName: "xmark").font(.system(size: 9, weight: .bold))
            }
            .buttonStyle(.plain)
        }
        .foregroundStyle(.white)
        .padding(.horizontal, 8)
        .padding(.vertical, 2)
        .background(RoundedRectangle(cornerRadius: 8, style: .continuous).fill(Palette.prayer))
        .padding(.bottom, 2)
    }

    @ViewBuilder private func statusLine(schedule: PrayerSchedule, now: Date) -> some View {
        HStack(spacing: 5) {
            if athan.isPlaying {
                AnimatedSpeaker()
                Text(L("Athan {0}", settings.athanVoice.title) + (athan.prayer.map { " · \($0.name)" } ?? ""))
                    .fontWeight(.semibold)
                Spacer(minLength: 4)
                Button { athan.stop() } label: {
                    Label(L("Stop"), systemImage: "stop.fill").font(.system(size: 10, weight: .semibold))
                }
                .buttonStyle(.borderless)
            } else {
                Text(L("{0} in {1}", schedule.next.name, PrayerSchedule.countdown(from: now, to: schedule.nextTime)))
                    .fontWeight(.semibold)
                    .monospacedDigit()
                Spacer(minLength: 4)
                if settings.remindersEnabled {
                    let mode = settings.alertMode(schedule.next)
                    HStack(spacing: 3) {
                        Image(systemName: mode.symbol)
                        Text(mode == .athan ? settings.athanVoice.title : mode.title)
                    }
                    .font(.system(size: 9.5))
                    .foregroundStyle(.secondary)
                    .help(L("What happens at {0} — change it with the icons below or in Settings", schedule.next.name))
                } else {
                    Button { settings.remindersEnabled = true } label: {
                        Label(L("Alerts off"), systemImage: "bell.slash").font(.system(size: 9.5, weight: .medium))
                    }
                    .buttonStyle(.plain)
                    .foregroundStyle(.secondary)
                    .help(L("Every Athan and reminder is off — click to turn them back on"))
                }
            }
        }
        .font(.system(size: 10.5))
        .foregroundStyle(Palette.prayer)
    }
}

struct PrayerRow: View {
    let prayer: Prayer
    let time: Date?
    let isNext: Bool
    let isPast: Bool
    let mode: AlertMode
    let alertsOn: Bool
    /// The "prayed" checkbox; nil for Sunrise and for days ahead
    var tick: SalahTick? = nil

    var body: some View {
        HStack(spacing: 6) {
            HStack(spacing: 6) {
                Image(systemName: prayer.symbol)
                    .font(.system(size: 10.5, weight: .medium))
                    .frame(width: 16)
                    .foregroundStyle(isNext ? Palette.prayer : .secondary)
                Text(prayer.name).font(.system(size: 12, weight: isNext ? .semibold : .regular))
                if !Lang.isArabic {
                    Text(prayer.arabic).font(.system(size: 11)).foregroundStyle(.secondary)
                }
                Spacer(minLength: 2)
                if alertsOn {
                    Button { AppSettings.shared.cycleAlertMode(for: prayer) } label: {
                        Image(systemName: mode.symbol)
                            .font(.system(size: 9))
                            .foregroundStyle(mode == .off ? Color.secondary.opacity(0.6) : Palette.prayer)
                            .frame(width: 16, height: 16)
                            .contentShape(Rectangle())
                    }
                    .buttonStyle(.plain)
                    .help(L("{0}: {1} — click to change", prayer.name, mode.title))
                }
                Group {
                    if let time { Text(time, format: .dateTime.hour().minute()) } else { Text("—") }
                }
                .font(.system(size: 12, weight: isNext ? .semibold : .medium))
                .monospacedDigit()
            }
            .lineLimit(1)
            .opacity(isPast && !isNext ? 0.5 : 1)

            // Same width on every row, so the times line up
            Group {
                if let tick {
                    SalahCheckbox(prayer: prayer, tick: tick)
                } else {
                    Color.clear
                }
            }
            .frame(width: 16, height: 16)
        }
        .padding(.leading, 7)
        .padding(.trailing, 5)
        .padding(.vertical, 3.5)
        .background(
            RoundedRectangle(cornerRadius: 7, style: .continuous)
                .fill(isNext ? Palette.prayer.opacity(0.16) : .clear)
        )
    }
}

// MARK: - Salah progress

struct SalahTick {
    let done: Bool
    let enabled: Bool
    let toggle: () -> Void
}

/// A round checkbox: ticked when the prayer was prayed.
struct SalahCheckbox: View {
    let prayer: Prayer
    let tick: SalahTick
    @StateObject private var hover = HoverState()

    var body: some View {
        Button(action: tick.toggle) {
            ZStack {
                Circle()
                    .fill(tick.done ? Palette.green : (hover.on && tick.enabled ? Palette.green.opacity(0.15) : .clear))
                Circle()
                    .strokeBorder(tick.done ? Palette.green : Color.secondary.opacity(tick.enabled ? 0.7 : 0.3),
                                  lineWidth: 1.4)
                if tick.done {
                    Image(systemName: "checkmark").font(.system(size: 8, weight: .heavy)).foregroundStyle(.white)
                }
            }
            .frame(width: 15, height: 15)
            .contentShape(Circle())
        }
        .buttonStyle(PressableStyle())
        .disabled(!tick.enabled)
        .onHover { hover.on = $0 }
        .animation(.easeOut(duration: 0.15), value: tick.done)
        .help(!tick.enabled ? L("You can tick {0} once its time comes", prayer.name)
              : tick.done ? L("{0} prayed — click to undo", prayer.name)
              : L("Tick when you have prayed {0}", prayer.name))
    }
}

/// "Prayed 3 of 5 ━━━━━━━── 60%"
struct SalahProgress: View {
    let count: Int
    let isToday: Bool

    var body: some View {
        let percent = count * 20
        let color = count == 5 ? Palette.green : Palette.prayer
        HStack(spacing: 6) {
            Image(systemName: count == 5 ? "checkmark.seal.fill" : "checkmark.circle")
                .font(.system(size: 10, weight: .semibold))
                .foregroundStyle(color)
            Text(L("Prayed {0} of 5", "\(count)"))
                .font(.system(size: 10, weight: .semibold))
                .lineLimit(1).minimumScaleFactor(0.8)
                .fixedSize()
            GeometryReader { g in
                ZStack(alignment: .leading) {
                    Capsule().fill(Palette.track)
                    Capsule().fill(color).frame(width: g.size.width * CGFloat(percent) / 100)
                }
            }
            .frame(height: 5)
            .animation(.easeOut(duration: 0.3), value: percent)
            Text(verbatim: "\(percent)%")
                .font(.system(size: 10, weight: .bold, design: .rounded))
                .monospacedDigit()
                .foregroundStyle(color)
                .frame(minWidth: 30, alignment: .trailing)
        }
        .padding(.horizontal, 7)
        .padding(.vertical, 3)
        .background(RoundedRectangle(cornerRadius: 7, style: .continuous).fill(Palette.row))
        .help(isToday ? L("Your Salah today: {0}%", "\(percent)") : L("Your Salah that day: {0}%", "\(percent)"))
    }
}

// MARK: - Clipboard

final class ClipboardUIState: ObservableObject {
    @Published var copiedID: UUID?
    @Published var dropTargeted = false
}

final class HoverState: ObservableObject {
    @Published var on = false
}

struct ClipboardSection: View {
    @ObservedObject var store = ClipboardStore.shared
    @StateObject private var ui = ClipboardUIState()

    var body: some View {
        Card(title: L("Clipboard"), symbol: "doc.on.clipboard", trailing: {
            if !store.items.isEmpty {
                Text("\(store.items.count)").font(.system(size: 10, weight: .medium)).monospacedDigit()
                Button { store.clearUnpinned() } label: {
                    Image(systemName: "trash").font(.system(size: 10))
                }
                .buttonStyle(.plain)
                .help(L("Clear history (keeps pinned)"))
            }
        }) {
            if store.items.isEmpty {
                VStack(spacing: 6) {
                    Image(systemName: "doc.on.doc").font(.system(size: 22)).foregroundStyle(.tertiary)
                    Text(L("Copy any text or image and it will be saved here.\nYou can also drop files on this box."))
                        .font(.system(size: 11)).foregroundStyle(.secondary).multilineTextAlignment(.center)
                }
                .frame(maxWidth: .infinity, maxHeight: .infinity)
            } else {
                ScrollView(.vertical, showsIndicators: false) {
                    LazyVStack(spacing: 5) {
                        ForEach(store.items) { item in
                            ClipRow(item: item, copied: ui.copiedID == item.id) { copy(item) }
                        }
                    }
                }
            }
        }
        .overlay(
            RoundedRectangle(cornerRadius: 16, style: .continuous)
                .strokeBorder(Color.accentColor, style: StrokeStyle(lineWidth: 2, dash: [6, 4]))
                .opacity(ui.dropTargeted ? 1 : 0)
        )
        .onDrop(of: [.fileURL, .image, .text], isTargeted: $ui.dropTargeted) { store.importDropped($0) }
    }

    private func copy(_ item: ClipItem) {
        store.copy(item)
        ui.copiedID = item.id
        DispatchQueue.main.asyncAfter(deadline: .now() + 1.2) {
            if ui.copiedID == item.id { ui.copiedID = nil }
        }
    }
}

struct ClipRow: View {
    let item: ClipItem
    let copied: Bool
    let onCopy: () -> Void
    @ObservedObject private var store = ClipboardStore.shared
    @StateObject private var hoverState = HoverState()
    private var hover: Bool { hoverState.on }

    var body: some View {
        HStack(spacing: 8) {
            preview
            VStack(alignment: .leading, spacing: 2) {
                Text(title).font(.system(size: 11.5)).lineLimit(2).truncationMode(.tail)
                Text(subtitle).font(.system(size: 9.5)).foregroundStyle(.tertiary)
            }
            Spacer(minLength: 2)
            if copied {
                Label(L("Copied"), systemImage: "checkmark")
                    .font(.system(size: 10, weight: .semibold))
                    .foregroundStyle(Palette.green)
                    .transition(.opacity)
            } else {
                HStack(spacing: 2) {
                    iconButton(item.pinned ? "pin.fill" : "pin", help: item.pinned ? L("Unpin") : L("Pin (never removed)"),
                               tint: item.pinned ? .accentColor : .secondary) { store.togglePin(item) }
                        .opacity(item.pinned || hover ? 1 : 0.35)
                    iconButton("xmark", help: L("Delete"), tint: .secondary) { store.delete(item) }
                        .opacity(hover ? 1 : 0.35)
                }
            }
        }
        .padding(6)
        .background(RoundedRectangle(cornerRadius: 10, style: .continuous).fill(hover ? Palette.rowHover : Palette.row))
        .contentShape(Rectangle())
        .onTapGesture(perform: onCopy)
        .onHover { hoverState.on = $0 }
        .onDrag { store.dragProvider(item) }
        .help(L("Click to copy"))
        .contextMenu {
            Button(L("Copy"), action: onCopy)
            Button(item.pinned ? L("Unpin") : L("Pin")) { store.togglePin(item) }
            Button(L("Save to Downloads")) { store.saveToDownloads(item) }
            Divider()
            Button(L("Delete"), role: .destructive) { store.delete(item) }
        }
        .animation(.easeOut(duration: 0.15), value: copied)
    }

    @ViewBuilder private var preview: some View {
        if item.kind == .image, let img = store.thumbnail(item) {
            Image(nsImage: img)
                .resizable()
                .aspectRatio(contentMode: .fill)
                .frame(width: 34, height: 34)
                .clipShape(RoundedRectangle(cornerRadius: 7, style: .continuous))
        } else {
            Image(systemName: item.kind == .image ? "photo" : "text.alignleft")
                .font(.system(size: 13))
                .foregroundStyle(.secondary)
                .frame(width: 34, height: 34)
                .background(RoundedRectangle(cornerRadius: 7, style: .continuous).fill(Palette.track))
        }
    }

    private var title: String {
        switch item.kind {
        case .text:
            return (item.text ?? "").trimmingCharacters(in: .whitespacesAndNewlines)
                .replacingOccurrences(of: "\n", with: " ")
        case .image: return L("Image") + (store.imageSize(item).map { " · \($0)" } ?? "")
        }
    }

    private var subtitle: String {
        let f = RelativeDateTimeFormatter()
        f.unitsStyle = .short
        f.locale = Lang.locale
        let when = Date().timeIntervalSince(item.date) < 10 ? L("just now") : f.localizedString(for: item.date, relativeTo: Date())
        return item.pinned ? L("Pinned · {0}", when) : when
    }

    private func iconButton(_ symbol: String, help: String, tint: Color, action: @escaping () -> Void) -> some View {
        Button(action: action) {
            Image(systemName: symbol)
                .font(.system(size: 10, weight: .semibold))
                .foregroundStyle(tint)
                .frame(width: 20, height: 20)
                .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .help(help)
    }
}

/// A speaker that animates while the Athan plays (the animation needs macOS 14).
struct AnimatedSpeaker: View {
    var body: some View {
        if #available(macOS 14.0, *) {
            Image(systemName: "speaker.wave.2.fill").symbolEffect(.variableColor.iterative)
        } else {
            Image(systemName: "speaker.wave.2.fill")
        }
    }
}
