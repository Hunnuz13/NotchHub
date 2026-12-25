import Foundation
import IOKit
import IOKit.ps

final class SystemMonitor: ObservableObject {
    static let shared = SystemMonitor()

    /// The processor's name, for example "Apple M3 Pro"
    static let chipName: String = {
        var size = 0
        guard sysctlbyname("machdep.cpu.brand_string", nil, &size, nil, 0) == 0, size > 1 else { return "Mac" }
        var buf = [CChar](repeating: 0, count: size)
        guard sysctlbyname("machdep.cpu.brand_string", &buf, &size, nil, 0) == 0 else { return "Mac" }
        // Intel names carry extras such as "(R)" and "CPU @ 2.30GHz"
        return String(cString: buf).replacingOccurrences(of: "(R)", with: "").replacingOccurrences(of: "(TM)", with: "")
            .components(separatedBy: " CPU").first!.trimmingCharacters(in: .whitespaces)
    }()

    /// Physical processor cores
    static let coreCount: Int = {
        var n: Int32 = 0
        var size = MemoryLayout<Int32>.size
        return sysctlbyname("hw.physicalcpu", &n, &size, nil, 0) == 0 && n > 0 ? Int(n) : ProcessInfo.processInfo.activeProcessorCount
    }()

    @Published var hasBattery = true
    @Published var batteryPercent: Int = 0
    @Published var isCharging = false
    @Published var onPower = false
    @Published var isCharged = false
    @Published var minutesRemaining: Int?
    @Published var cycleCount: Int?
    @Published var healthPercent: Int?
    @Published var batteryTemp: Double?
    @Published var currentMah: Int?
    @Published var fullChargeMah: Int?
    @Published var designMah: Int?
    @Published var lastCharge: LastCharge?
    @Published var cpuTemp: Double?
    @Published var cpuUsage: Double = 0
    @Published var thermalState: ProcessInfo.ThermalState = .nominal
    @Published var memUsed: UInt64 = 0
    @Published var memTotal: UInt64 = ProcessInfo.processInfo.physicalMemory
    @Published var memTemp: Double?
    /// true when the temperature comes from a dedicated memory sensor, false when from the chip around it
    @Published var memTempDedicated = false

    private var timer: Timer?
    private let temps = HIDTemperatureReader()
    private var lastTicks: (busy: UInt64, total: UInt64)?
    private var powerSource: CFRunLoopSource?
    private var logCharge: LastCharge?
    private let d = UserDefaults.standard

    private init() {
        if let date = d.object(forKey: "lastUnplugDate") as? Date {
            lastCharge = LastCharge(date: date, percent: d.integer(forKey: "lastUnplugPercent"), exact: true)
        }
        refresh()
    }

    /// Watches the power adapter all the time (not only while the panel is open),
    /// so the moment the charger is unplugged can be remembered as "last charged".
    func startPowerWatch() {
        guard powerSource == nil else { return }
        powerSource = IOPSNotificationCreateRunLoopSource({ _ in
            SystemMonitor.shared.powerSourceChanged()
        }, nil)?.takeRetainedValue()
        if let powerSource { CFRunLoopAddSource(CFRunLoopGetMain(), powerSource, .defaultMode) }
        loadChargeFromPowerLog()
    }

    private func powerSourceChanged() {
        let wasOnPower = onPower
        readBattery()
        if wasOnPower && !onPower && hasBattery {
            let c = LastCharge(date: Date(), percent: batteryPercent, exact: true)
            d.set(c.date, forKey: "lastUnplugDate")
            d.set(c.percent, forKey: "lastUnplugPercent")
            lastCharge = c
        }
    }

    /// Reads the system power log once for the last time the charger was unplugged.
    private func loadChargeFromPowerLog() {
        DispatchQueue.global(qos: .utility).async {
            let found = PowerLog.lastUnplug()
            DispatchQueue.main.async {
                self.logCharge = found
                self.lastCharge = LastCharge.best(self.lastCharge, found)
            }
        }
    }

