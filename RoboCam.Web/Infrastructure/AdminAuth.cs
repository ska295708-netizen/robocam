using System;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Configuration;
using System.Web.Mvc;

namespace RoboCam.Web.Infrastructure
{
    /// <summary>
    /// Lightweight admin gate for a single-manager site: password lives in Web.config
    /// (appSetting AdminPassword), the auth cookie stores HMAC(password) so changing
    /// the password invalidates old sessions. Same-machine threat model, not multi-user.
    /// </summary>
    public class AdminAuthorize : AuthorizeAttribute
    {
        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            return AdminAuth.IsAuthenticated(httpContext);
        }

        /// <summary>Sliding expiration: every authenticated request re-issues the cookie,
        /// so the session stays alive as long as the panel is visited within the window.</summary>
        public override void OnAuthorization(AuthorizationContext filterContext)
        {
            base.OnAuthorization(filterContext);
            if (filterContext.HttpContext == null || filterContext.HttpContext.SkipAuthorization) return;
            if (AdminAuth.IsAuthenticated(filterContext.HttpContext))
            {
                AdminAuth.Renew(filterContext.HttpContext.Response);
            }
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            var routeValues = new System.Web.Routing.RouteValueDictionary
            {
                { "controller", "Admin" },
                { "action", "Login" },
                { "returnUrl", filterContext.HttpContext.Request.RawUrl }
            };
            filterContext.Result = new RedirectToRouteResult(routeValues);
        }
    }

    public static class AdminAuth
    {
        public const string CookieName = "robocam_admin";

        public static string Password
        {
            get
            {
                var p = WebConfigurationManager.AppSettings["AdminPassword"];
                return string.IsNullOrEmpty(p) ? "robocam-admin" : p;
            }
        }

        private static string Token(string password)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes("robocam-admin-v1|" + password));
                var sb = new StringBuilder(bytes.Length * 2);
                foreach (var b in bytes) { sb.Append(b.ToString("x2")); }
                return sb.ToString();
            }
        }

        public static bool Verify(string password)
        {
            return string.Equals(Token(password ?? ""), Token(Password), StringComparison.Ordinal);
        }

        /// <summary>Admin session window; renewed (sliding) on every authenticated request.</summary>
        private static readonly TimeSpan CookieLifetime = TimeSpan.FromDays(7);

        public static void SignIn(HttpResponseBase response)
        {
            SetAuthCookie(response);
        }

        /// <summary>Re-issues the auth cookie with a fresh expiry (same deterministic value).</summary>
        public static void Renew(HttpResponseBase response)
        {
            SetAuthCookie(response);
        }

        private static void SetAuthCookie(HttpResponseBase response)
        {
            var cookie = new HttpCookie(CookieName, Token(Password))
            {
                HttpOnly = true,
                Secure = false, // set true after enabling HTTPS on production
                SameSite = SameSiteMode.Lax,
                Expires = DateTime.Now.Add(CookieLifetime)
            };
            response.Cookies.Set(cookie);
        }

        public static void SignOut(HttpResponseBase response)
        {
            var cookie = new HttpCookie(CookieName, "") { Expires = DateTime.Now.AddDays(-1) };
            response.Cookies.Set(cookie);
        }

        public static bool IsAuthenticated(HttpContextBase httpContext)
        {
            var cookie = httpContext.Request.Cookies[CookieName];
            return cookie != null && string.Equals(cookie.Value, Token(Password), StringComparison.Ordinal);
        }
    }
}
