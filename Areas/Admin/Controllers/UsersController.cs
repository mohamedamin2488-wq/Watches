using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Watches.Areas.Admin.ViewModels;

using static Watches.Areas.Admin.Localization.AdminLang;

namespace Watches.Areas.Admin.Controllers
{
    // Dashboard accounts. Only users in the Admin role can sign in to the dashboard.
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private const string AdminRole = "Admin";

        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly SignInManager<IdentityUser> _signInManager;

        public UsersController(UserManager<IdentityUser> userManager, RoleManager<IdentityRole> roleManager,
                               SignInManager<IdentityUser> signInManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _signInManager = signInManager;
        }

        // GET: Admin/Users
        public async Task<IActionResult> Index(string? q)
        {
            var query = _userManager.Users.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                query = query.Where(u => (u.UserName ?? "").Contains(term) || (u.Email ?? "").Contains(term));
            }

            var users = await query.OrderBy(u => u.UserName).ToListAsync();
            var me = _userManager.GetUserId(User);
            var now = DateTimeOffset.UtcNow;

            var rows = new List<UserRow>();
            foreach (var u in users)
            {
                rows.Add(new UserRow
                {
                    Id = u.Id,
                    UserName = u.UserName ?? "",
                    Email = u.Email,
                    Phone = u.PhoneNumber,
                    Roles = (await _userManager.GetRolesAsync(u)).ToList(),
                    IsMe = u.Id == me,
                    Locked = u.LockoutEnd != null && u.LockoutEnd > now
                });
            }

            ViewBag.Q = q;
            ViewBag.Total = await _userManager.Users.CountAsync();
            return View(rows);
        }

        // GET: Admin/Users/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View(new CreateUserViewModel());
        }

        // POST: Admin/Users/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateUserViewModel model)
        {
            model.UserName = model.UserName?.Trim() ?? "";
            model.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();

            if (ModelState.IsValid && await _userManager.FindByNameAsync(model.UserName) != null)
                ModelState.AddModelError(nameof(model.UserName), T("This username is already taken"));

            if (ModelState.IsValid && model.Email != null && await _userManager.FindByEmailAsync(model.Email) != null)
                ModelState.AddModelError(nameof(model.Email), T("This email is already used by another account"));

            if (!ModelState.IsValid)
                return View(model);

            var user = new IdentityUser { UserName = model.UserName, Email = model.Email };
            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
                return View(model);
            }

            if (!await _roleManager.RoleExistsAsync(AdminRole))
                await _roleManager.CreateAsync(new IdentityRole(AdminRole));
            await _userManager.AddToRoleAsync(user, AdminRole);

            TempData["Toast"] = T("Account \"{0}\" was created. They can sign in now.", user.UserName);
            return RedirectToAction(nameof(Index));
        }

        // GET: Admin/Users/Edit/id
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var user = await _userManager.FindByIdAsync(id ?? "");
            if (user == null) return NotFound();

            var model = new EditUserViewModel { Id = user.Id, UserName = user.UserName ?? "", Email = user.Email };
            await FillInfo(model, user);
            return View(model);
        }

        // POST: Admin/Users/Edit/id
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditUserViewModel model)
        {
            var user = await _userManager.FindByIdAsync(model.Id ?? "");
            if (user == null) return NotFound();

            model.UserName = model.UserName?.Trim() ?? "";
            model.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
            if (string.IsNullOrEmpty(model.Password))
            {
                // no new password: ignore the confirm box
                ModelState.Remove(nameof(model.ConfirmPassword));
                model.ConfirmPassword = null;
            }

            if (ModelState.IsValid)
            {
                var sameName = await _userManager.FindByNameAsync(model.UserName);
                if (sameName != null && sameName.Id != user.Id)
                    ModelState.AddModelError(nameof(model.UserName), T("This username is already taken"));

                if (model.Email != null)
                {
                    var sameEmail = await _userManager.FindByEmailAsync(model.Email);
                    if (sameEmail != null && sameEmail.Id != user.Id)
                        ModelState.AddModelError(nameof(model.Email), T("This email is already used by another account"));
                }
            }

            if (!ModelState.IsValid)
            {
                await FillInfo(model, user);
                return View(model);
            }

            user.UserName = model.UserName;
            user.Email = model.Email;
            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded && !string.IsNullOrEmpty(model.Password))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                result = await _userManager.ResetPasswordAsync(user, token, model.Password);
            }

            if (!result.Succeeded)
            {
                foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
                await FillInfo(model, user);
                return View(model);
            }

            // editing your own account: keep you signed in with the new details
            if (user.Id == _userManager.GetUserId(User))
                await _signInManager.RefreshSignInAsync(user);

            TempData["Toast"] = string.IsNullOrEmpty(model.Password)
                ? T("Account \"{0}\" was saved.", user.UserName)
                : T("Account \"{0}\" was saved with the new password.", user.UserName);
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Users/Lock/id – block / allow sign-in
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Lock(string id, bool unlock = false)
        {
            var user = await _userManager.FindByIdAsync(id ?? "");
            if (user == null) return NotFound();

            if (user.Id == _userManager.GetUserId(User))
            {
                TempData["Error"] = T("You can't block your own account.");
                return RedirectToAction(nameof(Index));
            }

            if (unlock)
            {
                await _userManager.SetLockoutEndDateAsync(user, null);
                await _userManager.ResetAccessFailedCountAsync(user);
                TempData["Toast"] = T("\"{0}\" can sign in again.", user.UserName);
            }
            else
            {
                await _userManager.SetLockoutEnabledAsync(user, true);
                await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
                await _userManager.UpdateSecurityStampAsync(user); // ends their open sessions at the next security check
                TempData["Toast"] = T("\"{0}\" is blocked and can't sign in.", user.UserName);
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Users/Delete/id
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            if (id == _userManager.GetUserId(User))
            {
                TempData["Error"] = T("You can't delete your own account.");
                return RedirectToAction(nameof(Index));
            }

            var user = await _userManager.FindByIdAsync(id ?? "");
            if (user == null)
            {
                TempData["Toast"] = T("That account was already deleted.");
                return RedirectToAction(nameof(Index));
            }

            if (await _userManager.IsInRoleAsync(user, AdminRole) &&
                (await _userManager.GetUsersInRoleAsync(AdminRole)).Count <= 1)
            {
                TempData["Error"] = T("This is the last admin account, so it can't be deleted.");
                return RedirectToAction(nameof(Index));
            }

            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
                TempData["Toast"] = T("Account \"{0}\" was deleted.", user.UserName);
            else
                TempData["Error"] = T("The account could not be deleted:") + " " +
                                    string.Join(" ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        private async Task FillInfo(EditUserViewModel model, IdentityUser user)
        {
            model.Roles = (await _userManager.GetRolesAsync(user)).ToList();
            model.IsAdmin = model.Roles.Contains(AdminRole);
            model.IsMe = user.Id == _userManager.GetUserId(User);
        }
    }
}