    func start() {
        refresh()
        guard timer == nil else { return }
        let t = Timer(timeInterval: 2, repeats: true) { [weak self] _ in self?.refresh() }
        RunLoop.main.add(t, forMode: .common)
        timer = t
    }

    func stop() {
        timer?.invalidate()
        timer = nil
    }

    func refresh() {
        readBattery()
        let t = temps.temperatures()
        cpuTemp = t.cpu
        memTemp = t.memory
        memTempDedicated = t.memoryDedicated
        cpuUsage = readCPUUsage()
        readMemory()
        thermalState = ProcessInfo.processInfo.thermalState
    }

    private func readBattery() {
        guard let info = IOPSCopyPowerSourcesInfo()?.takeRetainedValue(),
              let list = IOPSCopyPowerSourcesList(info)?.takeRetainedValue() as? [CFTypeRef] else {
            hasBattery = false; return
        }
        var found = false
        for ps in list {
            guard let desc = IOPSGetPowerSourceDescription(info, ps)?.takeUnretainedValue() as? [String: Any],
                  (desc[kIOPSTypeKey] as? String) == kIOPSInternalBatteryType else { continue }
            found = true
            let cur = desc[kIOPSCurrentCapacityKey] as? Int ?? 0
            let max = desc[kIOPSMaxCapacityKey] as? Int ?? 100
            batteryPercent = max > 0 ? Int((Double(cur) / Double(max) * 100).rounded()) : cur
            isCharging = desc[kIOPSIsChargingKey] as? Bool ?? false
            isCharged = desc[kIOPSIsChargedKey] as? Bool ?? false
            onPower = (desc[kIOPSPowerSourceStateKey] as? String) == kIOPSACPowerValue
            let minutes = isCharging ? desc[kIOPSTimeToFullChargeKey] as? Int : desc[kIOPSTimeToEmptyKey] as? Int
            minutesRemaining = (minutes ?? -1) > 0 ? minutes : nil
        }
        hasBattery = found
        guard found else { return }

        let svc = IOServiceGetMatchingService(kIOMainPortDefault, IOServiceMatching("AppleSmartBattery"))
        guard svc != 0 else { return }
        defer { IOObjectRelease(svc) }
        func prop(_ key: String) -> Int? {
            IORegistryEntryCreateCFProperty(svc, key as CFString, kCFAllocatorDefault, 0)?.takeRetainedValue() as? Int
        }
        cycleCount = prop("CycleCount")
        let maxCap = prop("AppleRawMaxCapacity") ?? prop("NominalChargeCapacity")
        let design = prop("DesignCapacity")
        fullChargeMah = maxCap
        designMah = design
        currentMah = prop("AppleRawCurrentCapacity")
        if let maxCap, let design, design > 0 {
            healthPercent = min(100, Int((Double(maxCap) / Double(design) * 100).rounded()))
        }
        // Reported in hundredths of a degree Celsius
        if let t = prop("Temperature"), t > 0 { batteryTemp = Double(t) / 100 }
    }

    private func readMemory() {
        var stats = vm_statistics64()
        var count = mach_msg_type_number_t(MemoryLayout<vm_statistics64_data_t>.stride / MemoryLayout<integer_t>.stride)
        let result = withUnsafeMutablePointer(to: &stats) {
            $0.withMemoryRebound(to: integer_t.self, capacity: Int(count)) {
                host_statistics64(mach_host_self(), HOST_VM_INFO64, $0, &count)
            }
        }
        guard result == KERN_SUCCESS else { return }
        // Same idea as Activity Monitor's "Memory Used": app memory + wired + compressed
        let page = UInt64(vm_kernel_page_size)
        let internalPages = UInt64(stats.internal_page_count), purgeable = UInt64(stats.purgeable_count)
        let app = internalPages > purgeable ? internalPages - purgeable : 0
        memUsed = (app + UInt64(stats.wire_count) + UInt64(stats.compressor_page_count)) * page
        memTotal = ProcessInfo.processInfo.physicalMemory
    }

