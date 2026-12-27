<p align="center">
  <img src="macOS/Resources/Icon/AppIcon-light.png" width="120" alt="NotchHub icon, light mode">
  &nbsp;&nbsp;&nbsp;
  <img src="macOS/Resources/Icon/AppIcon-dark.png" width="120" alt="NotchHub icon, dark mode">
</p>
<p align="center"><sub>Light mode &nbsp;·&nbsp; Dark mode</sub></p>

<h1 align="center">NotchHub</h1>

<p align="center">
  Battery, CPU and RAM, the Hijri and Gregorian calendar, prayer times with the Athan and a Salah tracker,<br>
  Play/Pause for whatever is playing, and clipboard history —<br>
  in one panel that opens from the top of your screen. For Mac and Windows, in English and Arabic.
</p>

<p align="center">
  <a href="#-mac-guide">Mac guide</a> &nbsp;·&nbsp; <a href="#-windows-guide">Windows guide</a> &nbsp;·&nbsp; <a href="#version-history">Version history</a>
</p>

## Screenshots

<sub>Shown with sample data.</sub>

**Mac**

![NotchHub on Mac, light mode](docs/screenshots/mac-light.png)
![NotchHub on Mac, dark mode in Arabic](docs/screenshots/mac-dark-arabic.png)

**Windows**

![NotchHub on Windows, light mode](docs/screenshots/windows-light.png)
![NotchHub on Windows, dark mode in Arabic](docs/screenshots/windows-dark-arabic.png)

## Download

