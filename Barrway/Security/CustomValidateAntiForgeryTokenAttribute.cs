using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;

namespace Barrway.Security
{
    public class RedirectAntiforgeryValidationFailedAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            // Validate the anti-forgery token
            try
            {
                AntiForgery.Validate();
            }
            catch (HttpAntiForgeryException)
            {
                // Redirect to the desired URL on anti-forgery validation failure
                var baseUrl = string.Format("{0}://{1}/{2}", HttpContext.Current.Request.Url.Scheme, HttpContext.Current.Request.Url.Authority, $"/");
                filterContext.Result = new RedirectResult(baseUrl+ "/account/sessionerror");
            }

            base.OnActionExecuting(filterContext);
        }
    }
}