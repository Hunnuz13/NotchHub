using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;

namespace NotchHub;

/// The language the app shows. "System" follows Windows: Arabic when the Windows display
/// language is Arabic, English for every other language.
public enum AppLanguage { System, English, Arabic }

public static class Lang
{
    /// Captured once at startup, before the app changes the thread culture
    static readonly CultureInfo SystemCulture = CultureInfo.CurrentCulture;
    static readonly bool SystemIsArabic = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

    public static bool IsArabicFor(AppLanguage l) => l switch
    {
        AppLanguage.Arabic => true,
        AppLanguage.English => false,
        _ => SystemIsArabic,
    };

    /// Testing aid: --render-arabic / --render-english choose the language without changing the settings
    public static bool? Test;
    public static bool IsArabic => Test ?? IsArabicFor(AppSettings.S.Language);

    public static FlowDirection Direction => IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    public static string Title(this AppLanguage l) => l switch
    {
        AppLanguage.Arabic => "العربية",
        AppLanguage.English => "English",
        _ => L("Match System"),
    };

    /// Dates and times in the app language, with Western digits (0–9) and the user's first day of the week.
    public static CultureInfo Culture { get; private set; } = SystemCulture;

    /// Makes every date and number format follow the app language. Called at startup and when the language changes.
    public static void Apply()
    {
        CultureInfo c;
        if (IsArabic) c = (CultureInfo)new CultureInfo("ar-EG").Clone();
        else if (SystemCulture.TwoLetterISOLanguageName == "en") c = (CultureInfo)SystemCulture.Clone();
        else c = (CultureInfo)new CultureInfo("en-US").Clone();
        c.DateTimeFormat.Calendar = new GregorianCalendar();
        c.DateTimeFormat.FirstDayOfWeek = SystemCulture.DateTimeFormat.FirstDayOfWeek;
        c.NumberFormat.NumberDecimalSeparator = c.NumberFormat.PercentDecimalSeparator = ".";
        c.NumberFormat.NumberGroupSeparator = c.NumberFormat.PercentGroupSeparator = ",";
        c.NumberFormat.DigitSubstitution = DigitShapes.None;
        Culture = c;
        CultureInfo.CurrentCulture = CultureInfo.DefaultThreadCurrentCulture = c;
    }

    /// One-letter weekday headers for the calendar, Sunday first (Windows gives Arabic whole words)
    public static string WeekdayLetter(int dayOfWeek) =>
        IsArabic ? new[] { "ح", "ن", "ث", "ر", "خ", "ج", "س" }[dayOfWeek] : Culture.DateTimeFormat.ShortestDayNames[dayOfWeek];

    /// The comma used in dates: "Saturday, 19 December" / "السبت، 19 ديسمبر"
    public static string Comma => IsArabic ? "،" : ",";

    /// "1h 5m" / "1 س 5 د"
    public static string HM(int h, int m) => IsArabic ? $"{h} س {m} د" : $"{h}h {m}m";
    public static string Min(int m) => IsArabic ? $"{m} د" : $"{m}m";
    public static string Sec(int s) => IsArabic ? $"{s} ث" : $"{s}s";

    /// "3 days" in Arabic, with the right plural form
    public static string ArabicDays(int n) => n switch
    {
        1 => "يوم واحد",
        2 => "يومين",
        >= 3 and <= 10 => $"{n} أيام",
        _ => $"{n} يومًا",
    };

    public static string ArabicMinutes(int n) => n switch
    {
        1 => "دقيقة واحدة",
        2 => "دقيقتين",
        >= 3 and <= 10 => $"{n} دقائق",
        _ => $"{n} دقيقة",
    };

    /// The text in the app language. `s` is the English text, which is also the lookup key;
    /// "{0}", "{1}"… are replaced by `args`.
    public static string L(string s, params object[] args)
    {
        var text = IsArabic && Arabic.TryGetValue(s, out var a) ? a : s;
        for (int i = 0; i < args.Length; i++) text = text.Replace("{" + i + "}", Convert.ToString(args[i], Culture));
        return text;
    }

