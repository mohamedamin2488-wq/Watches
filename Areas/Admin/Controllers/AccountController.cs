using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Watches.Areas.Admin.ViewModels;
using Watches.Data;
using Watches.Models;

using static Watches.Areas.Admin.Localization.AdminLang;

namespace Watches.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AccountController : Controller
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly StoreDbContext _context;

        public AccountController(
            SignInManager<IdentityUser> signInManager,
            UserManager<IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager,
            StoreDbContext context)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        // ---------------- Login ----------------

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByNameAsync(model.UserName);

            if (user == null)
            {
                ModelState.AddModelError("", T("Username does not exist."));
                return View(model);
            }

            // blocked from Admin > Users
            if (await _userManager.IsLockedOutAsync(user))
            {
                ModelState.AddModelError("", T("This account is blocked. Ask an admin to unblock it."));
                return View(model);
            }

            var passwordCorrect = await _userManager.CheckPasswordAsync(
                user, model.Password);

            if (!passwordCorrect)
            {
                ModelState.AddModelError("", T("Password is incorrect."));
                return View(model);
            }

            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");

            if (!isAdmin)
            {
                ModelState.AddModelError("", T("This account does not have Admin permission."));
                return View(model);
            }

            await _signInManager.SignInAsync(user, model.RememberMe);

            // go back to the page that asked for login (only inside this site)
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index", "Home", new { area = "Admin" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            TempData["AuthMessage"] = T("You have been signed out.");

            return RedirectToAction(
                "Login",
                "Account",
                new { area = "Admin" });
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return RedirectToAction("Show", "Errors", new { area = "Admin", code = 403 });
        }

        // ---------------- Forgot Password ----------------
        // There is no email server, so the request goes to the admins'
        // Webmail; an admin then sets a new password from Users > Edit.

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var input = model.UserNameOrEmail.Trim();
            var user = await _userManager.FindByNameAsync(input)
                       ?? await _userManager.FindByEmailAsync(input);

            if (user != null)
            {
                var subject = $"Password reset request: {user.UserName}";

                // one request per account every 10 minutes is enough
                var since = DateTime.Now.AddMinutes(-10);
                var recent = await _context.ContactMessages
                    .AnyAsync(m => m.Subject == subject && m.CreatedAt >= since);

                if (!recent)
                {
                    _context.ContactMessages.Add(new ContactMessage
                    {
                        Name = user.UserName ?? input,
                        Email = user.Email,
                        Phone = user.PhoneNumber,
                        Subject = subject,
                        Body = $"The user \"{user.UserName}\" asked for a password reset from the Forgot Password page."
                               + (string.IsNullOrWhiteSpace(model.Note) ? "" : $"\n\nTheir message:\n{model.Note.Trim()}")
                               + "\n\nTo reset it: Admin > Users > Edit this user > type a new password.",
                        CreatedAt = DateTime.Now
                    });
                    await _context.SaveChangesAsync();
                }
            }

            // Same answer whether the account exists or not
            // (so this page cannot be used to find valid usernames).
            ViewData["Sent"] = true;
            return View(new ForgotPasswordViewModel());
        }
    }
}
