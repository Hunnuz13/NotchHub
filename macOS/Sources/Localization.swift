import SwiftUI

/// The language the app shows. "System" follows macOS: Arabic when Arabic is the
/// first preferred language, English for every other language.
enum AppLanguage: String, CaseIterable, Identifiable {
    case system, english, arabic
    var id: String { rawValue }
    var title: String {
        switch self {
        case .system: return L("Match System")
        case .english: return "English"
        case .arabic: return "العربية"
        }
    }
}

enum Lang {
    /// Arabic is the system's first preferred language
    static let systemIsArabic: Bool = {
        guard let first = Locale.preferredLanguages.first else { return false }
        return first.lowercased().hasPrefix("ar")
    }()

    static func isArabic(_ l: AppLanguage) -> Bool {
        switch l {
        case .system: return systemIsArabic
        case .english: return false
        case .arabic: return true
        }
    }

    /// Testing aid: draw in this language whatever the setting says
    static var testArabic: Bool?

    static var isArabic: Bool { testArabic ?? isArabic(AppSettings.shared.language) }

    /// Arabic text with Western digits (0–9) for times and numbers; English keeps the user's region.
    static var locale: Locale {
        if isArabic { return Locale(identifier: "ar_EG@numbers=latn") }
        let region = Locale.current.region?.identifier ?? "US"
        return Locale(identifier: "en_\(region)")
    }

    static var layoutDirection: LayoutDirection { isArabic ? .rightToLeft : .leftToRight }

    /// The user's calendar (first weekday kept) with month and weekday names in the app language.
    static var calendar: Calendar {
        var c = Calendar.current
        let first = c.firstWeekday
        c.locale = locale
        c.firstWeekday = first
        return c
    }

    /// Segmented controls do not flip for right-to-left, so their options are reversed in Arabic.
    static func ordered<T>(_ items: [T]) -> [T] { isArabic ? items.reversed() : items }

    /// Letter spacing breaks the joined letters of Arabic, so it is only used for English.
    static func tracking(_ v: CGFloat) -> CGFloat { isArabic ? 0 : v }

    /// "1h 5m" / "1 س 5 د"
    static func hm(_ h: Int, _ m: Int) -> String {
        isArabic ? "\(h) س \(m) د" : "\(h)h \(m)m"
    }
    static func minutes(_ m: Int) -> String { isArabic ? "\(m) د" : "\(m)m" }
    static func seconds(_ s: Int) -> String { isArabic ? "\(s) ث" : "\(s)s" }

    /// "3 days" in Arabic, with the right plural form
    static func arabicDays(_ n: Int) -> String {
        switch n {
        case 1: return "يوم واحد"
        case 2: return "يومين"
        case 3...10: return "\(n) أيام"
        default: return "\(n) يومًا"
        }
    }

    static func arabicMinutes(_ n: Int) -> String {
        switch n {
        case 1: return "دقيقة واحدة"
        case 2: return "دقيقتين"
        case 3...10: return "\(n) دقائق"
        default: return "\(n) دقيقة"
        }
    }
}

/// The text in the app language. `s` is the English text, which is also the lookup key;
/// "{0}", "{1}"… are replaced by `args`.
func L(_ s: String, _ args: Any...) -> String {
    var out = Lang.isArabic ? (arabicStrings[s] ?? s) : s
    for (i, a) in args.enumerated() {
        out = out.replacingOccurrences(of: "{\(i)}", with: "\(a)")
    }
    return out
}

