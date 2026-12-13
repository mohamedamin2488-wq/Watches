using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Watches.Areas.Admin.ViewModels;
using Watches.Data;
using static Watches.Areas.Admin.Localization.AdminLang;

namespace Watches.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class HomeController : Controller
    {
        private readonly StoreDbContext _context;

        public HomeController(StoreDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var now = DateTime.Now;
            var today = now.Date;
            var monthStart = new DateTime(now.Year, now.Month, 1);
            // the same days of last month, so "this month so far" is compared fairly
            var prevStart = monthStart.AddMonths(-1);
            var prevEnd = prevStart.AddDays(Math.Min(now.Day, DateTime.DaysInMonth(prevStart.Year, prevStart.Month)));
            var chartStart = monthStart.AddMonths(-11);
            var dayStart = today.AddDays(-29);
            var lines = _context.SalesItemBridge.AsNoTracking();
            var orders = _context.SalesInvoice.AsNoTracking();

            var model = new DashboardViewModel
            {
                UserName = User.Identity?.Name ?? "Admin",
                Now = now,

                Revenue = await lines.SumAsync(b => (decimal?)b.SalesPrice) ?? 0,
                RevenueMonth = await lines.Where(b => b.SalesInvoice.Date >= monthStart)
                    .SumAsync(b => (decimal?)b.SalesPrice) ?? 0,
                RevenuePrevPeriod = await lines.Where(b => b.SalesInvoice.Date >= prevStart && b.SalesInvoice.Date < prevEnd)
                    .SumAsync(b => (decimal?)b.SalesPrice) ?? 0,

                OrdersCount = await orders.CountAsync(),
                OrdersMonth = await orders.CountAsync(s => s.Date >= monthStart),
                OrdersPrevPeriod = await orders.CountAsync(s => s.Date >= prevStart && s.Date < prevEnd),

                CustomersCount = await _context.CustomersInfo.CountAsync(),
                NewCustomersMonth = await _context.CustomersInfo.CountAsync(c =>
                    c.SalesInvoices.Any() && c.SalesInvoices.Min(s => s.Date) >= monthStart),

                PendingOrders = await orders.CountAsync(s => s.DeliveryDate == null),
                ScheduledOrders = await orders.CountAsync(s => s.DeliveryDate > today),
                LowStockCount = await _context.ItemsInfo.CountAsync(i => i.Qty > 0 && i.Qty <= AdminUi.LowStock),
                OutOfStockCount = await _context.ItemsInfo.CountAsync(i => i.Qty <= 0),
                NoImageCount = await _context.ItemsInfo.CountAsync(i => !i.ItemImages.Any()),
                UnreadMessages = await _context.ContactMessages.CountAsync(m => !m.IsRead && !m.IsDeleted),

                ProductsCount = await _context.ItemsInfo.CountAsync(),
                StockUnits = await _context.ItemsInfo.Where(i => i.Qty > 0).SumAsync(i => (int?)i.Qty) ?? 0,
                StockValue = await _context.ItemsInfo.Where(i => i.Qty > 0).SumAsync(i => (decimal?)(i.Qty * i.SalesPrice)) ?? 0,
            };

            // ---- Sales over time: last 30 days and last 12 months (empty days/months = 0)
            var perDay = await lines
                .Where(b => b.SalesInvoice.Date >= dayStart)
                .GroupBy(b => new { b.SalesInvoice.SalesInvoiceId, b.SalesInvoice.Date })
                .Select(g => new { g.Key.Date, Total = g.Sum(b => b.SalesPrice) })
                .ToListAsync();

            for (var d = dayStart; d <= today; d = d.AddDays(1))
            {
                var day = perDay.Where(x => x.Date.Date == d).ToList();
                model.Daily.Add(new ChartPoint { Label = AdminUi.ShortDate(d), Value = day.Sum(x => x.Total), Count = day.Count });
            }

            var perMonth = await lines
                .Where(b => b.SalesInvoice.Date >= chartStart)
                .GroupBy(b => new { b.SalesInvoice.SalesInvoiceId, b.SalesInvoice.Date.Year, b.SalesInvoice.Date.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(b => b.SalesPrice) })
                .ToListAsync();

            for (var m = chartStart; m <= monthStart; m = m.AddMonths(1))
            {
                var rows = perMonth.Where(x => x.Year == m.Year && x.Month == m.Month).ToList();
                model.Monthly.Add(new ChartPoint { Label = AdminUi.MonthLabel(m), Value = rows.Sum(x => x.Total), Count = rows.Count });
            }

            // ---- Revenue per category (all time, largest first)
            model.CategorySales = await _context.CategoryInfo
                .Select(c => new ChartPoint
                {
                    Label = c.CategoryName,
                    Value = c.Items.SelectMany(i => i.SalesItemBridges).Sum(b => (decimal?)b.SalesPrice) ?? 0,
                    Count = c.Items.SelectMany(i => i.SalesItemBridges).Count()
                })
                .Where(p => p.Count > 0)
                .OrderByDescending(p => p.Value)
                .Take(8)
                .ToListAsync();

            // ---- Latest orders
            model.RecentOrders = await orders
                .OrderByDescending(s => s.Date)
                .ThenByDescending(s => s.SalesInvoiceId)
                .Take(7)
                .Select(s => new RecentOrderRow
                {
                    Id = s.SalesInvoiceId,
                    Customer = s.Customer != null ? s.Customer.CustomerName : T("Unknown customer"),
                    Date = s.Date,
                    DeliveryDate = s.DeliveryDate,
                    ItemsCount = s.SalesItemBridges.Count(),
                    Total = s.SalesItemBridges.Sum(b => (decimal?)b.SalesPrice) ?? 0,
                    Online = s.Notes.StartsWith("Online order")
                })
                .ToListAsync();

            // ---- Best sellers (last 90 days; each row in SalesItemBridge is one unit)
            var bestSince = today.AddDays(-90);
            var best = await lines
                .Where(b => b.SalesInvoice.Date >= bestSince)
                .GroupBy(b => b.ItemId)
                .Select(g => new { ItemId = g.Key, Units = g.Count(), Revenue = g.Sum(b => b.SalesPrice) })
                .OrderByDescending(x => x.Units)
                .ThenByDescending(x => x.Revenue)
                .Take(5)
                .ToListAsync();
            var bestIds = best.Select(x => x.ItemId).ToList();
            var bestItems = await _context.ItemsInfo
                .Where(i => bestIds.Contains(i.ItemId))
                .Select(i => new
                {
                    i.ItemId,
                    i.ItemName,
                    Image = i.ItemImages.OrderBy(im => im.ImageId).Select(im => im.ImageName).FirstOrDefault()
                })
                .ToDictionaryAsync(i => i.ItemId);
            model.TopProducts = best.Select(x => new TopProductRow
            {
                Id = x.ItemId,
                Name = bestItems.TryGetValue(x.ItemId, out var it) ? it.ItemName : T("Deleted product"),
                Image = bestItems.TryGetValue(x.ItemId, out var it2) ? it2.Image : null,
                Units = x.Units,
                Revenue = x.Revenue
            }).ToList();

            // ---- Products running out
            model.LowStock = await _context.ItemsInfo
                .Where(i => i.Qty <= AdminUi.LowStock)
                .OrderBy(i => i.Qty)
                .ThenBy(i => i.ItemName)
                .Take(5)
                .Select(i => new StockRow
                {
                    Id = i.ItemId,
                    Name = i.ItemName,
                    Qty = i.Qty,
                    Price = i.SalesPrice,
                    Image = i.ItemImages.OrderBy(im => im.ImageId).Select(im => im.ImageName).FirstOrDefault()
                })
                .ToListAsync();

            // ---- Latest messages from the store's contact form
            model.LatestMessages = await _context.ContactMessages
                .Where(m => !m.IsDeleted)
                .OrderByDescending(m => m.CreatedAt)
                .Take(4)
                .ToListAsync();

            ViewData["Title"] = T("Dashboard");
            return View(model);
        }
    }
}
