using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Watches.Areas.Admin.ViewModels;
using Watches.Data;
using Watches.Models;

using static Watches.Areas.Admin.Localization.AdminLang;

namespace Watches.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CategoriesController : Controller
    {
        private readonly StoreDbContext _context;

        public CategoriesController(StoreDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Categories
        public async Task<IActionResult> Index()
        {
            var rows = await _context.CategoryInfo.AsNoTracking()
                .OrderBy(c => c.CategoryName)
                .Select(c => new CategoryRow
                {
                    Id = c.CategoryId,
                    Name = c.CategoryName,
                    Products = c.Items.Count,
                    Units = c.Items.Sum(i => (int?)i.Qty) ?? 0,
                    Image = c.Items
                        .SelectMany(i => i.ItemImages)
                        .OrderBy(im => im.ImageId)
                        .Select(im => im.ImageName)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return View(rows);
        }

        // GET: Admin/Categories/Create
        public IActionResult Create()
        {
            return View("Form", new CategoryFormViewModel());
        }

        // POST: Admin/Categories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "Category")] CategoryInfo category, string? after)
        {
            category.CategoryName = category.CategoryName?.Trim() ?? "";
            await ValidateName(category);

            if (!ModelState.IsValid)
                return View("Form", new CategoryFormViewModel { Category = category });

            _context.CategoryInfo.Add(category);
            await _context.SaveChangesAsync();

            TempData["Toast"] = T("Category \"{0}\" was added.", category.CategoryName);
            return after == "product"
                ? RedirectToAction("Create", "Items", new { category = category.CategoryId })
                : RedirectToAction(nameof(Index));
        }

        // GET: Admin/Categories/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var model = await LoadForm(id);
            if (model == null) return NotFound();
            return View("Form", model);
        }

        // POST: Admin/Categories/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind(Prefix = "Category")] CategoryInfo category)
        {
            if (id != category.CategoryId) return NotFound();

            var existing = await _context.CategoryInfo.FindAsync(id);
            if (existing == null) return NotFound();

            category.CategoryName = category.CategoryName?.Trim() ?? "";
            await ValidateName(category);

            if (!ModelState.IsValid)
            {
                var model = await LoadForm(id) ?? new CategoryFormViewModel();
                model.Category = category;
                return View("Form", model);
            }

            existing.CategoryName = category.CategoryName;
            await _context.SaveChangesAsync();

            TempData["Toast"] = T("Category \"{0}\" was saved.", existing.CategoryName);
            return RedirectToAction(nameof(Index));
        }

        // GET: Admin/Categories/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var model = await LoadForm(id);
            if (model == null) return NotFound();
            return View(model);
        }

        // POST: Admin/Categories/Delete/5
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var category = await _context.CategoryInfo.FindAsync(id);
            if (category == null)
            {
                TempData["Toast"] = T("That category was already deleted.");
                return RedirectToAction(nameof(Index));
            }

            var products = await _context.ItemsInfo.CountAsync(i => i.CategoryId == id);
            if (products > 0)
            {
                TempData["Error"] = T("\"{0}\" still has {1}. Move or delete them first.", category.CategoryName, N(products, "product", "products"));
                return RedirectToAction(nameof(Delete), new { id });
            }

            _context.CategoryInfo.Remove(category);
            await _context.SaveChangesAsync();

            TempData["Toast"] = T("Category \"{0}\" was deleted.", category.CategoryName);
            return RedirectToAction(nameof(Index));
        }

        // ------------------------------------------------------------------
        private async Task ValidateName(CategoryInfo category)
        {
            if (category.CategoryName.Length > 60)
                ModelState.AddModelError("Category.CategoryName", T("Keep the name under 60 characters"));

            if (!string.IsNullOrEmpty(category.CategoryName) &&
                await _context.CategoryInfo.AnyAsync(c => c.CategoryId != category.CategoryId &&
                                                          c.CategoryName == category.CategoryName))
                ModelState.AddModelError("Category.CategoryName", T("A category with this name already exists"));
        }

        private async Task<CategoryFormViewModel?> LoadForm(int id)
        {
            var category = await _context.CategoryInfo.AsNoTracking().FirstOrDefaultAsync(c => c.CategoryId == id);
            if (category == null) return null;

            return new CategoryFormViewModel
            {
                Category = category,
                Products = await _context.ItemsInfo.CountAsync(i => i.CategoryId == id),
                SampleProducts = await _context.ItemsInfo.AsNoTracking()
                    .Include(i => i.ItemImages)
                    .Where(i => i.CategoryId == id)
                    .OrderByDescending(i => i.ItemId)
                    .Take(6)
                    .ToListAsync()
            };
        }
    }
}
