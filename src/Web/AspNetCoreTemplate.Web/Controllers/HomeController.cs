namespace AspNetCoreTemplate.Web.Controllers
{
    using System.Diagnostics;

    using AspNetCoreTemplate.Web.ViewModels;

    using Microsoft.AspNetCore.Mvc;

    public class HomeController : BaseController
    {
        public IActionResult Index()
        {
            return this.View();
        }

        public IActionResult Privacy()
        {
            return this.View();
        }

        // The exception handler re-executes the failed request here with its original method, so this also runs for
        // a POST without an antiforgery token (for example a webhook), which would be answered with 400 instead of 500.
        [IgnoreAntiforgeryToken]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return this.View(
                new ErrorViewModel { RequestId = Activity.Current?.Id ?? this.HttpContext.TraceIdentifier });
        }

        // Status code pages re-execute the original request here, so this also runs for a POST to a missing page,
        // which has no antiforgery token. The original status code (for example 404) is kept.
        [IgnoreAntiforgeryToken]
        public IActionResult HandleError(int code)
        {
            return this.View(new HandleErrorViewModel { ErrorCode = code });
        }
    }
}