    static readonly Dictionary<string, string> Arabic = new()
    {
        ["Battery"] = "البطارية",
        ["CPU & RAM"] = "المعالج والذاكرة",
        ["Time & Date"] = "الوقت والتاريخ",
        ["Prayer Times"] = "مواقيت الصلاة",
        ["Clipboard"] = "الحافظة",
        ["This Mac has no battery."] = "لا توجد بطارية في هذا الجهاز.",
        ["Time to full"] = "حتى الامتلاء",
        ["Time left"] = "الوقت المتبقي",
        ["Last charged"] = "آخر شحن",
        ["Since full charge"] = "منذ الشحن الكامل",
        ["Health"] = "الصحة",
        ["Cycle count"] = "دورات الشحن",
        ["Temperature"] = "الحرارة",
        ["Charging"] = "جارٍ الشحن",
        ["Fully charged"] = "مشحونة بالكامل",
        ["Plugged in · not charging"] = "موصولة · لا تشحن",
        ["On battery"] = "على البطارية",
        ["Power adapter connected"] = "الشاحن موصول",
        ["Estimating time…"] = "جارٍ حساب الوقت…",
        ["{0} until full"] = "{0} حتى الامتلاء",
        ["{0} remaining"] = "متبقٍ {0}",
        ["On power"] = "على الشاحن",
        ["Estimating…"] = "جارٍ الحساب…",
        ["Used {0}% since unplugged"] = "استُهلك {0}% منذ فصل الشاحن",
        ["Charging now"] = "يشحن الآن",
        ["Plugged in"] = "موصولة",
        ["just now"] = "الآن",
        ["{0} ago"] = "قبل {0}",
        ["Over {0} ago"] = "منذ أكثر من {0}",
        ["CPU"] = "المعالج",
        ["RAM"] = "الذاكرة",
        ["TEMP"] = "حرارة",
        ["CPU temperature"] = "حرارة المعالج",
        ["RAM temperature"] = "حرارة الذاكرة",
        ["This Mac's RAM is built into the chip, so this is the chip sensor next to it."] = "ذاكرة هذا الجهاز مدمجة في الشريحة، لذا تُعرض حرارة حساس الشريحة المجاور لها.",
        ["{0} of {1} GB used"] = "{0} من {1} غيغابايت",
        ["Normal"] = "طبيعية",
        ["Warm"] = "دافئة",
        ["Hot · slowing down"] = "ساخنة · يُبطئ الأداء",
        ["Very hot"] = "ساخنة جدًا",
        ["Milady"] = "ميلادي",
        ["Hijri"] = "هجري",
        ["Today"] = "اليوم",
        ["Tomorrow"] = "غدًا",
        ["Yesterday"] = "أمس",
        ["In {0}"] = "بعد {0}",
        ["{0} days ago"] = "قبل {0}",
        ["Back to today"] = "العودة إلى اليوم",
        ["{0} — back to today"] = "{0} — العودة إلى اليوم",
        ["Show the month as Milady (Gregorian) or Hijri"] = "اعرض الشهر بالتقويم الميلادي أو الهجري",
        ["Previous month"] = "الشهر السابق",
        ["Next month"] = "الشهر التالي",
        ["Previous year ({0})"] = "السنة السابقة ({0})",
        ["Next year ({0})"] = "السنة التالية ({0})",
        ["This month"] = "هذا الشهر",
        ["Choose a month"] = "اختر شهرًا",
        ["Waiting for your location…"] = "في انتظار موقعك…",
        ["Open Location Settings"] = "فتح إعدادات الموقع",
        ["Choose a city…"] = "اختر مدينة…",
        ["Athan {0}"] = "أذان {0}",
        ["Stop"] = "إيقاف",
        ["{0} in {1}"] = "{0} بعد {1}",
        ["What happens at {0} — change it with the icons below or in Settings"] = "ما يحدث عند {0} — غيّره من الأيقونات بالأسفل أو من الإعدادات",
        ["Alerts off"] = "التنبيهات متوقفة",
        ["Every Athan and reminder is off — click to turn them back on"] = "كل الأذان والتذكيرات متوقفة — انقر لتشغيلها",
        ["{0}: {1} — click to change"] = "{0}: {1} — انقر للتغيير",
        ["Custom location"] = "موقع مخصص",
        ["Current location"] = "الموقع الحالي",
        ["Waiting for location permission…"] = "في انتظار إذن الموقع…",
        ["Finding your location…"] = "جارٍ تحديد موقعك…",
        ["Location access is off. Turn it on in System Settings, or choose a city."] = "الوصول إلى الموقع متوقف. فعّله من إعدادات النظام أو اختر مدينة.",
        ["Location access is off, so times use your last known place."] = "الوصول إلى الموقع متوقف، لذا تُحسب المواقيت لآخر موقع معروف.",
        ["Could not find your location. You can choose a city in Settings."] = "تعذّر تحديد موقعك. يمكنك اختيار مدينة من الإعدادات.",
        ["Athan"] = "أذان",
        ["Notify"] = "تنبيه",
        ["Off"] = "إيقاف",
        ["Makkah"] = "مكة",
        ["Madinah"] = "المدينة",
        ["Al-Aqsa"] = "الأقصى",
        ["Stop Athan"] = "إيقاف الأذان",
        ["{0} in {1} minutes"] = "{0} بعد {1}",
        ["Sunrise · Fajr time has ended"] = "الشروق · انتهى وقت صلاة الفجر",
        ["It's time for {0}"] = "حان الآن موعد صلاة {0}",
        ["Clear history (keeps pinned)"] = "مسح السجل (مع إبقاء المثبّت)",
        ["Copy any text or image and it will be saved here.\nYou can also drop files on this box."] = "انسخ أي نص أو صورة وسيُحفظ هنا.\nيمكنك أيضًا إفلات الملفات في هذا المربع.",
        ["Copied"] = "تم النسخ",
        ["Unpin"] = "إلغاء التثبيت",
        ["Pin"] = "تثبيت",
        ["Pin (never removed)"] = "تثبيت (لا يُحذف أبدًا)",
        ["Delete"] = "حذف",
        ["Click to copy"] = "انقر للنسخ",
        ["Copy"] = "نسخ",
        ["Save to Downloads"] = "حفظ في التنزيلات",
        ["Image"] = "صورة",
        ["Pinned · {0}"] = "مثبّت · {0}",
        ["Settings…"] = "الإعدادات…",
        ["Quit NotchHub"] = "إنهاء NotchHub",
        ["NotchHub Settings"] = "إعدادات NotchHub",
        ["Appearance"] = "المظهر",
        ["Language"] = "اللغة",
        ["Theme"] = "السمة",
        ["Match System"] = "حسب النظام",
        ["Light"] = "فاتح",
        ["Dark"] = "داكن",
        ["Calculation method"] = "طريقة الحساب",
        ["Asr"] = "العصر",
        ["Standard (Shafi, Maliki, Hanbali)"] = "الجمهور (الشافعي والمالكي والحنبلي)",
        ["Hanafi"] = "الحنفي",
        ["Location"] = "الموقع",
        ["Automatic"] = "تلقائي",
        ["Choose a city"] = "اختيار مدينة",
        ["City, country"] = "المدينة، الدولة",
        ["Find"] = "بحث",
        ["Selected"] = "المختار",
        ["Current"] = "الحالي",
        ["Unknown"] = "غير معروف",
        ["Refresh location"] = "تحديث الموقع",
        ["Hijri Date"] = "التاريخ الهجري",
        ["Adjust by"] = "التعديل",
        ["No change"] = "بدون تعديل",
        ["Based on the Umm al-Qura calendar. Adjust it if your country's moon sighting differs."] = "يعتمد على تقويم أم القرى. عدّله إذا اختلفت رؤية الهلال في بلدك.",
        ["Prayer Alerts"] = "تنبيهات الصلاة",
        ["Prayer alerts"] = "تنبيهات الصلاة",
        ["Turn off to silence every Athan and reminder."] = "أوقفها لإسكات كل الأذان والتذكيرات.",
        ["Athan plays the call to prayer. Notify shows a banner with a short sound. Sunrise has no Athan; Notify tells you Fajr time has ended."] = "«أذان» يرفع الأذان. «تنبيه» يعرض إشعارًا مع صوت قصير. لا أذان للشروق؛ و«تنبيه» يخبرك بانتهاء وقت الفجر.",
        ["Remind me before"] = "ذكّرني قبل",
        ["Athan Voice"] = "صوت الأذان",
        ["Volume"] = "مستوى الصوت",
        ["Keep last {0} items"] = "الاحتفاظ بآخر {0} عنصر",
        ["Pinned items are always kept. Copies from password managers are ignored."] = "العناصر المثبّتة تبقى دائمًا. يتم تجاهل النسخ من مديري كلمات المرور.",
        ["General"] = "عام",
        ["Open at login"] = "التشغيل عند تسجيل الدخول",
        ["Could not change this: {0}"] = "تعذّر التغيير: {0}",
        ["NotchHub has not been allowed to send notifications yet."] = "لم يُسمح لـ NotchHub بإرسال الإشعارات بعد.",
        ["Notifications are turned off for NotchHub."] = "الإشعارات متوقفة لـ NotchHub.",
        ["The Athan still plays. Reminders open the notch and show there instead."] = "سيُرفع الأذان رغم ذلك، وتظهر التذكيرات داخل النوتش بدلًا من الإشعارات.",
        ["Allow Notifications"] = "السماح بالإشعارات",
        ["Open Notification Settings"] = "فتح إعدادات الإشعارات",
        ["Sheikh Ali Ahmed Mulla"] = "الشيخ علي أحمد ملا",
        ["Sheikh Abdulrahman Khashoggi"] = "الشيخ عبدالرحمن خاشقجي",
        ["Sheikh Naji Qazzaz"] = "الشيخ ناجي قزاز",
        ["{0} · Fajr"] = "{0} · الفجر",
        ["Plays for Fajr"] = "يُرفع لصلاة الفجر",
        ["Listen"] = "استماع",
        ["The recordings are built into NotchHub."] = "التسجيلات مدمجة في NotchHub.",
        ["Type a city, for example \"Cairo\" or \"Riyadh, Saudi Arabia\", then press Find."] = "اكتب اسم مدينة، مثل «القاهرة» أو «الرياض، السعودية»، ثم اضغط بحث.",
        ["Updates"] = "التحديثات",
        ["Version"] = "الإصدار",
        // System card (1.4.1)
        ["System"] = "النظام",
        ["Charge"] = "الشحن",
        ["Charge left out of the full charge"] = "الشحن المتبقي من الشحن الكامل",
        ["Battery temperature"] = "حرارة البطارية",
        ["Since unplugged"] = "منذ فصل الشاحن",
        ["How much of the battery has been used since it was last unplugged"] = "كم استُهلك من البطارية منذ آخر فصل للشاحن",
        ["{0} cores"] = "الأنوية: {0}",
        ["{0} of {1} GB"] = "{0} من {1} غيغابايت",
        ["{0} GB free"] = "{0} غيغابايت متاحة",
        // Salah progress and Now Playing (1.4.0)
        ["Prayed {0} of 5"] = "صلّيت {0} من 5",
        ["You can tick {0} once its time comes"] = "يمكنك تحديد {0} عند دخول وقتها",
        ["{0} prayed — click to undo"] = "صلّيت {0} — انقر للتراجع",
        ["Tick when you have prayed {0}"] = "حدّدها عندما تصلّي {0}",
        ["Your Salah today: {0}%"] = "صلاتك اليوم: {0}%",
        ["Your Salah that day: {0}%"] = "صلاتك في ذلك اليوم: {0}%",
        ["Now Playing"] = "قيد التشغيل",
        ["Untitled"] = "بدون عنوان",
        ["Nothing playing"] = "لا شيء قيد التشغيل",
        ["Play a video or music in any app or browser"] = "شغّل فيديو أو موسيقى في أي تطبيق أو متصفح",
        ["Live"] = "مباشر",
        ["Pause"] = "إيقاف مؤقت",
        ["Play"] = "تشغيل",
        ["Drag to move through the video or song"] = "اسحب للتنقل داخل الفيديو أو الأغنية",
        ["This app doesn't allow jumping"] = "هذا التطبيق لا يسمح بالتنقل",
        ["Now Playing isn't available on this PC"] = "«قيد التشغيل» غير متاح على هذا الكمبيوتر",
        // Several players, and apps that only make sound (1.4.3)
        ["Playing sound"] = "يتم تشغيل صوت",
        ["Paused"] = "متوقف مؤقتًا",
        ["Open {0}"] = "فتح {0}",
        ["+{0} more"] = "+{0} أخرى",
        ["Makkah, Saudi Arabia"] = "مكة المكرمة، السعودية",
        // Play / Pause for browsers only (1.4.4)
        ["Playing"] = "يعمل الآن",
        ["Play and pause it in {0}; NotchHub controls browsers only."] = "شغّله أو أوقفه من {0}؛ يتحكّم NotchHub في المتصفحات فقط.",
        ["Check for Updates"] = "التحقق من التحديثات",
        ["Checking for updates…"] = "جارٍ التحقق من وجود تحديثات…",
        ["You have the latest version ({0})."] = "لديك أحدث إصدار ({0}).",
        ["Downloading version {0}…"] = "جارٍ تنزيل الإصدار {0}…",
        ["Installing version {0}…"] = "جارٍ تثبيت الإصدار {0}…",
        ["{0} of {1} MB"] = "{0} من {1} ميجابايت",
        ["about {0} min left"] = "بقي نحو {0} دقيقة",
        ["about {0} sec left"] = "بقي نحو {0} ثانية",
        ["NotchHub closes and opens again by itself."] = "سيُغلق NotchHub ثم يفتح من جديد تلقائيًا.",
        ["Version {0} could not be installed. Try again, or get it from GitHub."] = "تعذّر تثبيت الإصدار {0}. حاول مرة أخرى، أو نزّله من GitHub.",
        ["Open GitHub"] = "فتح GitHub",
        ["NotchHub was updated to version {0}."] = "تم تحديث NotchHub إلى الإصدار {0}.",
        ["Cancel"] = "إلغاء",
        ["Could not check for updates. Check your internet connection and try again."] = "تعذّر التحقق من وجود تحديثات. تحقّق من اتصالك بالإنترنت وحاول مرة أخرى.",
        ["Updates come from NotchHub's GitHub page."] = "تأتي التحديثات من صفحة NotchHub على GitHub.",
        ["Searching…"] = "جارٍ البحث…",
        ["Found: {0}"] = "تم العثور: {0}",
        ["City not found. Try \"City, Country\"."] = "لم يتم العثور على المدينة. جرّب «المدينة، الدولة».",
        ["Match System uses Arabic when your Mac is in Arabic, and English for any other language."] = "«حسب النظام» يعرض العربية إذا كانت لغة جهازك العربية، والإنجليزية لأي لغة أخرى.",
        ["Muslim World League"] = "رابطة العالم الإسلامي",
        ["ISNA (North America)"] = "الجمعية الإسلامية لأمريكا الشمالية",
        ["Egyptian General Authority"] = "الهيئة المصرية العامة للمساحة",
        ["Umm al-Qura, Makkah"] = "أم القرى، مكة المكرمة",
        ["University of Islamic Sciences, Karachi"] = "جامعة العلوم الإسلامية، كراتشي",
        ["Gulf Region (Dubai)"] = "منطقة الخليج (دبي)",
        ["Kuwait"] = "الكويت",
        ["Qatar"] = "قطر",
        ["Singapore / Malaysia"] = "سنغافورة / ماليزيا",
        ["UOIF (France)"] = "اتحاد المنظمات الإسلامية (فرنسا)",
        ["Spiritual Administration of Muslims of Russia"] = "الإدارة الدينية لمسلمي روسيا",
        ["Morocco"] = "المغرب",
        ["Institute of Geophysics, Tehran"] = "معهد الجيوفيزياء، طهران",
        ["Shia Ithna-Ashari (Jafari)"] = "الشيعة الاثنا عشرية (الجعفري)",
        ["Windows shares the CPU temperature only on some PCs, and only with apps run as administrator."] = "لا يشارك Windows حرارة المعالج إلا في بعض الأجهزة، ومع التطبيقات التي تعمل كمسؤول فقط.",
        ["Windows does not share the memory temperature with apps."] = "لا يشارك Windows حرارة الذاكرة مع التطبيقات.",
        ["used"] = "مستخدم",
        ["Temp {0}"] = "الحرارة {0}",
        ["This PC has no battery."] = "لا توجد بطارية في هذا الجهاز.",
        ["Battery details appear on laptops and tablets."] = "تظهر تفاصيل البطارية في الأجهزة المحمولة والأجهزة اللوحية.",
        ["This PC does not share the battery temperature with apps."] = "لا يشارك هذا الجهاز حرارة البطارية مع التطبيقات.",
        ["Show the Gregorian (Milady) calendar"] = "عرض التقويم الميلادي",
        ["Show the Hijri calendar"] = "عرض التقويم الهجري",
        ["Stop the Athan"] = "إيقاف الأذان",
        ["Dismiss"] = "إغلاق",
        ["Location access is off. Turn it on in Windows Settings, or choose a city."] = "الوصول إلى الموقع متوقف. فعّله من إعدادات Windows أو اختر مدينة.",
        ["Match Windows"] = "حسب Windows",
        ["Prayer alerts — turn off to silence every Athan and reminder"] = "تنبيهات الصلاة — أوقفها لإسكات كل الأذان والتذكيرات",
        ["Athan plays the call to prayer. Notify shows a notification with a sound. Sunrise has no Athan; Notify tells you Fajr time has ended."] = "«أذان» يرفع الأذان. «تنبيه» يعرض إشعارًا مع صوت. لا أذان للشروق؛ و«تنبيه» يخبرك بانتهاء وقت الفجر.",
        ["City search uses the free Open-Meteo service; only the city name you type is sent."] = "يستخدم البحث خدمة Open-Meteo المجانية؛ ولا يُرسل إلا اسم المدينة الذي تكتبه.",
        ["Found: {0} ({1})"] = "تم العثور: {0} ({1})",
        ["Keep the last"] = "الاحتفاظ بآخر",
        ["{0} items"] = "{0} عنصر",
        ["Pinned items are always kept. Copies that apps mark as private, like passwords, are ignored."] = "العناصر المثبّتة تبقى دائمًا. يتم تجاهل ما تعدّه التطبيقات خاصًا، مثل كلمات المرور.",
        ["Start NotchHub when Windows starts"] = "تشغيل NotchHub عند بدء Windows",
        ["Move the pointer onto the small notch at the top of any screen, or click the tray icon, to open the panel."] = "حرّك المؤشر إلى النوتش الصغير أعلى أي شاشة، أو انقر أيقونة شريط المهام، لفتح اللوحة.",
        ["The Athan still plays. Reminders open the panel and show there instead."] = "سيُرفع الأذان رغم ذلك، وتظهر التذكيرات داخل اللوحة بدلًا من الإشعارات.",
        ["Audio"] = "صوت",
        ["NotchHub · Athan playing"] = "NotchHub · الأذان يُرفع",
        ["Match System uses Arabic when Windows is in Arabic, and English for any other language."] = "«حسب النظام» يعرض العربية إذا كانت لغة Windows العربية، والإنجليزية لأي لغة أخرى.",
    };
}
