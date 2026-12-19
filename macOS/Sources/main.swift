import AppKit

let app = NSApplication.shared
let delegate = AppDelegate()
app.delegate = delegate
app.setActivationPolicy(.accessory)

if CommandLine.arguments.contains("--diagnose") {
    Diagnostics.run()
    exit(0)
}
app.run()
