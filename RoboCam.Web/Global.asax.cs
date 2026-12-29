using System;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using RoboCam.Web.Infrastructure;

namespace RoboCam.Web
{
    public class MvcApplication : HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);

            try
            {
                Database.EnsureReady();
            }
            catch (Exception ex)
            {
                // SQLite is optional for rendering; forms degrade gracefully.
                System.Diagnostics.Trace.TraceWarning("Database init skipped: " + ex.Message);
            }
        }
    }
}
