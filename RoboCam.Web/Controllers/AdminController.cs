using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Mvc;
using RoboCam.Web.Infrastructure;
using RoboCam.Web.Models;

namespace RoboCam.Web.Controllers
{
    public class AdminController : Controller
    {
        private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        // ---------- auth ----------

        [HttpGet]
        public ActionResult Login(string returnUrl)
        {
            if (AdminAuth.IsAuthenticated(HttpContext)) return Redirect(ToDashboard());
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string password, string returnUrl)
        {
            if (AdminAuth.Verify(password))
            {
                AdminAuth.SignIn(Response);
                var target = Url.IsLocalUrl(returnUrl) && returnUrl.StartsWith("/") ? returnUrl : ToDashboard();
                return Redirect(target);
            }
            ViewBag.ReturnUrl = returnUrl;
            ModelState.AddModelError("", "رمز عبور نادرست است.");
            return View();
        }

        public ActionResult Logout()
        {
            AdminAuth.SignOut(Response);
            return RedirectToAction("Login");
        }

        // ---------- dashboard ----------

        [AdminAuthorize]
        public ActionResult Index()
        {
            try
            {
                Database.EnsureReady();
            }
            catch (Exception) { /* keep the dashboard usable even without DB */ }
            return View();
        }

        // ---------- site settings (single texts) ----------

        [AdminAuthorize]
        [HttpGet]
        public ActionResult Settings()
        {
            var settings = LoadSettings();
            return View(settings);
        }

