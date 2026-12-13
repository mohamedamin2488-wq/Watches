using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Watches.Areas.Admin.ViewModels;

using static Watches.Areas.Admin.Localization.AdminLang;

namespace Watches.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class SettingsController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;

        public SettingsController(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            return View(await BuildAsync(user, "profile"));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile([Bind(Prefix = "Profile")] ProfileSettingsModel input)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            // only validate the profile form
            foreach (var key in ModelState.Keys.Where(k => !k.StartsWith("Profile")).ToList())
                ModelState.Remove(key);

            if (ModelState.IsValid)
            {
                var newName = input.UserName.Trim();
                if (!string.Equals(user.UserName, newName, StringComparison.Ordinal))
                {
                    var taken = await _userManager.FindByNameAsync(newName);
                    if (taken != null && taken.Id != user.Id)
                    {
                        ModelState.AddModelError("Profile.UserName", T("This username is already used by another account"));
                    }
                    else
                    {
                        AddErrors(await _userManager.SetUserNameAsync(user, newName), "Profile.UserName");
                    }
                }

                var email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email.Trim();
                if (ModelState.IsValid && user.Email != email)
                {
                    AddErrors(await _userManager.SetEmailAsync(user, email), "Profile.Email");
                }

                var phone = string.IsNullOrWhiteSpace(input.PhoneNumber) ? null : input.PhoneNumber.Trim();
                if (ModelState.IsValid && user.PhoneNumber != phone)
                {
                    AddErrors(await _userManager.SetPhoneNumberAsync(user, phone), "Profile.PhoneNumber");
                }

                if (ModelState.IsValid)
                {
                    // keep the login cookie in sync with the new name
                    await _signInManager.RefreshSignInAsync(user);
                    TempData["Toast"] = T("Profile saved");
                    return Redirect(Url.Action(nameof(Index))! + "#profile");
                }
            }

            var model = await BuildAsync(user, "profile");
            model.Profile = input;
            return View(nameof(Index), model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Password([Bind(Prefix = "Password")] PasswordSettingsModel input)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            foreach (var key in ModelState.Keys.Where(k => !k.StartsWith("Password")).ToList())
                ModelState.Remove(key);

            if (ModelState.IsValid)
            {
                var result = await _userManager.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
                if (result.Succeeded)
                {
                    await _signInManager.RefreshSignInAsync(user);
                    TempData["Toast"] = T("Password changed");
                    return Redirect(Url.Action(nameof(Index))! + "#security");
                }

                foreach (var e in result.Errors)
                {
                    var key = e.Code == "PasswordMismatch" ? "Password.CurrentPassword" : "Password.NewPassword";
                    var msg = e.Code == "PasswordMismatch" ? T("The current password is incorrect") : e.Description;
                    ModelState.AddModelError(key, msg);
                }
            }

            var model = await BuildAsync(user, "security");
            return View(nameof(Index), model);
        }

        private async Task<SettingsViewModel> BuildAsync(IdentityUser user, string section)
        {
            return new SettingsViewModel
            {
                ActiveSection = section,
                UserId = user.Id,
                Roles = await _userManager.GetRolesAsync(user),
                UsersCount = _userManager.Users.Count(),
                Profile = new ProfileSettingsModel
                {
                    UserName = user.UserName ?? "",
                    Email = user.Email,
                    PhoneNumber = user.PhoneNumber
                }
            };
        }

        private void AddErrors(IdentityResult result, string key)
        {
            foreach (var e in result.Errors)
                ModelState.AddModelError(key, e.Description);
        }
    }
}
