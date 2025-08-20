using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace WhatsappHelpdesk
{
    public class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");

            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                //defaults: new { controller = "SmsController", action = "ReceiveSms", id = UrlParameter.Optional }
                defaults: new { controller = "Sms", action = "ViewInputHistory", id = UrlParameter.Optional }
            );
        }
    }
}
