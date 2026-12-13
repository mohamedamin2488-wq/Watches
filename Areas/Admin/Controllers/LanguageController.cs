using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Watches.Areas.Admin.Localization;

using static Watches.Areas.Admin.Localization.AdminLang;

namespace Watches.Areas.Admin.Controllers
{
    // Switches the dashboard between English and Arabic (kept in a cookie for a year).
    [Area("Admin")]
    [AllowAnonymous]
    public class LanguageController : Controller
    {
        private readonly IWebHostEnvironment _env;

        public LanguageController(IWebHostEnvironment env)
        {
            _env = env;
        }

        [HttpGet]
        public IActionResult Set(string lang, string? returnUrl = null)
        {
            var value = lang == "ar" ? "ar" : "en";

            Response.Cookies.Append(AdminLang.Cookie, value, new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                Path = "/"
            });

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }
            return RedirectToAction("Index", "Home", new { area = "Admin" });
        }

        // Development helper: English texts shown so far that have no Arabic text yet.
        [HttpGet]
        public IActionResult Missing()
        {
            if (!_env.IsDevelopment()) return NotFound();
            return Content(string.Join("\n", AdminLang.Missing.Keys.OrderBy(k => k)));
        }
    }
}
