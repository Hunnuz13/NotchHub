<p align="center">
  <img src="macOS/Resources/Icon/AppIcon-dark.png" width="128" alt="NotchHub icon">
</p>

<h1 align="center">NotchHub</h1>

<p align="center">
  Battery, CPU and RAM, the Hijri and Gregorian calendar, prayer times with the Athan, and clipboard history —<br>
  in one panel that opens from the top of your screen. For Mac and Windows.
</p>

## Download

| Computer | Download | Works on |
|---|---|---|
| **Mac** (Apple Silicon and Intel) | [NotchHub-macOS.zip](https://github.com/Hunnuz13/NotchHub/releases/latest/download/NotchHub-macOS.zip) | macOS 13 Ventura or newer |
| **Windows** (most PCs) | [NotchHub-Windows-x64.zip](https://github.com/Hunnuz13/NotchHub/releases/latest/download/NotchHub-Windows-x64.zip) | Windows 10 (version 1809 or newer) and Windows 11 |
| **Windows on ARM** (Snapdragon PCs) | [NotchHub-Windows-arm64.zip](https://github.com/Hunnuz13/NotchHub/releases/latest/download/NotchHub-Windows-arm64.zip) | Windows 10 and 11 on ARM |

Not sure which Windows file you need? Open **Settings › System › About** and look at **System type**: "x64" means the first Windows file, "ARM-based" means the second.

All versions are on the [Releases page](https://github.com/Hunnuz13/NotchHub/releases).

## Install

### Mac

1. Unzip `NotchHub-macOS.zip` and drag **NotchHub** into your **Applications** folder.
2. Open it. Because the app is not notarized by Apple, macOS blocks it the first time:
   - Open **System Settings › Privacy & Security**, scroll down, and click **Open Anyway** next to NotchHub.
   - Or, in Terminal: `xattr -dr com.apple.quarantine /Applications/NotchHub.app`
3. Allow **Location** (for prayer times) and **Notifications** (for prayer reminders) when asked.

NotchHub lives in the menu bar; it has no Dock icon.

### Windows

1. Unzip the file and move **NotchHub.exe** anywhere you like, for example a `NotchHub` folder in Documents.
2. Open it. Because the app is not signed, Windows SmartScreen may warn you: click **More info › Run anyway**.
3. Allow location when Windows asks. On Windows 11, also check that **Settings › Privacy & security › Location › Let desktop apps access your location** is on.

NotchHub lives in the system tray (bottom-right, next to the clock). To have it start with Windows, turn on **Start NotchHub when Windows starts** in its Settings.

## How to use it

- **Open the panel:** move the pointer to the **top-center edge** of the screen (on a MacBook, onto the notch). It closes when the pointer leaves.
- **Keep it open:** choose **Keep Panel Open** from the menu bar icon (Mac) or tray icon (Windows), or click the tray icon.
- **Settings:** in the same menu.

## What's in the panel

**CPU & RAM** — usage and temperature for the processor and memory.

**Battery** — charge, time left or time to full, when it was last charged, charge left out of the full charge, battery health, cycle count and battery temperature.

**Time & Date**
- A live clock and today's date in both calendars: *Saturday, 19 December 2026 · 10 Rajab 1448 AH · السبت ١٠ رجب ١٤٤٨ هـ*.
- A month calendar you can switch between **Milady** (Gregorian) and **Hijri**, with the other calendar's day under each date.
- **‹ ›** change the month; click the month name to jump to any month or year.
- Click any day to see its full date in both calendars, and its prayer times. **↶ Today** brings you back.

**Prayer Times**
- Fajr, Sunrise, Dhuhr, Asr, Maghrib and Isha for your location, with a countdown to the next prayer.
- 14 calculation methods (Umm al-Qura, Egyptian, Muslim World League, ISNA, Karachi and more) and Hanafi or standard Asr.
- For each prayer choose **Athan**, **Notify** or **Off** — in Settings, or by clicking the icon next to its time. Sunrise can notify you that Fajr time has ended.
- An optional reminder 5–30 minutes before each prayer, and one switch to silence everything.

**Clipboard** — everything you copy (text and images), newest first. Click to copy again, pin items to keep them, drop files on the card. Copies that password managers mark as private are skipped.

## The Athan

Choose the **Makkah**, **Madinah** or **Al-Aqsa** Athan in Settings. **The recordings are not included** — add the audio files you want to use (MP3, M4A, AAC or WAV) with **Choose file…** in Settings › Athan Voice. You can also add a separate recording for Fajr for each voice.

Until a recording is added, a short alert sound plays at prayer time instead.

## If you don't allow access

- **Location off:** prayer times use the last place NotchHub knew, or you can choose a city in Settings.
- **Notifications off:** the Athan still plays, and reminders open the panel and show there instead.

## Screen sizes

The panel adjusts to the screen: it scales down to fit smaller screens (13" laptops, small displays) and becomes slightly larger on wide ones (15"–17" laptops and large monitors).

## Good to know

- **Windows temperatures:** Windows shares the CPU and battery temperature only on some PCs, and usually only with apps run as administrator, and never shares the RAM temperature. Anything Windows doesn't share is shown as "—".
- **Mac temperatures:** on Apple Silicon Macs, RAM is built into the chip, so the RAM temperature is read from the chip sensor next to it. Intel Macs may not expose these sensors; anything missing is shown as "—".
- **The Hijri date** follows the Umm al-Qura calendar. If your country's moon sighting differs, adjust it by ±2 days in Settings.

## Privacy

NotchHub has no servers, no accounts and no tracking.

- **Location** is used only to calculate prayer times. It comes from your computer's location services (Apple's on Mac, Microsoft's on Windows); on Mac, the name of your city is looked up through Apple.
- **City search** sends the city name you type to Apple (Mac) or to the free [Open-Meteo](https://open-meteo.com/) geocoding service (Windows).
- **Clipboard history and settings** are stored only on your computer: `~/Library/Application Support/NotchHub` and the app's preferences on Mac, `%APPDATA%\NotchHub` on Windows.

## Build it yourself

```
macOS/      Swift + SwiftUI app        →  ./macOS/build.sh   (needs Xcode or the Command Line Tools)
Windows/    C# + WPF app (.NET 10)     →  dotnet publish Windows/NotchHub.csproj -c Release -r win-x64
```

- **Mac:** `./macOS/build.sh` builds `macOS/build/NotchHub.app`; add `--zip` for a release zip.
- **Windows:** needs the [.NET 10 SDK](https://dotnet.microsoft.com/download). Use `-r win-arm64` for ARM PCs. It can also be built on a Mac or Linux.
- **Releases:** pushing a version tag such as `v1.0.1` makes GitHub build both apps and publish them on the Releases page (see `.github/workflows/release.yml`).