private let arabicStrings: [String: String] = [
    // Cards
    "Battery": "البطارية",
    "CPU & RAM": "المعالج والذاكرة",
    "Time & Date": "الوقت والتاريخ",
    "Prayer Times": "مواقيت الصلاة",
    "Clipboard": "الحافظة",

    // Battery
    "This Mac has no battery.": "لا توجد بطارية في هذا الجهاز.",
    "Time to full": "حتى الامتلاء",
    "Time left": "الوقت المتبقي",
    "Last charged": "آخر شحن",
    "Since full charge": "منذ الشحن الكامل",
    "Health": "الصحة",
    "Cycle count": "دورات الشحن",
    "Temperature": "الحرارة",
    "Charging": "جارٍ الشحن",
    "Fully charged": "مشحونة بالكامل",
    "Plugged in · not charging": "موصولة · لا تشحن",
    "On battery": "على البطارية",
    "Power adapter connected": "الشاحن موصول",
    "Estimating time…": "جارٍ حساب الوقت…",
    "{0} until full": "{0} حتى الامتلاء",
    "{0} remaining": "متبقٍ {0}",
    "On power": "على الشاحن",
    "Estimating…": "جارٍ الحساب…",
    "Used {0}% since unplugged": "استُهلك {0}% منذ فصل الشاحن",
    "Charging now": "يشحن الآن",
    "Plugged in": "موصولة",
    "just now": "الآن",
    "{0} ago": "قبل {0}",
    "Over {0} ago": "منذ أكثر من {0}",

    // CPU & RAM
    "CPU": "المعالج",
    "RAM": "الذاكرة",
    "TEMP": "حرارة",
    "CPU temperature": "حرارة المعالج",
    "RAM temperature": "حرارة الذاكرة",
    "This Mac's RAM is built into the chip, so this is the chip sensor next to it.":
        "ذاكرة هذا الجهاز مدمجة في الشريحة، لذا تُعرض حرارة حساس الشريحة المجاور لها.",
    "{0} of {1} GB used": "{0} من {1} غيغابايت",
    "Normal": "طبيعية",
    "Warm": "دافئة",
    "Hot · slowing down": "ساخنة · يُبطئ الأداء",
    "Very hot": "ساخنة جدًا",

    // Time & Date
    "Milady": "ميلادي",
    "Hijri": "هجري",
    "Today": "اليوم",
    "Tomorrow": "غدًا",
    "Yesterday": "أمس",
    "In {0}": "بعد {0}",
    "{0} days ago": "قبل {0}",
    "Back to today": "العودة إلى اليوم",
    "{0} — back to today": "{0} — العودة إلى اليوم",
    "Show the month as Milady (Gregorian) or Hijri": "اعرض الشهر بالتقويم الميلادي أو الهجري",
    "Previous month": "الشهر السابق",
    "Next month": "الشهر التالي",
    "Previous year ({0})": "السنة السابقة ({0})",
    "Next year ({0})": "السنة التالية ({0})",
    "This month": "هذا الشهر",
    "Choose a month": "اختر شهرًا",

    // Prayer
    "Waiting for your location…": "في انتظار موقعك…",
    "Open Location Settings": "فتح إعدادات الموقع",
    "Choose a city…": "اختر مدينة…",
    "Athan {0}": "أذان {0}",
    "Stop": "إيقاف",
    "{0} in {1}": "{0} بعد {1}",
    "What happens at {0} — change it with the icons below or in Settings":
        "ما يحدث عند {0} — غيّره من الأيقونات بالأسفل أو من الإعدادات",
    "Alerts off": "التنبيهات متوقفة",
    "Every Athan and reminder is off — click to turn them back on": "كل الأذان والتذكيرات متوقفة — انقر لتشغيلها",
    "{0}: {1} — click to change": "{0}: {1} — انقر للتغيير",
    "Custom location": "موقع مخصص",
    "Current location": "الموقع الحالي",

    // Location status
    "Waiting for location permission…": "في انتظار إذن الموقع…",
    "Finding your location…": "جارٍ تحديد موقعك…",
    "Location access is off. Turn it on in System Settings, or choose a city.":
        "الوصول إلى الموقع متوقف. فعّله من إعدادات النظام أو اختر مدينة.",
    "Location access is off, so times use your last known place.":
        "الوصول إلى الموقع متوقف، لذا تُحسب المواقيت لآخر موقع معروف.",
    "Could not find your location. You can choose a city in Settings.":
        "تعذّر تحديد موقعك. يمكنك اختيار مدينة من الإعدادات.",

    // Alerts
    "Athan": "أذان",
    "Notify": "تنبيه",
    "Off": "إيقاف",
    "Makkah": "مكة",
    "Madinah": "المدينة",
    "Al-Aqsa": "الأقصى",
    "Stop Athan": "إيقاف الأذان",
    "{0} in {1} minutes": "{0} بعد {1}",
    "Sunrise · Fajr time has ended": "الشروق · انتهى وقت صلاة الفجر",
    "It's time for {0}": "حان الآن موعد صلاة {0}",

    // Clipboard
    "Clear history (keeps pinned)": "مسح السجل (مع إبقاء المثبّت)",
    "Copy any text or image and it will be saved here.\nYou can also drop files on this box.":
        "انسخ أي نص أو صورة وسيُحفظ هنا.\nيمكنك أيضًا إفلات الملفات في هذا المربع.",
    "Copied": "تم النسخ",
    "Unpin": "إلغاء التثبيت",
    "Pin": "تثبيت",
    "Pin (never removed)": "تثبيت (لا يُحذف أبدًا)",
    "Delete": "حذف",
    "Click to copy": "انقر للنسخ",
    "Copy": "نسخ",
    "Save to Downloads": "حفظ في التنزيلات",
    "Image": "صورة",
    "Pinned · {0}": "مثبّت · {0}",

    // Menu
    "Settings…": "الإعدادات…",
    "Quit NotchHub": "إنهاء NotchHub",
    "NotchHub Settings": "إعدادات NotchHub",

    // Settings
    "Appearance": "المظهر",
    "Language": "اللغة",
    "Theme": "السمة",
    "Match System": "حسب النظام",
    "Light": "فاتح",
    "Dark": "داكن",
    "Calculation method": "طريقة الحساب",
    "Asr": "العصر",
    "Standard (Shafi, Maliki, Hanbali)": "الجمهور (الشافعي والمالكي والحنبلي)",
    "Hanafi": "الحنفي",
    "Location": "الموقع",
    "Automatic": "تلقائي",
    "Choose a city": "اختيار مدينة",
    "City, country": "المدينة، الدولة",
    "Find": "بحث",
    "Selected": "المختار",
    "Current": "الحالي",
    "Unknown": "غير معروف",
    "Refresh location": "تحديث الموقع",
    "Hijri Date": "التاريخ الهجري",
    "Adjust by": "التعديل",
    "No change": "بدون تعديل",
    "Based on the Umm al-Qura calendar. Adjust it if your country's moon sighting differs.":
        "يعتمد على تقويم أم القرى. عدّله إذا اختلفت رؤية الهلال في بلدك.",
    "Prayer Alerts": "تنبيهات الصلاة",
    "Prayer alerts": "تنبيهات الصلاة",
    "Turn off to silence every Athan and reminder.": "أوقفها لإسكات كل الأذان والتذكيرات.",
    "Athan plays the call to prayer. Notify shows a banner with a short sound. Sunrise has no Athan; Notify tells you Fajr time has ended.":
        "«أذان» يرفع الأذان. «تنبيه» يعرض إشعارًا مع صوت قصير. لا أذان للشروق؛ و«تنبيه» يخبرك بانتهاء وقت الفجر.",
    "Remind me before": "ذكّرني قبل",
    "Athan Voice": "صوت الأذان",
    "Volume": "مستوى الصوت",
    "Keep last {0} items": "الاحتفاظ بآخر {0} عنصر",
    "Pinned items are always kept. Copies from password managers are ignored.":
        "العناصر المثبّتة تبقى دائمًا. يتم تجاهل النسخ من مديري كلمات المرور.",
    "General": "عام",
    "Open at login": "التشغيل عند تسجيل الدخول",
    "Could not change this: {0}": "تعذّر التغيير: {0}",
    "NotchHub has not been allowed to send notifications yet.": "لم يُسمح لـ NotchHub بإرسال الإشعارات بعد.",
    "Notifications are turned off for NotchHub.": "الإشعارات متوقفة لـ NotchHub.",
    "The Athan still plays. Reminders open the notch and show there instead.":
        "سيُرفع الأذان رغم ذلك، وتظهر التذكيرات داخل النوتش بدلًا من الإشعارات.",
    "Allow Notifications": "السماح بالإشعارات",
    "Open Notification Settings": "فتح إعدادات الإشعارات",
    "Sheikh Ali Ahmed Mulla": "الشيخ علي أحمد ملا",
    "Sheikh Abdulrahman Khashoggi": "الشيخ عبدالرحمن خاشقجي",
    "Sheikh Naji Qazzaz": "الشيخ ناجي قزاز",
    "{0} · Fajr": "{0} · الفجر",
    "Plays for Fajr": "يُرفع لصلاة الفجر",
    "Listen": "استماع",
    "The recordings are built into NotchHub.": "التسجيلات مدمجة في NotchHub.",
    "Type a city, for example \"Cairo\" or \"Riyadh, Saudi Arabia\", then press Find.": "اكتب اسم مدينة، مثل «القاهرة» أو «الرياض، السعودية»، ثم اضغط بحث.",
    "Updates": "التحديثات",
    "Version": "الإصدار",
    "Check for Updates": "التحقق من التحديثات",
    "Checking for updates…": "جارٍ التحقق من وجود تحديثات…",
    "You have the latest version ({0}).": "لديك أحدث إصدار ({0}).",
    "Downloading version {0}…": "جارٍ تنزيل الإصدار {0}…",
    "Installing version {0}…": "جارٍ تثبيت الإصدار {0}…",
    "{0} of {1} MB": "{0} من {1} ميجابايت",
    "about {0} min left": "بقي نحو {0} دقيقة",
    "about {0} sec left": "بقي نحو {0} ثانية",
    "NotchHub closes and opens again by itself.": "سيُغلق NotchHub ثم يفتح من جديد تلقائيًا.",
    "Version {0} could not be installed. Try again, or get it from GitHub.": "تعذّر تثبيت الإصدار {0}. حاول مرة أخرى، أو نزّله من GitHub.",
    "Open GitHub": "فتح GitHub",
    "NotchHub was updated to version {0}.": "تم تحديث NotchHub إلى الإصدار {0}.",
    "Cancel": "إلغاء",
    "Quit NotchHub, open the download and drag NotchHub to Applications, replacing the old one.": "أغلق NotchHub، ثم افتح الملف الذي نزّلته واسحب NotchHub إلى مجلد التطبيقات بدلًا من النسخة القديمة.",
    "Could not check for updates. Check your internet connection and try again.": "تعذّر التحقق من وجود تحديثات. تحقّق من اتصالك بالإنترنت وحاول مرة أخرى.",
    "Updates come from NotchHub's GitHub page.": "تأتي التحديثات من صفحة NotchHub على GitHub.",
    "Searching…": "جارٍ البحث…",
    "Found: {0}": "تم العثور: {0}",
    "City not found. Try \"City, Country\".": "لم يتم العثور على المدينة. جرّب «المدينة، الدولة».",
    "Match System uses Arabic when your Mac is in Arabic, and English for any other language.":
        "«حسب النظام» يعرض العربية إذا كانت لغة جهازك العربية، والإنجليزية لأي لغة أخرى.",

    // Sound from apps that don't share what they play (1.4.1)
    "Playing sound": "يتم تشغيل صوت",
    "Paused": "متوقف مؤقتًا",
    "{0} doesn't share the song name with macOS.": "‏{0} لا يشارك اسم الأغنية مع macOS.",
    "To use ⏯, allow NotchHub (and {0}) in Accessibility.": "لاستخدام ⏯، اسمح لـ NotchHub (و{0}) في «تسهيلات الاستخدام».",
    "Open Accessibility Settings": "فتح إعدادات تسهيلات الاستخدام",
    "Presses the keyboard's ⏯ key for {0}": "يضغط زر ⏯ في لوحة المفاتيح لـ {0}",
    "Open {0}": "فتح {0}",
    // Several players (1.4.3)
    "{0} doesn't react to ⏯ from NotchHub. Open it to play or pause.": "\u{200F}{0} لا يستجيب لزر ⏯ من NotchHub. افتحه للتشغيل أو الإيقاف.",
    "Allow ⏯ in Accessibility": "اسمح بـ ⏯ في «تسهيلات الاستخدام»",
    "+{0} more": "+{0} أخرى",
    // System card (1.4.1)
    "System": "النظام",
    "Charge": "الشحن",
    "Charge left out of the full charge": "الشحن المتبقي من الشحن الكامل",
    "Battery temperature": "حرارة البطارية",
    "Since unplugged": "منذ فصل الشاحن",
    "How much of the battery has been used since it was last unplugged": "كم استُهلك من البطارية منذ آخر فصل للشاحن",
    "{0} cores": "الأنوية: {0}",
    "{0} of {1} GB": "{0} من {1} غيغابايت",
    "{0} GB free": "{0} غيغابايت متاحة",
    "Temp {0}": "الحرارة {0}",
    "used": "مستخدم",
    // Salah progress and Now Playing (1.4.0)
    "Prayed {0} of 5": "صلّيت {0} من 5",
    "You can tick {0} once its time comes": "يمكنك تحديد {0} عند دخول وقتها",
    "{0} prayed — click to undo": "صلّيت {0} — انقر للتراجع",
    "Tick when you have prayed {0}": "حدّدها عندما تصلّي {0}",
    "Your Salah today: {0}%": "صلاتك اليوم: {0}%",
    "Your Salah that day: {0}%": "صلاتك في ذلك اليوم: {0}%",
    "Now Playing": "قيد التشغيل",
    "Untitled": "بدون عنوان",
    "Nothing playing": "لا شيء قيد التشغيل",
    "Play a video or music in any app or browser": "شغّل فيديو أو موسيقى في أي تطبيق أو متصفح",
    "Live": "مباشر",
    "Pause": "إيقاف مؤقت",
    "Play": "تشغيل",
    "Drag to move through the video or song": "اسحب للتنقل داخل الفيديو أو الأغنية",
    "This app doesn't allow jumping": "هذا التطبيق لا يسمح بالتنقل",
    "Now Playing isn't available on this Mac": "«قيد التشغيل» غير متاح على هذا الماك",

    // Calculation methods
    "Muslim World League": "رابطة العالم الإسلامي",
    "ISNA (North America)": "الجمعية الإسلامية لأمريكا الشمالية",
    "Egyptian General Authority": "الهيئة المصرية العامة للمساحة",
    "Umm al-Qura, Makkah": "أم القرى، مكة المكرمة",
    "University of Islamic Sciences, Karachi": "جامعة العلوم الإسلامية، كراتشي",
    "Gulf Region (Dubai)": "منطقة الخليج (دبي)",
    "Kuwait": "الكويت",
    "Qatar": "قطر",
    "Singapore / Malaysia": "سنغافورة / ماليزيا",
    "UOIF (France)": "اتحاد المنظمات الإسلامية (فرنسا)",
    "Spiritual Administration of Muslims of Russia": "الإدارة الدينية لمسلمي روسيا",
    "Morocco": "المغرب",
    "Institute of Geophysics, Tehran": "معهد الجيوفيزياء، طهران",
    "Shia Ithna-Ashari (Jafari)": "الشيعة الاثنا عشرية (الجعفري)",
]
