using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Watches.Data;
using Watches.Models;

namespace Watches.Controllers
{
    public class ShopController : Controller
    {
        public const int PageSize = 12;

        private readonly StoreDbContext _context;

        public ShopController(StoreDbContext context)
        {
            _context = context;
        }

        // GET /shop?q=&category=&sort=&page=
        public async Task<IActionResult> Index(string? q, int? category, string? sort, bool inStock = false, int page = 1)
        {
            var query = _context.ItemsInfo
                .Include(i => i.ItemImages)
                .Include(i => i.Category)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                query = query.Where(i => i.ItemName.Contains(term) || i.Category.CategoryName.Contains(term));
            }

            if (category.HasValue)
            {
                query = query.Where(i => i.CategoryId == category.Value);
            }

            if (inStock)
            {
                query = query.Where(i => i.Qty > 0);
            }

            query = sort switch
            {
                "price-asc" => query.OrderBy(i => i.SalesPrice).ThenBy(i => i.ItemName),
                "price-desc" => query.OrderByDescending(i => i.SalesPrice).ThenBy(i => i.ItemName),
                "name" => query.OrderBy(i => i.ItemName),
                _ => query.OrderByDescending(i => i.ItemId) // newest
            };

            var total = await query.CountAsync();
            var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
            page = Math.Clamp(page, 1, pages);

            var model = new ShopViewModel
            {
                Search = q?.Trim(),
                CategoryId = category,
                Sort = string.IsNullOrEmpty(sort) ? "newest" : sort,
                InStock = inStock,
                Page = page,
                Pages = pages,
                Total = total,
                Products = await query.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
                Categories = await _context.CategoryInfo
                    .OrderBy(c => c.CategoryName)
                    .Select(c => new CategoryCount { Id = c.CategoryId, Name = c.CategoryName, Count = c.Items.Count })
                    .ToListAsync(),
                AllCount = await _context.ItemsInfo.CountAsync()
            };

            model.CategoryName = model.Categories.FirstOrDefault(c => c.Id == category)?.Name;

            return View(model);
        }

        // GET /shop/details/5
        public async Task<IActionResult> Details(int id)
        {
            var item = await _context.ItemsInfo
                .Include(i => i.ItemImages)
                .Include(i => i.Category)
                .FirstOrDefaultAsync(i => i.ItemId == id);

            if (item == null)
            {
                return NotFound();
            }

            ViewBag.Related = await _context.ItemsInfo
                .Include(i => i.ItemImages)
                .Include(i => i.Category)
                .Where(i => i.CategoryId == item.CategoryId && i.ItemId != item.ItemId)
                .OrderByDescending(i => i.ItemId)
                .Take(4)
                .ToListAsync();

            return View(item);
        }
    }

    public class ShopViewModel
    {
        public string? Search { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string Sort { get; set; } = "newest";
        public bool InStock { get; set; }
        public int Page { get; set; } = 1;
        public int Pages { get; set; } = 1;
        public int Total { get; set; }
        public int AllCount { get; set; }
        public List<ItemsInfo> Products { get; set; } = new();
        public List<CategoryCount> Categories { get; set; } = new();
    }
}
