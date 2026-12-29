using System;
using System.Collections.Generic;
using System.Web.Mvc;
using RoboCam.Web.Infrastructure;
using RoboCam.Web.Models;

namespace RoboCam.Web.Controllers
{
    public class HomeController : Controller
    {
        public ActionResult Index()
        {
            return View(LoadContent());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult RequestQuote(QuoteForm form)
        {
            if (form == null || !ModelState.IsValid)
            {
                var errors = new List<string>();
                if (ModelState.Values != null)
                {
                    foreach (var state in ModelState.Values)
                    {
                        foreach (var error in state.Errors)
                        {
                            if (!string.IsNullOrEmpty(error.ErrorMessage))
                            {
                                errors.Add(error.ErrorMessage);
                            }
                        }
                    }
                }
                return Json(new { ok = false, errors });
            }

            try
            {
                Database.InsertLead(form);
                return Json(new { ok = true });
            }
            catch (Exception)
            {
                return Json(new { ok = false, errors = new[] { "ثبت درخواست با خطا مواجه شد؛ لطفاً تلفنی با ما تماس بگیرید." } });
            }
        }

        private static SiteContent LoadContent()
        {
            try
            {
                return new SiteContent(
                    Database.GetSettings(),
                    Database.GetContent(),
                    Database.GetProjects(true));
            }
            catch (Exception)
            {
                // The site must render even without SQLite (defaults + sample projects).
                return new SiteContent(
                    new Dictionary<string, string>(),
                    new Dictionary<string, List<ContentItem>>(),
                    SampleProjects());
            }
        }

        private static List<ProjectItem> SampleProjects()
        {
            return new List<ProjectItem>
            {
                new ProjectItem { Id = 1, Title = "برج مسکونی آسمان", Category = "ساختمانی", Location = "تهران، منطقه ۲۲", Duration = "۱۴ ماه", Frames = 105000, ImageKey = "tower", Summary = "ثبت پیوسته‌ی ساخت از پی‌ریزی تا تحویل؛ ۱۰۵ هزار فریم در چهار فصل.", SortOrder = 1, IsVisible = true },
                new ProjectItem { Id = 2, Title = "پل کابل‌نگهدار کارون", Category = "عمرانی", Location = "اهواز", Duration = "۹ ماه", Frames = 78000, ImageKey = "bridge", Summary = "عکاسی شبانه‌روزی عملیات کابل‌گذاری و عرشه‌ریزی روی رودخانه.", SortOrder = 2, IsVisible = true },
                new ProjectItem { Id = 3, Title = "پالایشگاه فاز ۱۴ پارس", Category = "صنعتی", Location = "بوشهر", Duration = "۲۰ ماه", Frames = 146000, ImageKey = "refinery", Summary = "مستندسازی پیشرفت تجهیزات در شرایط سخت آب‌وهوایی.", SortOrder = 3, IsVisible = true },
                new ProjectItem { Id = 4, Title = "نیروگاه خورشیدی مهر", Category = "انرژی", Location = "یزد", Duration = "۱۱ ماه", Frames = 80000, ImageKey = "solar", Summary = "نصب ۴۸ هزار پنل خورشیدی در یک تایم‌لپس سه‌دقیقه‌ای.", SortOrder = 4, IsVisible = true }
            };
        }
    }
}