        [AdminAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Settings(FormCollection form)
        {
            var values = new Dictionary<string, string>();
            foreach (var key in DefaultContent.Settings.Keys)
            {
                var posted = form["s_" + key];
                if (posted != null) values[key] = posted.Trim();
            }
            Database.SaveSettings(values);
            TempData["toast"] = "تنظیمات با موفقیت ذخیره شد.";
            return RedirectToAction("Settings");
        }

        // ---------- list content (repeated texts) ----------

        [AdminAuthorize]
        [HttpGet]
        public ActionResult Content()
        {
            Database.EnsureReady();
            var map = Database.GetContent();
            return View(map);
        }

        [AdminAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveItem(int id, string title, string body, int sortOrder, bool isVisible)
        {
            var map = Database.GetContent();
            foreach (var list in map.Values)
            {
                var item = list.FirstOrDefault(x => x.Id == id);
                if (item == null) continue;
                item.Title = (title ?? "").Trim();
                item.Body = body;
                item.SortOrder = sortOrder;
                item.IsVisible = isVisible;
                Database.SaveContentItem(item);
                break;
            }
            TempData["toast"] = "مورد ذخیره شد.";
            return RedirectToAction("Content");
        }

        [AdminAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddItem(string section, string title, string body, string icon)
        {
            if (!string.IsNullOrEmpty(section) && !string.IsNullOrEmpty(title))
            {
                var map = Database.GetContent();
                List<ContentItem> list;
                map.TryGetValue(section, out list);
                Database.AddContentItem(new ContentItem
                {
                    Section = section,
                    Title = title.Trim(),
                    Body = body,
                    IconKey = icon,
                    SortOrder = (list == null ? 0 : list.Count) + 1,
                    IsVisible = true
                });
                TempData["toast"] = "مورد جدید اضافه شد.";
            }
            return RedirectToAction("Content");
        }

        [AdminAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteItem(int id)
        {
            Database.DeleteContentItem(id);
            TempData["toast"] = "مورد حذف شد.";
            return RedirectToAction("Content");
        }

        // ---------- specs (grouped label/value rows) ----------

        [AdminAuthorize]
        [HttpGet]
        public ActionResult Specs()
        {
            Database.EnsureReady();
            var map = Database.GetContent();
            List<ContentItem> all;
            map.TryGetValue("spec", out all);
            ViewBag.Groups = GroupSpecs(all ?? new List<ContentItem>());
            return View(all ?? new List<ContentItem>());
        }

        [AdminAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveSpec(int index, string newTitle, string oldTitle, string rows)
        {
            var title = (string.IsNullOrEmpty(newTitle) ? oldTitle : newTitle).Trim();
            var parsed = new List<KeyValuePair<string, string>>();
            foreach (var line in (rows ?? "").Split('\n'))
            {
                var trimmed = line.Trim().TrimEnd('\r');
                if (trimmed.Length == 0) continue;
                var sep = trimmed.IndexOf('|');
                var label = sep < 0 ? trimmed : trimmed.Substring(0, sep).Trim();
                var value = sep < 0 ? "" : trimmed.Substring(sep + 1).Trim();
                parsed.Add(new KeyValuePair<string, string>(label, value));
            }
            Database.ReplaceSpecGroup((oldTitle ?? "").Trim(), title, parsed);
            TempData["toast"] = "گروه مشخصات ذخیره شد.";
            return RedirectToAction("Specs");
        }

        private static List<KeyValuePair<string, List<ContentItem>>> GroupSpecs(List<ContentItem> all)
        {
            var groups = new List<KeyValuePair<string, List<ContentItem>>>();
            var order = new List<string>();
            foreach (var item in all)
            {
                if (!order.Contains(item.IconKey)) order.Add(item.IconKey);
            }
            foreach (var g in order)
            {
                groups.Add(new KeyValuePair<string, List<ContentItem>>(g, all.Where(x => x.IconKey == g).ToList()));
            }
            return groups;
        }

        // ---------- projects (with photo upload) ----------

        [AdminAuthorize]
        [HttpGet]
        public ActionResult Projects()
        {
            Database.EnsureReady();
            return View(Database.GetProjects(false));
        }

        [AdminAuthorize]
        [HttpGet]
        public ActionResult ProjectEdit(int id)
        {
            Database.EnsureReady();
            var model = id == 0 ? new ProjectItem { Id = 0, ImageKey = "tower", IsVisible = true } : Database.GetProject(id);
            if (model == null) return HttpNotFound();
            return View(model);
        }

        [AdminAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ProjectEdit(ProjectItem model, HttpPostedFileBase photo, bool removePhoto = false)
        {
            if (model == null || string.IsNullOrEmpty(model.Title))
            {
                ModelState.AddModelError("", "عنوان پروژه الزامی است.");
            }
            if (photo != null && photo.ContentLength > 0 && photo.ContentLength > 8 * 1024 * 1024)
            {
                ModelState.AddModelError("", "حجم تصویر باید کمتر از ۸ مگابایت باشد.");
            }

            if (!ModelState.IsValid)
            {
                return View(model ?? new ProjectItem { Id = 0 });
            }

            var isNew = model.Id == 0;
            if (photo != null && photo.ContentLength > 0)
            {
                model.ImagePath = SaveImage(photo);
            }
            else if (removePhoto)
            {
                DeleteImageFile(model.ImagePath);
                model.ImagePath = null;
            }
            else if (!isNew)
            {
                var original = Database.GetProject(model.Id);
                if (original != null) model.ImagePath = original.ImagePath;
            }

            Database.SaveProject(model);
            TempData["toast"] = isNew ? "پروژه‌ی جدید اضافه شد." : "پروژه ذخیره شد.";
            return RedirectToAction("Projects");
        }

        [AdminAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ProjectDelete(int id)
        {
            var p = Database.GetProject(id);
            if (p != null)
            {
                DeleteImageFile(p.ImagePath);
                Database.DeleteProject(id);
            }
            TempData["toast"] = "پروژه حذف شد.";
            return RedirectToAction("Projects");
        }

        // ---------- leads ----------

        [AdminAuthorize]
        [HttpGet]
        public ActionResult Leads()
        {
            Database.EnsureReady();
            return View(Database.GetLeads());
        }

        [AdminAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LeadDelete(int id)
        {
            Database.DeleteLead(id);
            return RedirectToAction("Leads");
        }

        [AdminAuthorize]
        [HttpGet]
        public ActionResult LeadsCsv()
        {
            var leads = Database.GetLeads();
            var sb = new StringBuilder();
            sb.AppendLine("نام,تلفن,مجموعه,نوع پروژه,پیام,تاریخ");
            foreach (var l in leads)
            {
                sb.AppendLine(string.Join(",",
                    Csv(l.FullName), Csv(l.Phone), Csv(l.Company), Csv(l.ProjectType), Csv(l.Message), Csv(l.CreatedAt)));
            }
            // UTF-8 BOM so Excel opens Persian correctly
            return File(new UTF8Encoding(true).GetBytes(sb.ToString()), "text/csv", "robocam-leads.csv");
        }

        private static string Csv(string v)
        {
            v = v ?? "";
            return "\"" + v.Replace("\"", "\"\"") + "\"";
        }

        // ---------- helpers ----------

        private Dictionary<string, string> LoadSettings()
        {
            try { return Database.GetSettings(); }
            catch (Exception) { return new Dictionary<string, string>(); }
        }

        private static string ToDashboard()
        {
            return "/Admin";
        }

        private string SaveImage(HttpPostedFileBase photo)
        {
            var ext = Path.GetExtension(photo.FileName ?? "").ToLowerInvariant();
            if (!ImageExtensions.Contains(ext))
            {
                ext = ".jpg"; // fallback; validation on the form still guides the user
            }
            var dir = Server.MapPath("~/Content/uploads");
            if (!Directory.Exists(dir)) { Directory.CreateDirectory(dir); }
            var fileName = Guid.NewGuid().ToString("N") + ext;
            photo.SaveAs(Path.Combine(dir, fileName));
            return "~/Content/uploads/" + fileName;
        }

        private void DeleteImageFile(string virtualPath)
        {
            if (string.IsNullOrEmpty(virtualPath)) return;
            try
            {
                var physical = Server.MapPath(virtualPath);
                if (System.IO.File.Exists(physical)) { System.IO.File.Delete(physical); }
            }
            catch (Exception) { /* never block record deletion on file cleanup */ }
        }
    }
}