    private func readCPUUsage() -> Double {
        var load = host_cpu_load_info()
        var count = mach_msg_type_number_t(MemoryLayout<host_cpu_load_info_data_t>.stride / MemoryLayout<integer_t>.stride)
        let result = withUnsafeMutablePointer(to: &load) {
            $0.withMemoryRebound(to: integer_t.self, capacity: Int(count)) {
                host_statistics(mach_host_self(), HOST_CPU_LOAD_INFO, $0, &count)
            }
        }
        guard result == KERN_SUCCESS else { return cpuUsage }
        let user = UInt64(load.cpu_ticks.0), system = UInt64(load.cpu_ticks.1)
        let idle = UInt64(load.cpu_ticks.2), nice = UInt64(load.cpu_ticks.3)
        let busy = user + system + nice
        let total = busy + idle
        defer { lastTicks = (busy, total) }
        guard let last = lastTicks, total > last.total else { return cpuUsage }
        return Double(busy - last.busy) / Double(total - last.total) * 100
    }
}

/// Reads Apple Silicon temperature sensors through the IOHID event system.
final class HIDTemperatureReader {
    private typealias CreateFn = @convention(c) (CFAllocator?) -> OpaquePointer?
    private typealias SetMatchingFn = @convention(c) (OpaquePointer, CFDictionary) -> Int32
    private typealias CopyServicesFn = @convention(c) (OpaquePointer) -> Unmanaged<CFArray>?
    private typealias CopyPropertyFn = @convention(c) (OpaquePointer, CFString) -> Unmanaged<CFTypeRef>?
    private typealias CopyEventFn = @convention(c) (OpaquePointer, Int64, Int32, Int64) -> OpaquePointer?
    private typealias GetFloatFn = @convention(c) (OpaquePointer, UInt32) -> Double

    private var client: OpaquePointer?
    private var services: CFArray?
    private(set) var sensors: [(name: String, service: OpaquePointer)] = []
    private var copyEvent: CopyEventFn?
    private var getFloat: GetFloatFn?

    private static let temperatureEvent: Int64 = 15

    init() {
        guard let h = dlopen("/System/Library/Frameworks/IOKit.framework/IOKit", RTLD_NOW),
              let c = dlsym(h, "IOHIDEventSystemClientCreate"),
              let m = dlsym(h, "IOHIDEventSystemClientSetMatching"),
              let s = dlsym(h, "IOHIDEventSystemClientCopyServices"),
              let p = dlsym(h, "IOHIDServiceClientCopyProperty"),
              let e = dlsym(h, "IOHIDServiceClientCopyEvent"),
              let f = dlsym(h, "IOHIDEventGetFloatValue") else { return }
        let create = unsafeBitCast(c, to: CreateFn.self)
        let setMatching = unsafeBitCast(m, to: SetMatchingFn.self)
        let copyServices = unsafeBitCast(s, to: CopyServicesFn.self)
        let copyProperty = unsafeBitCast(p, to: CopyPropertyFn.self)
        copyEvent = unsafeBitCast(e, to: CopyEventFn.self)
        getFloat = unsafeBitCast(f, to: GetFloatFn.self)

        guard let client = create(kCFAllocatorDefault) else { return }
        self.client = client
        let matching = ["PrimaryUsagePage": 0xff00, "PrimaryUsage": 5] as CFDictionary
        _ = setMatching(client, matching)
        guard let arr = copyServices(client)?.takeRetainedValue() else { return }
        services = arr
        for i in 0..<CFArrayGetCount(arr) {
            guard let raw = CFArrayGetValueAtIndex(arr, i) else { continue }
            let svc = OpaquePointer(raw)
            let name = copyProperty(svc, "Product" as CFString)?.takeRetainedValue() as? String ?? ""
            sensors.append((name, svc))
        }
    }

