using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Watches.Areas.Admin.ViewModels;
using Watches.Data;
using Watches.Models;
using Watches.Services;

using static Watches.Areas.Admin.Localization.AdminLang;

namespace Watches.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ItemsController : Controller
    {
        private const string ImageFolder = "Items";
        private const int MaxImagesPerUpload = 10;

        private readonly StoreDbContext _context;
        private readonly ImageStorage _images;

        public ItemsController(StoreDbContext context, ImageStorage images)
        {
            _context = context;
            _images = images;
        }

        // GET: Admin/Items
        public async Task<IActionResult> Index(string? q, int? category, string? stock, string sort = "newest", int page = 1)
        {
            var query = _context.ItemsInfo.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                query = int.TryParse(term.TrimStart('#'), out var id)
                    ? query.Where(i => i.ItemId == id || i.ItemName.Contains(term))
                    : query.Where(i => i.ItemName.Contains(term) || i.Category.CategoryName.Contains(term));
            }

            if (category is > 0)
                query = query.Where(i => i.CategoryId == category);

            query = stock switch
            {
                "out" => query.Where(i => i.Qty <= 0),
                "low" => query.Where(i => i.Qty > 0 && i.Qty <= AdminUi.LowStock),
                "in" => query.Where(i => i.Qty > AdminUi.LowStock),
                "alert" => query.Where(i => i.Qty <= AdminUi.LowStock),
                "noimg" => query.Where(i => !i.ItemImages.Any()),
                _ => query
            };

            query = sort switch
            {
                "name" => query.OrderBy(i => i.ItemName),
                "price-asc" => query.OrderBy(i => i.SalesPrice),
                "price-desc" => query.OrderByDescending(i => i.SalesPrice),
                "stock-asc" => query.OrderBy(i => i.Qty),
                "stock-desc" => query.OrderByDescending(i => i.Qty),
                _ => query.OrderByDescending(i => i.ItemId)
            };

            var total = await query.CountAsync();
            var pager = PagerModel.Create(total, page, new()
            {
                ["q"] = q, ["category"] = category?.ToString(), ["stock"] = stock, ["sort"] = sort
            });

            var rows = await query
                .Skip((pager.Page - 1) * pager.PageSize)
                .Take(pager.PageSize)
                .Select(i => new ProductRow
                {
                    Id = i.ItemId,
                    Name = i.ItemName,
                    Category = i.Category.CategoryName,
                    Price = i.SalesPrice,
                    Qty = i.Qty,
                    Image = i.ItemImages.OrderBy(im => im.ImageId).Select(im => im.ImageName).FirstOrDefault(),
                    ImageCount = i.ItemImages.Count,
                    Sold = i.SalesItemBridges.Count
                })
                .ToListAsync();

            var all = _context.ItemsInfo.AsNoTracking();
            var model = new ProductListViewModel
            {
                Q = q,
                Category = category,
                Stock = stock,
                Sort = sort,
                Rows = rows,
                Pager = pager,
                Categories = await _context.CategoryInfo.AsNoTracking().OrderBy(c => c.CategoryName).ToListAsync(),
                AllCount = await all.CountAsync(),
                LowCount = await all.CountAsync(i => i.Qty > 0 && i.Qty <= AdminUi.LowStock),
                OutCount = await all.CountAsync(i => i.Qty <= 0),
                StockUnits = await all.SumAsync(i => (int?)i.Qty) ?? 0,
                StockValue = await all.SumAsync(i => (decimal?)(i.SalesPrice * i.Qty)) ?? 0
            };

            return View(model);
        }

        // GET: Admin/Items/Create
        public async Task<IActionResult> Create(int? category)
        {
            var model = new ProductFormViewModel
            {
                Item = new ItemsInfo { CategoryId = category ?? 0, Qty = 1 }
            };
            await FillForm(model);
            return View("Form", model);
        }

        // POST: Admin/Items/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "Item")] ItemsInfo item, List<IFormFile>? newImages, string? after)
        {
            item.ItemName = item.ItemName?.Trim() ?? "";
            await ValidateProduct(item, newImages);

            if (!ModelState.IsValid)
            {
                var model = new ProductFormViewModel { Item = item };
                await FillForm(model);
                return View("Form", model);
            }

            _context.ItemsInfo.Add(item);
            await _context.SaveChangesAsync();

            var added = await SaveImages(item.ItemId, newImages);
            TempData["Toast"] = added > 0 ? T("\"{0}\" was added with {1}.", item.ItemName, N(added, "image", "images")) : T("\"{0}\" was added.", item.ItemName);

            return after == "new"
                ? RedirectToAction(nameof(Create), new { category = item.CategoryId })
                : RedirectToAction(nameof(Index));
        }

        // GET: Admin/Items/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var item = await _context.ItemsInfo.AsNoTracking().FirstOrDefaultAsync(i => i.ItemId == id);
            if (item == null) return NotFound();

            var model = new ProductFormViewModel { Item = item };
            await FillForm(model);
            return View("Form", model);
        }

        // POST: Admin/Items/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind(Prefix = "Item")] ItemsInfo item, List<IFormFile>? newImages)
        {
            if (id != item.ItemId) return NotFound();

            var existing = await _context.ItemsInfo.FirstOrDefaultAsync(i => i.ItemId == id);
            if (existing == null) return NotFound();

            item.ItemName = item.ItemName?.Trim() ?? "";
            await ValidateProduct(item, newImages);

            if (!ModelState.IsValid)
            {
                var model = new ProductFormViewModel { Item = item };
                await FillForm(model);
                return View("Form", model);
            }

            existing.ItemName = item.ItemName;
            existing.SalesPrice = item.SalesPrice;
            existing.Qty = item.Qty;
            existing.CategoryId = item.CategoryId;
            await _context.SaveChangesAsync();

            var added = await SaveImages(id, newImages);
            TempData["Toast"] = added > 0 ? T("\"{0}\" was saved and {1} added.", existing.ItemName, N(added, "image", "images")) : T("\"{0}\" was saved.", existing.ItemName);

            return RedirectToAction(nameof(Edit), new { id });
        }

        // POST: Admin/Items/DeleteImage/7  (from the product form)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteImage(int id)
        {
            var image = await _context.ItemImages.FirstOrDefaultAsync(i => i.ImageId == id);
            if (image == null) return NotFound();

            var itemId = image.ItemId;
            _context.ItemImages.Remove(image);
            await _context.SaveChangesAsync();
            _images.Delete(image.ImageName, ImageFolder);

            TempData["Toast"] = T("Image removed.");
            return RedirectToAction(nameof(Edit), new { id = itemId });
        }

        // POST: Admin/Items/MakeCover/7  (first image = the one the store shows)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MakeCover(int id)
        {
            var image = await _context.ItemImages.AsNoTracking().FirstOrDefaultAsync(i => i.ImageId == id);
            if (image == null) return NotFound();

            // The store shows the image with the lowest id first, so the cover is
            // moved by giving it a new row (same file) and removing the old one.
            var first = await _context.ItemImages
                .Where(i => i.ItemId == image.ItemId)
                .OrderBy(i => i.ImageId)
                .ToListAsync();

            if (first.Count > 1 && first[0].ImageId != id)
            {
                await using var tx = await _context.Database.BeginTransactionAsync();
                var names = first.Select(i => i.ImageName).ToList();
                var chosen = image.ImageName;
                names.Remove(chosen);
                names.Insert(0, chosen);

                // rewrite the names in id order: lowest id gets the cover
                for (var i = 0; i < first.Count; i++)
                    first[i].ImageName = names[i];

                await _context.SaveChangesAsync();
                await tx.CommitAsync();
            }

            TempData["Toast"] = T("Cover image updated.");
            return RedirectToAction(nameof(Edit), new { id = image.ItemId });
        }

        // GET: Admin/Items/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var model = await LoadDelete(id.Value);
            if (model == null) return NotFound();

            return View(model);
        }

        // POST: Admin/Items/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var item = await _context.ItemsInfo
                .Include(i => i.ItemImages)
                .FirstOrDefaultAsync(i => i.ItemId == id);

            if (item == null)
            {
                TempData["Toast"] = T("That product was already deleted.");
                return RedirectToAction(nameof(Index));
            }

            if (await _context.SalesItemBridge.AnyAsync(b => b.ItemId == id))
            {
                TempData["Error"] = T("\"{0}\" appears in orders, so it can't be deleted. Set its quantity to 0 to hide it from sale.", item.ItemName);
                return RedirectToAction(nameof(Delete), new { id });
            }

            var files = item.ItemImages.Select(i => i.ImageName).ToList();
            _context.ItemImages.RemoveRange(item.ItemImages);
            _context.ItemsInfo.Remove(item);
            await _context.SaveChangesAsync();

            foreach (var f in files) _images.Delete(f, ImageFolder);

            TempData["Toast"] = T("\"{0}\" was deleted.", item.ItemName);
            return RedirectToAction(nameof(Index));
        }

        // ------------------------------------------------------------------
        private async Task ValidateProduct(ItemsInfo item, List<IFormFile>? newImages)
        {
            if (item.ItemName.Length > 120)
                ModelState.AddModelError("Item.ItemName", T("Keep the name under 120 characters"));

            if (item.CategoryId > 0 && !await _context.CategoryInfo.AnyAsync(c => c.CategoryId == item.CategoryId))
                ModelState.AddModelError("Item.CategoryId", T("Choose a category"));

            if (!string.IsNullOrEmpty(item.ItemName) &&
                await _context.ItemsInfo.AnyAsync(i => i.ItemId != item.ItemId &&
                                                       i.CategoryId == item.CategoryId &&
                                                       i.ItemName == item.ItemName))
                ModelState.AddModelError("Item.ItemName", T("A product with this name already exists in this category"));

            var files = newImages?.Where(f => f != null && f.Length > 0).ToList() ?? new();
            if (files.Count > MaxImagesPerUpload)
                ModelState.AddModelError("newImages", T("Upload at most {0} images at a time", MaxImagesPerUpload));

            foreach (var f in files)
            {
                var err = ImageStorage.Validate(f);
                if (err != null) ModelState.AddModelError("newImages", err);
            }
        }

        private async Task<int> SaveImages(int itemId, List<IFormFile>? files)
        {
            var count = 0;
            foreach (var f in files?.Where(f => f != null && f.Length > 0) ?? Enumerable.Empty<IFormFile>())
            {
                var name = await _images.SaveAsync(f, ImageFolder);
                _context.ItemImages.Add(new ItemImages { ItemId = itemId, ImageName = $"/Images/{ImageFolder}/{name}" });
                count++;
            }

            if (count > 0) await _context.SaveChangesAsync();
            return count;
        }

        private async Task FillForm(ProductFormViewModel model)
        {
            var categories = await _context.CategoryInfo.AsNoTracking().OrderBy(c => c.CategoryName).ToListAsync();
            model.Categories = new SelectList(categories, "CategoryId", "CategoryName", model.Item.CategoryId);

            if (model.Item.ItemId > 0)
            {
                model.Images = await _context.ItemImages.AsNoTracking()
                    .Where(i => i.ItemId == model.Item.ItemId)
                    .OrderBy(i => i.ImageId)
                    .ToListAsync();
                model.Sold = await _context.SalesItemBridge.CountAsync(b => b.ItemId == model.Item.ItemId);
            }
        }

        private async Task<ProductDeleteViewModel?> LoadDelete(int id)
        {
            var item = await _context.ItemsInfo.AsNoTracking()
                .Include(i => i.Category)
                .FirstOrDefaultAsync(i => i.ItemId == id);
            if (item == null) return null;

            return new ProductDeleteViewModel
            {
                Item = item,
                ImageCount = await _context.ItemImages.CountAsync(i => i.ItemId == id),
                Image = await _context.ItemImages.Where(i => i.ItemId == id).OrderBy(i => i.ImageId).Select(i => i.ImageName).FirstOrDefaultAsync(),
                Sold = await _context.SalesItemBridge.CountAsync(b => b.ItemId == id),
                Orders = await _context.SalesItemBridge.Where(b => b.ItemId == id).Select(b => b.SalesInvoiceId).Distinct().CountAsync()
            };
        }
    }
}