| Computer | Download | Works on |
|---|---|---|
| **Mac** (Apple Silicon and Intel) | **[NotchHub-macOS.dmg](https://github.com/Hunnuz13/NotchHub/releases/latest/download/NotchHub-macOS.dmg)** | macOS 13 Ventura or newer |
| **Windows** (most PCs) | **[NotchHub-Setup-x64.exe](https://github.com/Hunnuz13/NotchHub/releases/latest/download/NotchHub-Setup-x64.exe)** | Windows 10 (version 1809 or newer) and Windows 11 |
| **Windows on ARM** (Snapdragon PCs) | **[NotchHub-Setup-arm64.exe](https://github.com/Hunnuz13/NotchHub/releases/latest/download/NotchHub-Setup-arm64.exe)** | Windows 10 and 11 on ARM |

Install it like any other app — no Terminal or code needed. Not sure which Windows file you need? Open **Settings › System › About** and look at **System type**: "x64" means the first Windows file, "ARM-based" means the second.

All versions are on the [Releases page](https://github.com/Hunnuz13/NotchHub/releases) — see what changed in each one in the [version history](#version-history).

## What's in the panel

**System** — CPU, RAM and Battery in one card, as three rings side by side:
- **CPU:** usage, the processor's name, the number of cores, the temperature and whether it is running normally or hot.
- **RAM:** usage, how much is used out of the total, how much is free, and the temperature.
- **Battery:** charge, charging or on battery, and the time left or time to full.
- Below them, the battery details: when it was last charged, charge left out of the full charge, health, cycle count, battery temperature, and how much was used since it was unplugged.

**Time & Date**
- A live clock and today's date in both calendars: *Saturday, 19 December 2026 · 10 Rajab 1448 AH · السبت ١٠ رجب ١٤٤٨ هـ*.
- A month calendar you can switch between **Milady** (Gregorian) and **Hijri**, with the other calendar's day under each date.
- **‹ ›** change the month; click the month name to jump to any month or year.
- Click any day to see its full date in both calendars, and its prayer times. **↶ Today** brings you back.
- A small dot on each day shows your Salah: **green** when you ticked all five prayers, **orange** when you ticked some.

**Prayer Times**
- Fajr, Sunrise, Dhuhr, Asr, Maghrib and Isha for your location, with a countdown to the next prayer.
- 14 calculation methods (Umm al-Qura, Egyptian, Muslim World League, ISNA, Karachi and more) and Hanafi or standard Asr.
- For each prayer choose **Athan**, **Notify** or **Off**. Sunrise can notify you that Fajr time has ended.
- An optional reminder 5–30 minutes before each prayer, and one switch to silence everything.
- The **Makkah**, **Madinah** or **Al-Aqsa** Athan, built in — see [The Athan recordings](#the-athan-recordings).
- **Salah tracker:** tick the circle next to each prayer once you have prayed it. Each of the five prayers is 20%, and the card shows how far you are that day — *Prayed 3 of 5 · 60%*. Click a past day in the calendar to see (or fix) its progress. A prayer can be ticked once its time has come; Sunrise is not counted.

**Now Playing** — whatever is playing on your computer: a video in the browser (YouTube and others), Anghami, Spotify, Apple Music, WhatsApp voice notes and other apps.
- **Browsers** (Chrome, Edge, Firefox, Safari, Brave, Opera, Vivaldi, Arc…) get a **Play / Pause** button (no next or previous) and a timeline like a video player's: drag it or click anywhere on it to jump; it shows the time played and the total length (**Live** for live streams).
- **Other apps** (Anghami, Spotify, Apple Music, WhatsApp…) are listed with what they play when they share it, **Playing** or **Paused**, and an **Open** button that brings the app forward — play and pause them in the app itself.
- **Several things at once:** the card lists them all. A browser goes on top (big, with the timeline); up to two more show as small rows below, then "+N more". On Windows, every browser tab that Windows' media controls show gets its own row; on Mac a browser is one row (the tab that played last).
- No permission is needed.

**Clipboard** — everything you copy (text and images), newest first. Copies that password managers mark as private are skipped.

**English and العربية** — the whole app (panel, Settings, menus and notifications) is in English or Arabic. Arabic is laid out right to left. Times and numbers use 0–9 digits; the Arabic Hijri line keeps Arabic-Indic digits. By default the app follows your computer's language: Arabic if it is set to Arabic, English for any other language. You can choose another in **Settings › Appearance › Language**.

The panel fits any screen from 13" to 19" and larger: it shows at full size on 13" laptops, scales down slightly on low-resolution screens (for example 1280-wide displays) and grows gradually on wider ones — about 110% on 15"–16" laptops and up to 125% on 17"–19" Full HD screens and larger monitors — without ever covering more than about 45% of the screen's height. Its colors follow light or dark mode.

---

## 🍎 Mac guide

### Install

1. Download **[NotchHub-macOS.dmg](https://github.com/Hunnuz13/NotchHub/releases/latest/download/NotchHub-macOS.dmg)** and open it.
2. Drag **NotchHub** onto the **Applications** folder in the window that opens.
3. Open NotchHub from **Applications** (or Launchpad).
4. **The first time only**, macOS says *"NotchHub.app" Not Opened*, because the app is not registered with Apple (that costs $99 a year). Click **Done** — not Move to Trash — then open **System Settings › Privacy & Security**, scroll down, click **Open Anyway** next to NotchHub, and confirm. From then on it opens normally.

When NotchHub opens, allow **Location** (for prayer times) and **Notifications** (for prayer reminders).

NotchHub lives in the **menu bar** at the top of the screen; it has no Dock icon.

### Open the panel

- Move the pointer **onto the notch**. The panel drops down.
- Displays without a notch (Macs without one, and external displays) show a **small black notch** at the top center, a sixth of the display's width. On a 24" display it runs from inch 10 to inch 14. Move the pointer onto it.
- Move the pointer away and it closes.
- **More than one display?** Each display has its own notch. The panel opens on the display the pointer is on, and closes as soon as you move to another display.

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
- **Salah tracker:** click the circle at the end of a prayer's row when you have prayed it (click again to undo). Click a past day in the calendar to see or change that day.
- **Now Playing:** for a browser video or song, click **▶ / ❚❚** to play or pause and drag the timeline to jump. Other apps (Anghami, Spotify, Music, WhatsApp…) are listed with an **Open** button.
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
- **Updates:** your version and **Check for Updates**. If a newer version is on GitHub, NotchHub downloads it right there, showing how much is done and the time left, puts it in place of the old one and opens again. You can **Cancel** while it downloads. If NotchHub can't replace itself (for example when it runs from the DMG instead of Applications), it says so and **Open GitHub** gets you the DMG.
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

1. Download the installer for your PC: **[NotchHub-Setup-x64.exe](https://github.com/Hunnuz13/NotchHub/releases/latest/download/NotchHub-Setup-x64.exe)** for most PCs, **[NotchHub-Setup-arm64.exe](https://github.com/Hunnuz13/NotchHub/releases/latest/download/NotchHub-Setup-arm64.exe)** for Snapdragon PCs.
2. Open it. **The first time only**, Windows SmartScreen may say *"Windows protected your PC"*, because the app is not signed with a paid certificate: click **More info › Run anyway**.
3. Click through the installer — in English or Arabic, no administrator password needed. You can choose to start NotchHub with Windows and add a desktop shortcut. NotchHub opens when it finishes, and it is in the **Start menu**.
4. Allow location when Windows asks. On Windows 11, also check that **Settings › Privacy & security › Location › Let desktop apps access your location** is on.

NotchHub lives in the **system tray**, at the bottom-right next to the clock. If you don't see it, click the **˄** arrow there. Its icon is light on a light taskbar and dark on a dark one.

### Open the panel

- Move the pointer onto the **small black notch** at the top center of the screen. The panel drops down. The notch is a sixth of the screen's width: on a 24" screen it runs from inch 10 to inch 14. Clicks go through it, and it hides while a video or game fills the screen.
- Or **click the tray icon**.
- Move the pointer away and it closes.
- **More than one screen?** Each screen has its own notch. The panel opens on the screen the pointer is on, sized for that screen, and closes as soon as you move to another screen.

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
- **Salah tracker:** click the circle at the end of a prayer's row when you have prayed it (click again to undo). Click a past day in the calendar to see or change that day.
- **Now Playing:** for a browser video or song (Chrome, Edge, Firefox…; one row per tab), click **▶ / ❚❚** to play or pause and drag the timeline to jump. Other apps (Anghami, Spotify, WhatsApp…) are listed with an **Open** button.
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
- **Updates:** your version and **Check for Updates**. If a newer version is on GitHub, NotchHub downloads it right there (the right one for your PC), showing how much is done and the time left, installs it without any setup windows and opens again. Your startup and shortcut choices are kept. You can **Cancel** while it downloads.
- **General:** **Start NotchHub when Windows starts**.

### If you don't allow access

- **Location off:** prayer times use the last place NotchHub knew, or choose a city in Settings. The panel shows an **Open Location Settings** button.
- **Notifications off** (or **Do not disturb** / **Focus** on): the Athan still plays, and reminders open the panel and show there instead. Settings shows an **Open Notification Settings** button.

### Good to know

- Windows shares the CPU and battery temperature only on some PCs, usually only with apps run as administrator, and never shares the RAM temperature. Anything Windows doesn't share shows "—"; hover over it to see why.
- Battery capacity is shown in watt-hours (Wh), as Windows reports it.
- On desktop PCs without a battery, the System card shows CPU and RAM only and says there is no battery.

### Uninstall

Open **Settings › Apps › Installed apps**, find **NotchHub**, and click **Uninstall**. To remove your settings and clipboard history too, delete the `%APPDATA%\NotchHub` folder. (If you used the old zip version, just delete **NotchHub.exe**.)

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

### 1.4.5 — 27 December 2026
**Fixed: Play / Pause for Firefox on Windows**
- **Before:** a video playing or paused in **Firefox** showed in Now Playing under a code such as "308046B0AF4A39CB", with only an **Open** button: no Play / Pause and no timeline. Windows names Firefox's player with that code instead of "Firefox", so NotchHub did not see that it was a browser. Firefox could also show twice.
- **Now:** Firefox shows as **Firefox**, with **Play / Pause** and the timeline, like Chrome and Edge, and like on the Mac. Browsers built from Firefox (LibreWolf, Waterfox, Zen) are recognised too.

<details>
<summary><b>بالعربية</b></summary>
<div dir="rtl">

**إصلاح: التشغيل / الإيقاف المؤقت في فايرفوكس على ويندوز**
- **من قبل:** الفيديو الذي يعمل أو المتوقف مؤقتًا في **فايرفوكس** كان يظهر في «يعمل الآن» برمز مثل «308046B0AF4A39CB»، مع زر **فتح** فقط: بلا تشغيل / إيقاف مؤقت وبلا شريط زمني. ويندوز يسمّي مشغّل فايرفوكس بهذا الرمز بدلًا من «Firefox»، فلم يعرف NotchHub أنه متصفح. وكان فايرفوكس يظهر أحيانًا مرتين.
- **الآن:** يظهر فايرفوكس باسم **Firefox**، مع **التشغيل / الإيقاف المؤقت** والشريط الزمني، مثل كروم وإيدج، ومثل الماك. والمتصفحات المبنية على فايرفوكس (LibreWolf وWaterfox وZen) تُعرف أيضًا.

</div>
</details>

### 1.4.4 — 26 December 2026
**Changed: Play / Pause for browsers only** (Mac and Windows)
- **Browsers** (Chrome, Edge, Firefox, Safari, Brave, Opera, Vivaldi, Arc…) keep **Play / Pause** and the timeline, and go on top of the card.
- **Other apps** (Anghami, Spotify, Apple Music, WhatsApp…) are still listed — with what they play when they share it, **Playing** or **Paused** — and an **Open** button instead of Play / Pause.
- **Fixed:** pressing ⏯ for one app could play or pause another app or the browser. NotchHub no longer presses the keyboard's ⏯ key for apps.
- **Fixed:** the Mac kept asking for the **Accessibility** permission. It is no longer needed.

**Fixed: the icon follows light and dark mode** (Mac and Windows)
- **Mac:** the app icon in Finder, the Dock and Launchpad is the light one in light mode and the dark one in dark mode (macOS 26 Tahoe and newer; older macOS shows the light icon).
- **Windows:** the tray icon, the Start menu, desktop and taskbar shortcuts, and notifications switch with Windows' light or dark mode — even when NotchHub's own Appearance is set differently.
- **Fixed on Windows in Arabic:** English text and numbers (links, the processor's name, "41.8 / 55.0 Wh", "GMT+3") were shown back to front.

**New: screenshots** of the Mac and Windows apps at the top of this page.

<details>
<summary><b>بالعربية</b></summary>
<div dir="rtl">

**تغيير: التشغيل / الإيقاف المؤقت للمتصفحات فقط** (ماك وويندوز)
- **المتصفحات** (كروم، إيدج، فايرفوكس، سفاري، بريف، أوبرا، فيفالدي، Arc…) تحتفظ بزر **التشغيل / الإيقاف المؤقت** والشريط الزمني، وتظهر في أعلى البطاقة.
- **التطبيقات الأخرى** (أنغامي، سبوتيفاي، Apple Music، واتساب…) ما زالت تظهر في القائمة — مع ما تشغّله إن كانت تشاركه، و**يعمل الآن** أو **متوقف مؤقتًا** — مع زر **فتح** بدلًا من التشغيل / الإيقاف المؤقت.
- **إصلاح:** الضغط على ⏯ لتطبيق ما كان أحيانًا يشغّل أو يوقف تطبيقًا آخر أو المتصفح. لم يعد NotchHub يضغط زر ⏯ في لوحة المفاتيح نيابةً عن التطبيقات.
- **إصلاح:** كان الماك يطلب إذن **تسهيلات الاستخدام** مرة بعد مرة. لم يعد مطلوبًا.

**إصلاح: الأيقونة تتبع الوضع الفاتح والداكن** (ماك وويندوز)
- **الماك:** أيقونة التطبيق في Finder والـ Dock و Launchpad فاتحة في الوضع الفاتح وداكنة في الوضع الداكن (macOS 26 Tahoe وما بعده؛ الإصدارات الأقدم تعرض الأيقونة الفاتحة).
- **ويندوز:** أيقونة شريط المهام بجانب الساعة، واختصارات قائمة ابدأ وسطح المكتب وشريط المهام، والإشعارات تتغيّر مع الوضع الفاتح أو الداكن في ويندوز — حتى لو كان مظهر NotchHub نفسه مختلفًا.
- **إصلاح في ويندوز بالعربية:** النصوص والأرقام الإنجليزية (الروابط، واسم المعالج، و«41.8 / 55.0 Wh»، و«GMT+3») كانت تظهر معكوسة.

**جديد: صور** لتطبيقي الماك وويندوز في أعلى هذه الصفحة.

</div>
</details>

### 1.4.3 — 25 December 2026
**Fixed: Play / Pause when several things play** (Mac and Windows)
- **Before:** with a YouTube video paused and Anghami or WhatsApp playing, the card kept showing YouTube, and its button only played or paused YouTube.
- **Now:** the card lists **everything that plays or was just paused**, each with **its own Play / Pause button**. Whatever is playing goes on top with the timeline; up to two more show below, then "+N more".
- **Browser tabs:** on Windows, each tab that Windows' media controls show gets its own row. On Mac a browser is one row — the tab that played last.
- **Apps that don't share what they play** (Anghami on Mac, WhatsApp voice notes): their button presses the ⏯ key for them. If the key reaches another player by mistake, NotchHub puts it back; if the app doesn't react to ⏯, it gets an **Open** button instead.
- **Windows gets this too:** apps that only make sound now show on Windows as well (they were Mac only in 1.4.2).

<details>
<summary><b>بالعربية</b></summary>
<div dir="rtl">

**إصلاح: التشغيل / الإيقاف المؤقت عند تشغيل أكثر من شيء** (ماك وويندوز)
- **من قبل:** إذا أوقفت فيديو يوتيوب مؤقتًا ثم شغّلت أنغامي أو واتساب، كانت البطاقة تبقى على يوتيوب، وزرها يشغّل أو يوقف يوتيوب فقط.
- **الآن:** تعرض البطاقة **كل ما يعمل أو أُوقف للتو**، ولكلٍّ منها **زر تشغيل / إيقاف مؤقت خاص به**. ما يعمل الآن يظهر في الأعلى مع الشريط الزمني، وحتى اثنين آخرين تحته، ثم «+N أخرى».
- **تبويبات المتصفح:** على ويندوز، لكل تبويب يظهر في عناصر التحكم بالوسائط في ويندوز صفّ خاص به. على الماك يظهر المتصفح صفًّا واحدًا — آخر تبويب شغّل شيئًا.
- **التطبيقات التي لا تشارك ما تشغّله** (أنغامي على الماك، والرسائل الصوتية في واتساب): زرها يضغط زر ⏯ نيابةً عنك. إذا وصل الزر إلى مشغّل آخر بالخطأ، يعيده NotchHub كما كان؛ وإذا لم يستجب التطبيق لزر ⏯، يظهر له زر **فتح** بدلًا منه.
- **وصلت إلى ويندوز أيضًا:** التطبيقات التي تشغّل صوتًا فقط تظهر الآن على ويندوز كذلك (كانت على الماك فقط في 1.4.2).

</div>
</details>

### 1.4.2 — 25 December 2026
**Improved: Now Playing on Mac**
- **The Anghami app shows up.** It doesn't tell macOS which song it plays, so before the card stayed empty. Now it shows **Anghami · Playing sound** with an **Open Anghami** button — and the same for any other app that plays sound without sharing it.
- **⏯ for those apps:** the Play/Pause button presses your keyboard's ⏯ key for the app. It needs the **Accessibility** permission for NotchHub (and for Anghami); the card shows how to allow it.

<details>
<summary><b>بالعربية</b></summary>
<div dir="rtl">

**تحسين: «قيد التشغيل» على الماك**
- **تطبيق أنغامي يظهر الآن.** لا يخبر أنغامي نظام macOS باسم الأغنية، لذلك كانت البطاقة فارغة من قبل. الآن تعرض **أنغامي · يتم تشغيل صوت** مع زر **فتح أنغامي** — وكذلك أي تطبيق آخر يشغّل صوتًا دون مشاركته.
- **⏯ لهذه التطبيقات:** زر التشغيل / الإيقاف المؤقت يضغط زر ⏯ في لوحة المفاتيح نيابةً عنك. يحتاج إلى إذن **تسهيلات الاستخدام** لـ NotchHub (ولأنغامي)، وتوضّح البطاقة كيفية السماح به.

</div>
</details>

### 1.4.1 — 25 December 2026
**Improved**
- **CPU, RAM and Battery in one card.** The new **System** card shows three rings side by side — CPU, RAM and Battery — with the battery details as tiles below.
- **More about CPU and RAM:** the processor's name, its number of cores, temperature and state; RAM used out of the total, free memory and temperature.
- **The panel is narrower again,** so it fits 13" laptops at full size.

**Bug fix**
- **Now Playing shows sound without a title** — a sound file played in the browser, many web players, voice notes — as "Untitled", with Play / Pause and the timeline. Before, only media with a title appeared.

<details>
<summary><b>بالعربية</b></summary>
<div dir="rtl">

**تحسينات**
- **المعالج والذاكرة والبطارية في بطاقة واحدة.** بطاقة **النظام** الجديدة تعرض ثلاث حلقات جنبًا إلى جنب — المعالج والذاكرة والبطارية — وتفاصيل البطارية في مربعات أسفلها.
- **تفاصيل أكثر عن المعالج والذاكرة:** اسم المعالج وعدد الأنوية والحرارة والحالة؛ والذاكرة المستخدمة من الإجمالي والمتاحة والحرارة.
- **اللوحة أضيق من جديد،** فتظهر بحجمها الكامل على شاشات 13 بوصة.

**إصلاح**
- **«قيد التشغيل» يعرض الصوت الذي ليس له عنوان** — ملف صوتي في المتصفح، وكثير من مشغلات الويب، والرسائل الصوتية — باسم «بدون عنوان»، مع زر التشغيل / الإيقاف المؤقت والشريط الزمني. من قبل، كان يظهر فقط ما له عنوان.

</div>
</details>

### 1.4.0 — 25 December 2026
**New: Now Playing**
- **Play / Pause whatever is playing.** A new **Now Playing** card shows the video or song playing on your computer — in the browser (YouTube and others), Anghami, Spotify, Apple Music and more — with its title, the artist or channel, and the app.
- **A timeline like YouTube's.** Drag it or click anywhere on it to jump; it shows the time played and the total length, or **Live** for live streams.
- Just Play / Pause — no next or previous.

**Improved: Prayer Times — Salah tracker**
- **Tick each prayer you have prayed.** A circle at the end of each prayer's row (Fajr, Dhuhr, Asr, Maghrib, Isha); it can be ticked once the prayer's time has come.
- **See your progress.** Each prayer is 20%: *Prayed 3 of 5 · 60%*, with a bar that turns green at 100%.
- **Past days too.** Click a day in the calendar to see its progress, or fix it. Each day in the calendar gets a dot: green for all five, orange for some.

Mac and Windows, in English and Arabic. The panel is a little wider to fit the new card.

<details>
<summary><b>بالعربية</b></summary>
<div dir="rtl">

**جديد: قيد التشغيل**
- **تشغيل / إيقاف مؤقت لأي شيء يعمل.** بطاقة جديدة «قيد التشغيل» تعرض الفيديو أو الأغنية التي تعمل على جهازك — في المتصفح (يوتيوب وغيره) أو أنغامي أو سبوتيفاي أو Apple Music وغيرها — مع العنوان واسم الفنان أو القناة والتطبيق.
- **شريط زمني مثل يوتيوب.** اسحبه أو انقر على أي مكان فيه للانتقال؛ يعرض الوقت المنقضي والمدة الكاملة، أو «مباشر» للبث المباشر.
- زر تشغيل / إيقاف مؤقت فقط، بدون التالي أو السابق.

**تحسين: مواقيت الصلاة — متابعة الصلاة**
- **حدّد كل صلاة صلّيتها.** دائرة في نهاية صف كل صلاة (الفجر، الظهر، العصر، المغرب، العشاء)، ويمكن تحديدها عند دخول وقتها.
- **تابع تقدّمك.** كل صلاة 20%: «صلّيت 3 من 5 · 60%»، مع شريط يصبح أخضر عند 100%.
- **الأيام السابقة أيضًا.** انقر على يوم في التقويم لترى تقدّمه أو تصحّحه. ولكل يوم في التقويم نقطة: خضراء للصلوات الخمس، وبرتقالية لبعضها.

على الماك وويندوز، بالعربية والإنجليزية. اللوحة أعرض قليلًا لتتسع للبطاقة الجديدة.

</div>
</details>

### 1.3.0 — 21 December 2026
**New**
- **You can see where the panel opens.** Every screen without a notch of its own (Windows PCs, external displays, Macs without a notch) shows a small black notch at the top center. It is a sixth of the screen's width: on a 24" screen it runs from inch 10 to inch 14, on any size of screen. Move the pointer onto it to open the panel. Clicks go through it; on Windows it hides while a video or game fills the screen.
- **Updates install themselves.** **Check for Updates** now downloads the new version inside Settings, with a progress bar, how many MB are done and the time left, then installs it and opens NotchHub again. No browser, no setup windows, nothing to drag. You can **Cancel** while it downloads.

**Bug fixes and improvements**
- The download is checked against GitHub's checksum before anything is installed.
- Windows: an update keeps your "Start NotchHub when Windows starts" and desktop shortcut choices, and its tray icon no longer stays behind.
- The panel opens across the whole notch, which is wider on big screens.

Updating from 1.2.2 or older still works the old way, once: download the new version and install it. From 1.3.0 on, updates install themselves.

### 1.2.2 — 20 December 2026
**Bug fixes — more than one screen**
- **The panel no longer stays open on the other screen.** With two screens (for example one above the other), the panel on the first screen stayed open while you worked on the second. Now it closes as soon as the pointer moves to another screen.
- **Every screen can open the panel.** Move the pointer to the top-center edge of any screen (or onto the notch) and the panel opens there, sized for that screen, even when the screens use different scaling (for example 125% and 100%).
- **Reminders follow you.** A prayer reminder, or a click on the tray icon, opens the panel on the screen the pointer is on.
- Works the same with one screen, and when a screen is plugged in, unplugged or moved while NotchHub is running.

### 1.2.1 — 19 December 2026
- **Install like any other app.** Mac: a **NotchHub-macOS.dmg** — open it and drag NotchHub to Applications. Windows: a **NotchHub-Setup** installer (English or Arabic) that adds NotchHub to the Start menu, can start it with Windows, and adds an uninstaller in Settings › Apps. No administrator password needed.
- **Check for Updates** downloads the DMG or the installer for your PC.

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
- **Check for Updates** asks GitHub for the latest release only when you click it, and downloads it from GitHub if it is newer; nothing about you is sent.
- **Now Playing** is read from your computer and stays on it; nothing about what you play is sent anywhere. It needs no permission.
- **Salah tracker, clipboard history and settings** are stored only on your computer: `~/Library/Application Support/NotchHub` and the app's preferences on Mac, `%APPDATA%\NotchHub` on Windows (the Salah ticks in `salah.json`).

The Hijri date follows the Umm al-Qura calendar.

## Open-source parts

On Mac, Now Playing uses the [MediaRemote Adapter](https://github.com/ungive/mediaremote-adapter) by Jonas van den Berg and contributors (BSD 3-Clause License, in `macOS/ThirdParty/mediaremote-adapter`). Since macOS 15.4, Apple lets only its own programs read what is playing; the adapter does it through the system's own Perl. A future macOS update could stop it from working until NotchHub is updated — the card then says Now Playing isn't available.

## Build it yourself

```
macOS/      Swift + SwiftUI app        →  ./macOS/build.sh   (needs Xcode or the Command Line Tools)
Windows/    C# + WPF app (.NET 10)     →  dotnet publish Windows/NotchHub.csproj -c Release -r win-x64
```

- **Mac:** `./macOS/build.sh` builds `macOS/build/NotchHub.app`; add `--dmg` for the DMG (and `--zip` for a zip).
- **Windows:** needs the [.NET 10 SDK](https://dotnet.microsoft.com/download). Use `-r win-arm64` for ARM PCs. It can also be built on a Mac or Linux. The installer is made with [Inno Setup](https://jrsoftware.org/isinfo.php) from `Windows/installer/NotchHub.iss` (on Windows).
- **Releases:** pushing a version tag such as `v1.0.1` makes GitHub build both apps and publish them on the Releases page (see `.github/workflows/release.yml`).
