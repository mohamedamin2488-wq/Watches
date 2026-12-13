using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Watches.Data;
using Watches.Models;

namespace Watches.Services
{
    // Shopping cart kept in a cookie ({ itemId: quantity }), so it survives
    // closing the browser and restarting the server. Prices and stock are
    // always read again from the database, never trusted from the cookie.
    public class CartService
    {
        public const string CookieName = "yw_cart";
        public const int MaxPerItem = 20;
        private const int MaxLines = 50;

        private readonly IHttpContextAccessor _http;
        private Dictionary<int, int>? _cache;

        public CartService(IHttpContextAccessor http)
        {
            _http = http;
        }

        public Dictionary<int, int> Items => _cache ??= Read();

        public int Count => Items.Values.Sum();

        public void Add(int itemId, int quantity)
        {
            if (quantity < 1) return;
            var items = Items;
            if (!items.ContainsKey(itemId) && items.Count >= MaxLines) return;
            items[itemId] = Math.Min(MaxPerItem, (items.TryGetValue(itemId, out var q) ? q : 0) + quantity);
            Save();
        }

        public void Set(int itemId, int quantity)
        {
            if (quantity <= 0)
            {
                Items.Remove(itemId);
            }
            else if (Items.ContainsKey(itemId))
            {
                Items[itemId] = Math.Min(MaxPerItem, quantity);
            }
            Save();
        }

        public void Remove(int itemId)
        {
            Items.Remove(itemId);
            Save();
        }

        public void Clear()
        {
            Items.Clear();
            Save();
        }

        // Cart lines with current names, prices, images and stock.
        // Products that were deleted are dropped; quantities are capped to stock.
        public async Task<CartSummary> LoadAsync(StoreDbContext db)
        {
            var ids = Items.Keys.ToList();
            var products = ids.Count == 0
                ? new List<ItemsInfo>()
                : await db.ItemsInfo
                    .Include(i => i.ItemImages)
                    .Include(i => i.Category)
                    .Where(i => ids.Contains(i.ItemId))
                    .ToListAsync();

            var summary = new CartSummary();
            var changed = false;

            foreach (var (id, qty) in Items.ToList())
            {
                var p = products.FirstOrDefault(x => x.ItemId == id);
                if (p == null)
                {
                    Items.Remove(id);
                    changed = true;
                    continue;
                }

                var line = new CartLine
                {
                    Item = p,
                    Quantity = qty,
                    Image = p.ItemImages.OrderBy(im => im.ImageId).FirstOrDefault()?.ImageName
                };

                if (p.Qty <= 0)
                {
                    line.Problem = "Out of stock";
                }
                else if (qty > p.Qty)
                {
                    line.Problem = $"Only {p.Qty} left";
                }

                summary.Lines.Add(line);
            }

            if (changed) Save();
            return summary;
        }

        private Dictionary<int, int> Read()
        {
            var raw = _http.HttpContext?.Request.Cookies[CookieName];
            if (string.IsNullOrEmpty(raw)) return new();

            try
            {
                var data = JsonSerializer.Deserialize<Dictionary<int, int>>(raw) ?? new();
                return data
                    .Where(kv => kv.Key > 0 && kv.Value > 0)
                    .Take(MaxLines)
                    .ToDictionary(kv => kv.Key, kv => Math.Min(MaxPerItem, kv.Value));
            }
            catch
            {
                return new(); // broken cookie → empty cart
            }
        }

        private void Save()
        {
            var response = _http.HttpContext?.Response;
            if (response == null) return;

            if (Items.Count == 0)
            {
                response.Cookies.Delete(CookieName);
                return;
            }

            response.Cookies.Append(CookieName, JsonSerializer.Serialize(Items), new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = _http.HttpContext!.Request.IsHttps,
                Expires = DateTimeOffset.Now.AddDays(30)
            });
        }
    }

    public class CartSummary
    {
        public List<CartLine> Lines { get; } = new();
        public int Count => Lines.Sum(l => l.Quantity);
        public decimal Total => Lines.Sum(l => l.LineTotal);
        public bool HasProblems => Lines.Any(l => l.Problem != null);
        public bool IsEmpty => Lines.Count == 0;
    }

    public class CartLine
    {
        public ItemsInfo Item { get; set; } = null!;
        public int Quantity { get; set; }
        public string? Image { get; set; }
        public string? Problem { get; set; }
        public decimal LineTotal => Item.SalesPrice * Quantity;
    }
}