    func readAll() -> [(name: String, value: Double)] {
        guard let copyEvent, let getFloat else { return [] }
        var out: [(String, Double)] = []
        for s in sensors {
            guard let ev = copyEvent(s.service, Self.temperatureEvent, 0, 0) else { continue }
            let v = getFloat(ev, UInt32(Self.temperatureEvent << 16))
            Unmanaged<AnyObject>.fromOpaque(UnsafeRawPointer(ev)).release()
            if v > 5 && v < 130 { out.append((s.name, v)) }
        }
        return out
    }

    func temperatures() -> (cpu: Double?, memory: Double?, memoryDedicated: Bool) {
        let all = readAll()
        func average(_ match: (String) -> Bool) -> Double? {
            let values = all.filter { match($0.name) }.map(\.value)
            return values.isEmpty ? nil : values.reduce(0, +) / Double(values.count)
        }
        let cpu = average { $0.contains("tdie") }
            ?? average { $0.contains("ACC MTR") }
            ?? average { $0.lowercased().contains("cpu") }
        // Apple Silicon memory is inside the chip package. Use a memory sensor when the Mac
        // has one; otherwise the chip's other on-package sensors, which sit next to the memory.
        if let mem = average({ let n = $0.lowercased(); return n.contains("dram") || n.contains("mem") }) {
            return (cpu, mem, true)
        }
        return (cpu, average { $0.contains("tdev") } ?? cpu, false)
    }
}

struct LastCharge: Equatable {
    let date: Date
    let percent: Int
    /// false when the real moment is older than the power log; the date is then "before this"
    let exact: Bool

    static func best(_ a: LastCharge?, _ b: LastCharge?) -> LastCharge? {
        guard let a else { return b }
        guard let b else { return a }
        if a.exact != b.exact { return a.exact ? a : b }
        return a.date > b.date ? a : b
    }
}

/// Reads `pmset -g log` for the last switch from the power adapter to the battery.
enum PowerLog {
    static func lastUnplug() -> LastCharge? {
        let p = Process()
        p.executableURL = URL(fileURLWithPath: "/usr/bin/pmset")
        p.arguments = ["-g", "log"]
        let pipe = Pipe()
        p.standardOutput = pipe
        p.standardError = FileHandle.nullDevice
        guard (try? p.run()) != nil else { return nil }
        let data = pipe.fileHandleForReading.readDataToEndOfFile()
        p.waitUntilExit()
        guard let text = String(data: data, encoding: .utf8) else { return nil }
        return parse(text)
    }

    static func parse(_ text: String) -> LastCharge? {
        let regex = try! NSRegularExpression(
            pattern: #"^(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d [+-]\d{4}) .*Using (AC|Batt)\(Charge: ?(\d+)\)"#,
            options: .anchorsMatchLines)
        let f = DateFormatter()
        f.locale = Locale(identifier: "en_US_POSIX")
        f.dateFormat = "yyyy-MM-dd HH:mm:ss Z"
        let ns = text as NSString
        var first: LastCharge?
        var sawAC = false
        var unplug: LastCharge?
        for m in regex.matches(in: text, range: NSRange(location: 0, length: ns.length)) {
            guard let date = f.date(from: ns.substring(with: m.range(at: 1))),
                  let charge = Int(ns.substring(with: m.range(at: 3))) else { continue }
            let onAC = ns.substring(with: m.range(at: 2)) == "AC"
            if first == nil { first = LastCharge(date: date, percent: charge, exact: false) }
            if onAC {
                sawAC = true
                unplug = nil
            } else if sawAC && unplug == nil {
                unplug = LastCharge(date: date, percent: charge, exact: true)
            }
        }
        if let unplug { return unplug }
        // Never on the adapter during the whole log: the last charge was before it began
        return sawAC ? nil : first
    }
}
