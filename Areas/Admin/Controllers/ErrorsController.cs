using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

using static Watches.Areas.Admin.Localization.AdminLang;

namespace Watches.Areas.Admin.Controllers
{
    // Error pages for the dashboard. Program.cs sends 404 / 500 … here for
    // every /Admin URL.
    [Area("Admin")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class ErrorsController : Controller
    {
        private readonly ILogger<ErrorsController> _logger;

        public ErrorsController(ILogger<ErrorsController> logger)
        {
            _logger = logger;
        }

        [Route("Admin/Errors/{code:int}")]
        public IActionResult Show(int code)
        {
            if (code < 400 || code > 599) code = 404;

            // log real server errors (not when the page is just previewed)
            var error = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
            if (error != null)
            {
                _logger.LogError(error.Error, "Unhandled error on {Path}", error.Path);
            }

            Response.StatusCode = code;
            ViewData["Code"] = code;
            ViewData["Title"] = code switch
            {
                404 => T("Page not found"),
                403 => T("Access denied"),
                500 => T("Server error"),
                _ => T("Error code {0}", code)
            };

            return View("Error");
        }
    }
}
