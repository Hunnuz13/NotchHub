<p align="center">
  <img src="macOS/Resources/Icon/AppIcon-light.png" width="120" alt="NotchHub icon, light mode">
  &nbsp;&nbsp;&nbsp;
  <img src="macOS/Resources/Icon/AppIcon-dark.png" width="120" alt="NotchHub icon, dark mode">
</p>
<p align="center"><sub>Light mode &nbsp;·&nbsp; Dark mode</sub></p>

<h1 align="center">NotchHub</h1>

<p align="center">
  Battery, CPU and RAM, the Hijri and Gregorian calendar, prayer times with the Athan, and clipboard history —<br>
  in one panel that opens from the top of your screen. For Mac and Windows, in English and Arabic.
</p>

<p align="center">
  <a href="#-mac-guide">Mac guide</a> &nbsp;·&nbsp; <a href="#-windows-guide">Windows guide</a> &nbsp;·&nbsp; <a href="#version-history">Version history</a>
</p>

## Download

| Computer | Download | Works on |
|---|---|---|
| **Mac** (Apple Silicon and Intel) | [NotchHub-macOS.zip](https://github.com/Hunnuz13/NotchHub/releases/latest/download/NotchHub-macOS.zip) — or [install with one command](#install), no warning | macOS 13 Ventura or newer |
| **Windows** (most PCs) | [NotchHub-Windows-x64.zip](https://github.com/Hunnuz13/NotchHub/releases/latest/download/NotchHub-Windows-x64.zip) | Windows 10 (version 1809 or newer) and Windows 11 |
| **Windows on ARM** (Snapdragon PCs) | [NotchHub-Windows-arm64.zip](https://github.com/Hunnuz13/NotchHub/releases/latest/download/NotchHub-Windows-arm64.zip) | Windows 10 and 11 on ARM |

Not sure which Windows file you need? Open **Settings › System › About** and look at **System type**: "x64" means the first Windows file, "ARM-based" means the second.

All versions are on the [Releases page](https://github.com/Hunnuz13/NotchHub/releases) — see what changed in each one in the [version history](#version-history).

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
- For each prayer choose **Athan**, **Notify** or **Off**. Sunrise can notify you that Fajr time has ended.
- An optional reminder 5–30 minutes before each prayer, and one switch to silence everything.
- The **Makkah**, **Madinah** or **Al-Aqsa** Athan, built in — see [The Athan recordings](#the-athan-recordings).

**Clipboard** — everything you copy (text and images), newest first. Copies that password managers mark as private are skipped.

**English and العربية** — the whole app (panel, Settings, menus and notifications) is in English or Arabic. Arabic is laid out right to left. Times and numbers use 0–9 digits; the Arabic Hijri line keeps Arabic-Indic digits. By default the app follows your computer's language: Arabic if it is set to Arabic, English for any other language. You can choose another in **Settings › Appearance › Language**.

The panel fits any screen from 13" to 19" and larger: it scales down slightly on small or low-resolution screens (13" laptops, 1280-wide displays) and grows gradually on wider ones — about 110% on 15"–16" laptops and up to 125% on 17"–19" Full HD screens and larger monitors — without ever covering more than about 45% of the screen's height. Its colors follow light or dark mode.

---

## 🍎 Mac guide

### Install

**The easy way (recommended)** — open **Terminal** (in Applications › Utilities), paste this line and press Return:

```
curl -fsSL https://raw.githubusercontent.com/Hunnuz13/NotchHub/main/install.sh | bash
```

It downloads the latest NotchHub into your **Applications** folder and opens it — with no "Apple could not verify" message. Run the same line again any time to update. ([See what it does](install.sh).)

**Or download it yourself:**

1. Download **[NotchHub-macOS.zip](https://github.com/Hunnuz13/NotchHub/releases/latest/download/NotchHub-macOS.zip)**, unzip it, and drag **NotchHub** into your **Applications** folder.
2. Open it. Because the app is not notarized by Apple, macOS blocks a downloaded copy the first time ("NotchHub.app Not Opened"). Click **Done** — not Move to Trash — then:
   - Open **System Settings › Privacy & Security**, scroll down, and click **Open Anyway** next to NotchHub.
   - Or, in Terminal: `xattr -dr com.apple.quarantine /Applications/NotchHub.app`

When NotchHub opens, allow **Location** (for prayer times) and **Notifications** (for prayer reminders).

NotchHub lives in the **menu bar** at the top of the screen; it has no Dock icon.

### Open the panel

- Move the pointer **onto the notch** (on Macs without a notch, to the **top-center edge** of the screen). The panel drops down.
- Move the pointer away and it closes.

### The menu bar icon

| Item | What it does |
|---|---|
| **Stop Athan** | Shown only while the Athan is playing |
| **Settings…** (⌘,) | Opens Settings |
| **Quit NotchHub** (⌘Q) | Closes the app |

While the Athan plays, the menu bar icon turns into a speaker.

### Using the panel

- **Calendar:** click **Milady** or **Hijri** to switch calendars, **‹ ›** to change month, the month name to pick a month or year, and any day to see its date and prayer times. **↶ Today** returns to today.
- **Prayer alerts:** click the small icon next to a prayer's time to switch between 🔊 Athan → 🔔 Notify → 🔕 Off.
- **Clipboard:**
  - Click an item to copy it again.
  - 📌 pins an item so it is never removed; ✕ deletes it.
  - Right-click an item for **Copy**, **Pin**, **Save to Downloads** and **Delete**.
  - Drag an item out into another app, or drop files onto the card to add them.

### Settings

Open with **menu bar icon › Settings…** or **⌘,**.

- **Appearance:** **Language** (Match System, English or العربية); Match System, Light or Dark; °C or °F.
- **Prayer Times:** calculation method, Asr, and **Automatic** location or **Choose a city** (type or paste "City" or "City, Country", in English or Arabic, and click **Find**).
- **Hijri Date:** adjust by ±2 days to match your country's moon sighting.
- **Prayer Alerts:** the main switch, Athan / Notify / Off for each prayer, and "Remind me before".
- **Athan Voice:** Makkah, Madinah or Al-Aqsa, **Listen** to hear it, and volume.
- **Clipboard:** how many items to keep.
- **Updates:** your version and **Check for Updates**. If a newer version is on GitHub, run the [install command](#install) again — or click **Download**, quit NotchHub, unzip it and replace the app in **Applications**.
- **General:** **Open at login** starts NotchHub when you log in.

### If you don't allow access

- **Location off:** prayer times use the last place NotchHub knew, or choose a city in Settings. The panel shows an **Open Location Settings** button.
- **Notifications off:** the Athan still plays, and reminders open the panel and show there instead. Settings shows an **Open Notification Settings** button.

### Good to know

- On Apple Silicon Macs, RAM is built into the chip, so the RAM temperature is read from the chip sensor next to it. Intel Macs may not expose these sensors; anything missing shows "—".
- To use the light app icon instead of the dark one when building it yourself: `ICON=light ./macOS/build.sh`.

### Uninstall

Quit NotchHub from the menu bar icon, delete it from **Applications**, and, to remove your clipboard history too, delete `~/Library/Application Support/NotchHub`.

---

## 🪟 Windows guide

### Install

1. Download the zip for your PC (**[x64](https://github.com/Hunnuz13/NotchHub/releases/latest/download/NotchHub-Windows-x64.zip)** for most PCs, **[ARM64](https://github.com/Hunnuz13/NotchHub/releases/latest/download/NotchHub-Windows-arm64.zip)** for Snapdragon PCs).
2. Unzip it and move **NotchHub.exe** to a folder you'll keep, for example `Documents\NotchHub`. Nothing else needs to be installed.
3. Open it. Because the app is not signed, Windows SmartScreen may warn you: click **More info › Run anyway**.
4. Allow location when Windows asks. On Windows 11, also check that **Settings › Privacy & security › Location › Let desktop apps access your location** is on.

NotchHub lives in the **system tray**, at the bottom-right next to the clock. If you don't see it, click the **˄** arrow there. Its icon is light on a light taskbar and dark on a dark one.

### Open the panel

- Move the pointer to the **top-center edge** of the screen. The panel drops down.
- Or **click the tray icon**.
- Move the pointer away and it closes.

### The tray icon

Left-click opens the panel. Right-click shows:

| Item | What it does |
|---|---|
| **Stop Athan** | Shown only while the Athan is playing |
| **Settings…** | Opens Settings |
| **Quit NotchHub** | Closes the app |

When the Athan plays, the notification also has a **Stop Athan** button.

### Using the panel

- **Calendar:** click **Milady** or **Hijri** to switch calendars, **‹ ›** to change month, the month name to pick a month or year, and any day to see its date and prayer times. **↶ Today** returns to today.
- **Prayer alerts:** click the small icon next to a prayer's time to switch between 🔊 Athan → 🔔 Notify → 🔕 Off.
- **Clipboard:**
  - Click an item to copy it again.
  - 📌 pins an item so it is never removed; ✕ deletes it.
  - Right-click an item for **Copy**, **Pin**, **Save to Downloads** and **Delete**.
  - Drop files onto the card to add them.

### Settings

Open with **right-click on the tray icon › Settings…**.

- **Appearance:** **Language** (Match System, English or العربية); Match Windows, Light or Dark; °C or °F.
- **Prayer Times:** calculation method, Asr, and **Automatic** location or **Choose a city** (type "City" or "City, Country", in English or Arabic, and click **Find**).
- **Hijri Date:** adjust by ±2 days to match your country's moon sighting.
- **Prayer Alerts:** the main switch, Athan / Notify / Off for each prayer, and "Remind me before".
- **Athan Voice:** Makkah, Madinah or Al-Aqsa, **Listen** to hear it, and volume.
- **Clipboard:** how many items to keep.
- **Updates:** your version and **Check for Updates**. If a newer version is on GitHub, click **Download** (the right file for your PC is picked for you), quit NotchHub, unzip it and replace your old **NotchHub.exe**.
- **General:** **Start NotchHub when Windows starts**.

### If you don't allow access

- **Location off:** prayer times use the last place NotchHub knew, or choose a city in Settings. The panel shows an **Open Location Settings** button.
- **Notifications off** (or **Do not disturb** / **Focus** on): the Athan still plays, and reminders open the panel and show there instead. Settings shows an **Open Notification Settings** button.

### Good to know

- Windows shares the CPU and battery temperature only on some PCs, usually only with apps run as administrator, and never shares the RAM temperature. Anything Windows doesn't share shows "—"; hover over it to see why.
- Battery capacity is shown in watt-hours (Wh), as Windows reports it.
- On desktop PCs without a battery, the Battery card says so.

### Uninstall

Turn off **Start NotchHub when Windows starts** in Settings, quit from the tray icon, delete **NotchHub.exe**, and, to remove your settings and clipboard history too, delete the `%APPDATA%\NotchHub` folder and `%LOCALAPPDATA%\NotchHub` (the Athan copies).

---

## The Athan recordings

The three Athan voices are built into NotchHub — there is nothing to download or choose. Pick one in **Settings › Athan Voice** and click **Listen** to hear it.

| Voice | Muezzin |
|---|---|
| **Makkah** — المسجد الحرام | Sheikh Ali Ahmed Mulla, plus a separate Fajr Athan (with "الصلاة خير من النوم") |
| **Madinah** — المسجد النبوي | Sheikh Abdulrahman Khashoggi |
| **Al-Aqsa** — المسجد الأقصى | Sheikh Naji Qazzaz |

The recordings come from the [Azaan of World Mosques](https://archive.org/details/azaan-of-world-mosques-english) collection on the Internet Archive, which is marked as public domain. They were trimmed, set to the same loudness and saved as AAC (`macOS/Resources/Adhan`, `Windows/Assets/Adhan`).

## Version history

All versions are on the [Releases page](https://github.com/Hunnuz13/NotchHub/releases). From 1.2.0 on, **Settings › Updates › Check for Updates** tells you when a new one is out.

### 1.2.0 — 19 December 2026
- **The Athan is built in.** The Makkah (Sheikh Ali Ahmed Mulla), Madinah (Sheikh Abdulrahman Khashoggi) and Al-Aqsa (Sheikh Naji Qazzaz) recordings come with the app, plus a separate Makkah Fajr Athan. Settings has a **Listen** button instead of choosing files.
- **City search works.** On Mac you can paste a city name (⌘V) and the search box is full width. On Windows, Arabic city names, the Arabic comma ("القاهرة، مصر") and the main city of a name (Mecca in Saudi Arabia, not the town in the USA) now work.
- **13" to 19" screens.** The panel grows gradually with the screen: about 110% on 15"–16" laptops, up to 125% on 17"–19" Full HD screens, and never more than about 45% of the screen's height.
- **Check for Updates** in **Settings › Updates**, in English and Arabic.

### 1.1.0 — 19 December 2026
- **English and العربية** on Mac and Windows: **Settings › Appearance › Language** — Match System, English or العربية. Match System uses Arabic when your computer is in Arabic, and English for any other language.
- In Arabic, everything is laid out right to left with 0–9 digits, and the menus, notifications and city names follow the language.

### 1.0.2 — 19 December 2026
- Removed the **Keep Panel Open** option on Mac and Windows.

### 1.0.1 — 19 December 2026
- Windows gets the light app icon too: the tray icon and windows follow light or dark mode.
- This page shows both icons and has separate Mac and Windows guides.

### 1.0.0 — 19 December 2026
The first release, for Mac and for Windows 10 and 11:
- **CPU & RAM:** usage and temperature.
- **Battery:** time left, last charged, charge left out of the full charge, health, cycle count and temperature.
- **Time & Date:** a clock and a month calendar you can switch between Milady and Hijri; click any day to see it and its prayer times, with a button back to today.
- **Prayer Times:** 14 calculation methods, and Athan, Notify or Off for each prayer (including Sunrise), with reminders before each prayer.
- **Clipboard** history with pinning.
- Works when location or notifications are not allowed, and fits screens from 13" to 17".

## Privacy

NotchHub has no servers, no accounts and no tracking.

- **Location** is used only to calculate prayer times. It comes from your computer's location services (Apple's on Mac, Microsoft's on Windows); on Mac, the name of your city is looked up through Apple.
- **City search** sends the city name you type to Apple (Mac) or to the free [Open-Meteo](https://open-meteo.com/) geocoding service (Windows).
- **Check for Updates** asks GitHub for the latest release only when you click it; nothing about you is sent.
- **Clipboard history and settings** are stored only on your computer: `~/Library/Application Support/NotchHub` and the app's preferences on Mac, `%APPDATA%\NotchHub` on Windows.

The Hijri date follows the Umm al-Qura calendar.

## Build it yourself

```
macOS/      Swift + SwiftUI app        →  ./macOS/build.sh   (needs Xcode or the Command Line Tools)
Windows/    C# + WPF app (.NET 10)     →  dotnet publish Windows/NotchHub.csproj -c Release -r win-x64
```

- **Mac:** `./macOS/build.sh` builds `macOS/build/NotchHub.app`; add `--zip` for a release zip.
- **Windows:** needs the [.NET 10 SDK](https://dotnet.microsoft.com/download). Use `-r win-arm64` for ARM PCs. It can also be built on a Mac or Linux.
- **Releases:** pushing a version tag such as `v1.0.1` makes GitHub build both apps and publish them on the Releases page (see `.github/workflows/release.yml`).
