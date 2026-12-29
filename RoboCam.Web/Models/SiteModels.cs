using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace RoboCam.Web.Models
{
    public class ProjectItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Category { get; set; }
        public string Location { get; set; }
        public string Duration { get; set; }
        public int Frames { get; set; }
        /// <summary>Key of the inline SVG scene rendered when no photo is uploaded (tower, bridge, refinery, solar).</summary>
        public string ImageKey { get; set; }
        /// <summary>Server-relative path of an uploaded photo; when set, overrides the SVG scene.</summary>
        public string ImagePath { get; set; }
        public string Summary { get; set; }
        public int SortOrder { get; set; }
        public bool IsVisible { get; set; }
    }

    public class ContentItem
    {
        public int Id { get; set; }
        public string Section { get; set; }
        public string Title { get; set; }
        public string Body { get; set; }
        public string IconKey { get; set; }
        public int SortOrder { get; set; }
        public bool IsVisible { get; set; }
    }

    public class LeadItem
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Company { get; set; }
        public string ProjectType { get; set; }
        public string Message { get; set; }
        public string CreatedAt { get; set; }
    }

    public class QuoteForm
    {
        [Required(ErrorMessage = "نام و نام خانوادگی را وارد کنید.")]
        [StringLength(120)]
        public string FullName { get; set; }

        [Required(ErrorMessage = "شماره تماس را وارد کنید.")]
        [RegularExpression(@"^0\d{10}$", ErrorMessage = "شماره تماس باید ۱۱ رقم و با ۰ شروع شود؛ مثال: ۰۹۱۲۱۲۳۴۵۶۷")]
        public string Phone { get; set; }

        [StringLength(120)]
        public string Company { get; set; }

        [StringLength(60)]
        public string ProjectType { get; set; }

        [StringLength(2000)]
        public string Message { get; set; }
    }

    /// <summary>Merges DB-persisted settings/content with defaults, so the site renders even before the first edit.</summary>
    public class SiteContent
    {
        private readonly Dictionary<string, string> _settings;
        private readonly Dictionary<string, List<ContentItem>> _items;

        public SiteContent(Dictionary<string, string> settings, Dictionary<string, List<ContentItem>> items, List<ProjectItem> projects)
        {
            _settings = settings;
            _items = items;
            Projects = projects;
        }

        public List<ProjectItem> Projects { get; private set; }

        public string S(string key)
        {
            string v;
            return _settings.TryGetValue(key, out v) && !string.IsNullOrWhiteSpace(v) ? v : DefaultContent.Settings.ContainsKey(key) ? DefaultContent.Settings[key] : "";
        }

        public List<ContentItem> Items(string section)
        {
            List<ContentItem> list;
            if (_items.TryGetValue(section, out list) && list.Count > 0) return list;
            return DefaultContent.Items.ContainsKey(section) ? DefaultContent.Items[section] : new List<ContentItem>();
        }

        /// <summary>HTML-safe title with the highlight phrase wrapped in an accent span.</summary>
        public System.Web.Mvc.MvcHtmlString TitleHtml(string titleKey, string highlightKey)
        {
            var title = System.Web.HttpUtility.HtmlEncode(S(titleKey));
            var hl = S(highlightKey);
            if (!string.IsNullOrEmpty(hl))
            {
                var encodedHl = System.Web.HttpUtility.HtmlEncode(hl);
                title = title.Replace(encodedHl, "<span class=\"accent-word\">" + encodedHl + "</span>");
            }
            return new System.Web.Mvc.MvcHtmlString(title);
        }
    }

    /// <summary>Factory defaults — used to seed the database on first run and as render-time fallback.</summary>
    public static class DefaultContent
    {
        public static readonly Dictionary<string, string> Settings = new Dictionary<string, string>
        {
            { "seo_title", "روبکم | عکاسی مرور زمان پروژه‌های عمرانی، ساختمانی و صنعتی" },
            { "seo_description", "دستگاه عکاسی مرور زمان (تایم‌لپس) روبکم با دوربین DSLR روی دکل نصب می‌شود و شبانه‌روز از پروژه‌ی شما عکاسی می‌کند؛ خروجی نهایی، یک فیلم سینمایی از کل مسیر ساخت است." },

            { "brand_name", "روبکم" },
            { "brand_latin", "RoboCam" },
            { "nav_cta", "درخواست مشاوره" },

            { "hero_kicker", "سامانه‌ی عکاسی مرور زمان پروژه‌ها" },
            { "hero_title", "ساختن را فریم به فریم ثبت کنید." },
            { "hero_highlight", "فریم به فریم" },
            { "hero_lead", "دستگاه تایم‌لپس روبکم روی دکل نصب می‌شود، با دوربین DSLR شبانه‌روز از پروژه‌ی عمرانی، ساختمانی یا صنعتی شما عکاسی می‌کند و پایان کار، یک فیلم سینمایی از کل مسیر ساخت تحویل می‌دهد." },
            { "hero_cta1", "درخواست مشاوره رایگان" },
            { "hero_cta2", "چطور کار می‌کند؟" },
            { "hero_chip1", "عکاسی خودکار ۲۴ ساعته" },
            { "hero_chip2", "برق خورشیدی، بدون توقف" },
            { "hero_chip3", "مقاوم در برابر گردوغبار و باران" },

            { "about_kicker", "معرفی دستگاه" },
            { "about_title", "یک دکل، یک دوربین، هزاران ساعت ساختن" },
            { "about_highlight", "هزاران ساعت ساختن" },
            { "about_sub", "روبکم یک سامانه‌ی کامل عکاسی مرور زمان است: دکل فلزی مهارشده، محفظه‌ی آب‌وبادبند دوربین DSLR، پنل خورشیدی و باتری، و نرم‌افزار زمان‌بندی که همه‌ی مراحل را خودکار اجرا می‌کند." },
            { "about_h3", "ساخته‌شده برای کارگاه واقعی" },
            { "about_p1", "محفظه‌ی دوربین با استاندارد IP66 در برابر گردوغبار، باران و تابش مستقیم آفتاب مقاوم است و در بازه‌ی دمایی ۳۰- تا ۶۰ درجه‌ی سانتی‌گراد کار می‌کند. برق مصرفی از پنل خورشیدی و باتری لیتیومی تأمین می‌شود؛ در سایت‌هایی که برق شهری در دسترس است، رله‌ی هوشمند به‌عنوان پشتیبان فعال می‌شود." },
            { "about_p2", "فریم‌ها بلافاصله بعد از هر عکاسی از طریق شبکه‌ی 4G به فضای ابری منتقل می‌شوند؛ یعنی حتی اگر دستگاه سرقت یا آسیب ببیند، هیچ فریمی از دست نمی‌رود. نصب و راه‌اندازی در یک روز کاری انجام می‌شود و در طول پروژه، وضعیت دستگاه از پنل آنلاین قابل پایش است." },
            { "about_link", "مشخصات فنی کامل" },

            { "features_kicker", "امکانات" },
            { "features_title", "هر چیزی که یک ثبت حرفه‌ای لازم دارد" },
            { "features_highlight", "ثبت حرفه‌ای" },
            { "features_sub", "سخت‌افزار، نرم‌افزار و سرویس؛ همه در یک قرارداد ماهانه یا پروژه‌ای." },

            { "gallery_kicker", "نمونه‌کارها" },
            { "gallery_title", "پروژه‌هایی که ثبت کرده‌ایم" },
            { "gallery_highlight", "ثبت کرده‌ایم" },
            { "gallery_sub", "از پی‌ریزی تا تحویل؛ هر پروژه یک فیلم، هزاران فریم و یک روایت کامل." },
            { "gallery_hint", "برای مرور پروژه‌ها، نوار فیلم را با ماوس بکشید یا از کلیدهای جهت‌دار استفاده کنید." },

            { "specs_kicker", "مشخصات فنی" },
            { "specs_title", "دقیق، مقاوم، قابل اتکا" },
            { "specs_highlight", "قابل اتکا" },
            { "specs_sub", "پیکربندی پیش‌فرض دستگاه؛ بر اساس شرایط سایت، سفارشی می‌شود." },

            { "apps_kicker", "کاربردها" },
            { "apps_title", "برای هر پروژه‌ای که تغییر می‌کند" },
            { "apps_highlight", "تغییر می‌کند" },

            { "faq_kicker", "سوالات متداول" },
            { "faq_title", "قبل از شروع، بدانید" },
            { "faq_highlight", "بدانید" },

            { "contact_kicker", "تماس" },
            { "contact_title", "پروژه‌ی شما را بشماریم؟" },
            { "contact_highlight", "بشماریم؟" },
            { "contact_lead", "فرم را پر کنید؛ کارشناس ما برای بررسی سایت، انتخاب ارتفاع دکل و تخمین مدت ثبت با شما تماس می‌گیرد." },
            { "contact_phone1", "۰۲۱-۹۱۰۰۰۰۰۰" },
            { "contact_phone2", "۰۹۱۲-۰۰۰-۰۰۰۰" },
            { "contact_email", "info@robocam.ir" },
            { "contact_address", "تهران — نصب و پشتیبانی در سراسر کشور" },
            { "contact_hours", "شنبه تا پنجشنبه، ۹ صبح تا ۶ عصر" },

            { "footer_about", "سامانه‌ی عکاسی مرور زمان پروژه‌ها؛ از نصب دکل و تنظیم دوربین تا تحویل تایم‌لپس نهایی، به‌صورت یک قرارداد کامل." },
            { "footer_copy", "روبکم — تمامی حقوق محفوظ است." },
            { "footer_domain", "robocam.ir" }
        };

        public static readonly Dictionary<string, List<ContentItem>> Items = Build();

        private static Dictionary<string, List<ContentItem>> Build()
        {
            var map = new Dictionary<string, List<ContentItem>>();
            int id = 0;
            Action<string, string, string, string> add = (section, title, body, icon) =>
            {
                List<ContentItem> list;
                if (!map.TryGetValue(section, out list)) { list = new List<ContentItem>(); map[section] = list; }
                list.Add(new ContentItem { Id = ++id, Section = section, Title = title, Body = body, IconKey = icon, SortOrder = list.Count + 1, IsVisible = true });
            };

            add("about-component", "دکل و پایه‌ی مهارشده", "ارتفاع ۶ تا ۱۲ متر، فولاد گالوانیزه با پوشش ضدزنگ؛ مناسب بام، جبهه‌ی کار و زمین پروژه.", "mast");
            add("about-component", "دوربین DSLR", "سنسور APS-C یا فول‌فریم، لنز تعویض‌پذیر و کنترل کامل نوردهی؛ کیفیت عکاسی حرفه‌ای، نه وب‌کم.", "camera");
            add("about-component", "محفظه‌ی IP66", "آب‌وبادبند با فن تهویه‌ی بی‌صدا و شیشه‌ی UV؛ کارکرد پیوسته در گردوغبار، باران و برف.", "case");
            add("about-component", "پنل خورشیدی و باتری", "پنل ۱۰۰ واتی با باتری لیتیوم ۴۰ آمپرساعتی؛ تا چند روز بی‌آفتاب بدون قطعی کار می‌کند.", "battery");
            add("about-component", "ارتباط 4G و ابر", "آنتن بیرونی و سیم‌کارت دیتا؛ هر فریم بلافاصله در فضای ابری ذخیره و از پنل آنلاین قابل مشاهده است.", "cloud");
            add("about-component", "زمان‌بند هوشمند", "فاصله‌ی عکاسی از ۵ ثانیه تا ۵ دقیقه، برنامه‌ی جداگانه برای شب و روز و نوردهی بلند خودکار در شب.", "timer");

            add("about-why", "بدون توقف کار شما", "نصب در یک روز کاری و بدون نیاز به برق و اینترنت سایت؛ دستگاه تا پایان پروژه خودش کار می‌کند.", "");
            add("about-why", "مستند قابل استناد", "آرشیو زمان‌دار فریم‌ها برای گزارش پیشرفت، جلسات کارفرما، بیمه و حل اختلاف‌های پروژه.", "");
            add("about-why", "خروجی آماده‌ی انتشار", "فیلم تایم‌لپس 4K با تدوین و اصلاح رنگ؛ آماده‌ی شبکه‌های اجتماعی، سایت و اکران داخلی.", "");

            add("showreel-step", "نصب روی دکل", "دستگاه با مهارهای فلزی روی دکل نصب می‌شود؛ زاویه و قاب توسط اپراتور تنظیم و برای کل پروژه قفل می‌شود.", "");
            add("showreel-step", "کالیبراسیون خودکار", "نرم‌افزار نور صحنه را می‌سنجد، دیافراگم و ISO را تنظیم می‌کند و برنامه‌ی عکاسی شبانه‌روز اجرا می‌شود.", "");
            add("showreel-step", "عکاسی شبانه‌روزی", "هر ۱۰ ثانیه یک فریم؛ در شب با نوردهی بلند، برق از خورشید و باتری تأمین می‌شود و هر فریم بلافاصله به ابر می‌رود.", "");
            add("showreel-step", "تدوین و تحویل", "فریم‌ها به تایم‌لپس سینمایی تبدیل می‌شود؛ خروجی 4K همراه با آرشیو کامل فریم‌ها تحویل داده می‌شود.", "");

            add("feature", "مقاوم در هر آب‌وهوا", "محفظه‌ی IP66 با کنترل دمای داخلی، عکاسی را در باران، گردوغبار کارگاه، برف و گرمای ۶۰ درجه ادامه می‌دهد. حسگر دما و رطوبت وضعیت دستگاه را لحظه‌ای گزارش می‌کند.", "shield");
            add("feature", "پایش آنلاین پیشرفت", "هر فریم بلافاصله در پنل ابری؛ از هر جا که هستید پروژه را ببینید و لینک گزارش را برای کارفرما بفرستید.", "monitor");
            add("feature", "انرژی مستقل", "پنل خورشیدی و باتری لیتیوم؛ بدون نیاز به برق سایت و بدون سیم‌کشی در محیط کارگاه.", "sun");
            add("feature", "سرور PTZ اختیاری", "با سرور چرخشی، علاوه بر قاب ثابت تایم‌لپس، دید ۳۶۰ درجه از کل سایت هم ثبت می‌شود.", "rotate");
            add("feature", "آرشیو کامل و امن", "همه‌ی فریم‌ها با تاریخ و ساعت دقیق نگه‌داری می‌شوند؛ برای گزارش، بیمه و مستندسازی حقوقی.", "database");
            add("feature", "خروجی سینمایی 4K", "تدوین حرفه‌ای، اصلاح رنگ و موزیک اختصاصی؛ فیلمی که ارزش برند ساختمانی شما را نشان می‌دهد.", "film");

            // specs are stored as: Title = label, Body = value, IconKey = group name.
            map["spec"] = new List<ContentItem>();
            Action<string, string, string> spec = (group, label, value) =>
            {
                map["spec"].Add(new ContentItem { Id = ++id, Section = "spec", Title = label, Body = value, IconKey = group, SortOrder = map["spec"].Count + 1, IsVisible = true });
            };
            spec("دوربین و اپتیک", "دوربین", "DSLR با سنسور APS-C یا فول‌فریم");
            spec("دوربین و اپتیک", "لنز", "تعویض‌پذیر؛ معمولاً ۱۶ تا ۵۰ میلی‌متر");
            spec("دوربین و اپتیک", "کیفیت فریم", "RAW + JPEG تا ۲۴ مگاپیکسل");
            spec("دوربین و اپتیک", "خروجی ویدیو", "تایم‌لپس 4K با تدوین و اصلاح رنگ");
            spec("دوربین و اپتیک", "عکاسی شب", "نوردهی بلند خودکار تا ۳۰ ثانیه");
            spec("محفظه و دکل", "استاندارد محفظه", "IP66 — ضد گردوغبار و باران");
            spec("محفظه و دکل", "محدوده‌ی دما", "۳۰- تا ۶۰+ درجه‌ی سانتی‌گراد");
            spec("محفظه و دکل", "دکل", "فولاد گالوانیزه، ۶ تا ۱۲ متر");
            spec("محفظه و دکل", "مهار", "پایه بتنی یا بست بام، ضد ارتعاش");
            spec("محفظه و دکل", "پنجره‌ی لنز", "شیشه‌ی پوشش UV با پوشش ضدبخار");
            spec("توان و ارتباطات", "پنل خورشیدی", "۱۰۰ وات مونوکریستال");
            spec("توان و ارتباطات", "باتری", "لیتیوم ۴۰ آمپرساعت با BMS");
            spec("توان و ارتباطات", "پشتیبان برق", "رله‌ی برق شهری (اختیاری)");
            spec("توان و ارتباطات", "شبکه", "4G LTE یا وای‌فای، آنتن بیرونی");
            spec("توان و ارتباطات", "مصرف میانگین", "حدود ۱۲ وات");
            spec("نرم‌افزار و سرویس", "بازه‌ی عکاسی", "از ۵ ثانیه تا ۵ دقیقه، برنامه‌پذیر");
            spec("نرم‌افزار و سرویس", "پنل ابری", "مشاهده‌ی آنلاین فریم‌ها و وضعیت");
            spec("نرم‌افزار و سرویس", "پشتیبانی", "بازدید دوره‌ای و پایش از راه دور");
            spec("نرم‌افزار و سرویس", "تحویل نهایی", "فیلم 4K + آرشیو کامل فریم‌ها");
            spec("نرم‌افزار و سرویس", "راه‌اندازی", "نصب و تنظیم در یک روز کاری");

            add("app-keyword", "برج‌های مسکونی", "", "");
            add("app-keyword", "پل‌ها و تونل‌ها", "", "");
            add("app-keyword", "سدها", "", "");
            add("app-keyword", "پالایشگاه‌ها", "", "");
            add("app-keyword", "نیروگاه‌ها", "", "");
            add("app-keyword", "کارخانه‌ها", "", "");
            add("app-keyword", "بزرگراه‌ها", "", "");
            add("app-keyword", "استادیوم‌ها", "", "");
            add("app-keyword", "فرودگاه‌ها", "", "");
            add("app-keyword", "سکوهای نفتی", "", "");

            add("usecase", "گزارش پیشرفت به کارفرما", "هر هفته یک لینک تایم‌لپس به‌روز؛ جلسات ستاد پروژه با تصویر برگزار می‌شود، نه با حدس و حرف.", "report");
            add("usecase", "مستند قراردادی و بیمه", "آرشیو زمان‌دار فریم‌ها مرجع حل اختلاف، بیمه و بازرسی است؛ تاریخ و ساعت هر فریم ثبت شده.", "insurance");
            add("usecase", "برند و بازاریابی", "فیلم ساخت پروژه‌ی شما، قوی‌ترین محتوای شبکه‌های اجتماعی و پیشنهادهای فروش است.", "brand");

            add("faq", "آیا دستگاه به برق سایت نیاز دارد؟", "خیر. برق دستگاه از پنل خورشیدی و باتری لیتیومی تأمین می‌شود. اگر سایت شما برق شهری در دسترس داشته باشد، رله‌ی هوشمند به‌عنوان پشتیبان اضافه می‌شود.", "");
            add("faq", "حداقل مدت اجاره یا خرید چقدر است؟", "برای رسیدن به خروجی روان تایم‌لپس، حداقل ۳ ماه ثبت پیشنهاد می‌شود. قراردادها ماهانه یا تا پایان پروژه تنظیم می‌شوند و امکان خرید دائمی دستگاه هم وجود دارد.", "");
            add("faq", "اگر دستگاه سرقت یا آسیب ببیند چه می‌شود؟", "هیچ فریمی از دست نمی‌رود؛ هر فریم بلافاصله بعد از عکاسی به فضای ابری منتقل می‌شود. برای خود دستگاه نیز در قرارداد، پوشش آسیب و جایگزینی پیش‌بینی می‌شود.", "");
            add("faq", "عکاسی در شب چطور انجام می‌شود؟", "در شب، نرم‌افزار به‌صورت خودکار به نوردهی بلند (تا ۳۰ ثانیه) و ISO مناسب سوییچ می‌کند. نتیجه، فریم‌های تمیز و بدون نویز از پروژه‌ی روشن‌شده است.", "");
            add("faq", "خروجی نهایی چه چیزی تحویل داده می‌شود؟", "یک فیلم تایم‌لپس 4K با تدوین، اصلاح رنگ و موزیک اختصاصی، به‌همراه آرشیو کامل فریم‌ها با تاریخ و ساعت دقیق و مجوز استفاده برای برند شما.", "");

            return map;
        }
    }

    public static class Fa
    {
        private static readonly string[] Digits = { "۰", "۱", "۲", "۳", "۴", "۵", "۶", "۷", "۸", "۹" };

        public static string Num(long value)
        {
            var s = value.ToString("N0");
            var sb = new StringBuilder(s.Length);
            foreach (var c in s)
                sb.Append(c >= '0' && c <= '9' ? Digits[c - '0'] : c == ',' ? "٬" : c.ToString());
            return sb.ToString();
        }
    }
}
