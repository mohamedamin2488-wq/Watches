using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Watches.Areas.Admin.ViewModels;
using Watches.Data;
using Watches.Models;

using static Watches.Areas.Admin.Localization.AdminLang;

namespace Watches.Areas.Admin.Controllers
{
    // Orders. An order is a SalesInvoice; each unit sold is one SalesItemBridge row.
    // Adding / removing units here keeps the product stock in step.
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class SalesInvoicesController : Controller
    {
        private const int MaxUnitsPerAdd = 50;

        private readonly StoreDbContext _context;

        public SalesInvoicesController(StoreDbContext context)
        {
            _context = context;
        }

        // GET: Admin/SalesInvoices
        public async Task<IActionResult> Index(string? q, string? status, DateTime? from, DateTime? to, int page = 1)
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            var query = _context.SalesInvoice.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                query = int.TryParse(term.TrimStart('#'), out var id)
                    ? query.Where(s => s.SalesInvoiceId == id || s.Customer.CustomerPhone.Contains(term))
                    : query.Where(s => s.Customer.CustomerName.Contains(term) ||
                                       s.Customer.CustomerEmail.Contains(term) ||
                                       s.Customer.CustomerPhone.Contains(term) ||
                                       s.Notes.Contains(term));
            }

            if (from != null) query = query.Where(s => s.Date >= from.Value.Date);
            if (to != null) query = query.Where(s => s.Date < to.Value.Date.AddDays(1));

            // counts for the status tabs use the search/date filters but not the status
            var counted = query;
            var pending = counted.Where(s => s.DeliveryDate == null);
            var scheduled = counted.Where(s => s.DeliveryDate >= tomorrow);
            var delivered = counted.Where(s => s.DeliveryDate < tomorrow);

            query = status switch
            {
                "pending" => pending,
                "scheduled" => scheduled,
                "delivered" => delivered,
                _ => query
            };

            var total = await query.CountAsync();
            var pager = PagerModel.Create(total, page, new()
            {
                ["q"] = q, ["status"] = status,
                ["from"] = from?.ToString("yyyy-MM-dd"), ["to"] = to?.ToString("yyyy-MM-dd")
            });

            var rows = await query
                .OrderByDescending(s => s.Date)
                .ThenByDescending(s => s.SalesInvoiceId)
                .Skip((pager.Page - 1) * pager.PageSize)
                .Take(pager.PageSize)
                .Select(s => new OrderRow
                {
                    Id = s.SalesInvoiceId,
                    CustomerId = s.CustomerId,
                    Customer = s.Customer.CustomerName,
                    Phone = s.Customer.CustomerPhone,
                    Date = s.Date,
                    DeliveryDate = s.DeliveryDate,
                    Notes = s.Notes ?? "",
                    Units = s.SalesItemBridges.Count,
                    Total = s.SalesItemBridges.Sum(b => (decimal?)b.SalesPrice) ?? 0
                })
                .ToListAsync();

            var model = new OrderListViewModel
            {
                Q = q,
                Status = status,
                From = from,
                To = to,
                Rows = rows,
                Pager = pager,
                AllCount = await counted.CountAsync(),
                PendingCount = await pending.CountAsync(),
                ScheduledCount = await scheduled.CountAsync(),
                DeliveredCount = await delivered.CountAsync(),
                Revenue = await _context.SalesItemBridge.SumAsync(b => (decimal?)b.SalesPrice) ?? 0,
                ShownRevenue = await query.SelectMany(s => s.SalesItemBridges).SumAsync(b => (decimal?)b.SalesPrice) ?? 0
            };

            return View(model);
        }

        // GET: Admin/SalesInvoices/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var model = await LoadDetails(id.Value);
            if (model == null) return NotFound();

            return View(model);
        }

        // GET: Admin/SalesInvoices/Create
        public async Task<IActionResult> Create(int? customer)
        {
            var model = new OrderFormViewModel
            {
                Order = new SalesInvoice { Date = DateTime.Today, CustomerId = customer ?? 0 }
            };
            await FillCustomers(model);
            return View("Form", model);
        }

        // POST: Admin/SalesInvoices/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "Order")] SalesInvoice order)
        {
            await ValidateOrder(order);

            if (!ModelState.IsValid)
            {
                var model = new OrderFormViewModel { Order = order };
                await FillCustomers(model);
                return View("Form", model);
            }

            var invoice = new SalesInvoice
            {
                CustomerId = order.CustomerId,
                Date = order.Date,
                DeliveryDate = order.DeliveryDate,
                Notes = order.Notes ?? ""
            };
            _context.SalesInvoice.Add(invoice);
            await _context.SaveChangesAsync();

            TempData["Toast"] = T("Order #{0} was created. Now add the products.", invoice.SalesInvoiceId);
            return RedirectToAction(nameof(Details), new { id = invoice.SalesInvoiceId });
        }

        // GET: Admin/SalesInvoices/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var order = await _context.SalesInvoice.AsNoTracking().FirstOrDefaultAsync(s => s.SalesInvoiceId == id);
            if (order == null) return NotFound();

            var model = new OrderFormViewModel { Order = order };
            await FillCustomers(model);
            return View("Form", model);
        }

        // POST: Admin/SalesInvoices/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind(Prefix = "Order")] SalesInvoice order)
        {
            if (id != order.SalesInvoiceId) return NotFound();

            var existing = await _context.SalesInvoice.FindAsync(id);
            if (existing == null) return NotFound();

            await ValidateOrder(order);

            if (!ModelState.IsValid)
            {
                var model = new OrderFormViewModel { Order = order };
                await FillCustomers(model);
                return View("Form", model);
            }

            existing.CustomerId = order.CustomerId;
            existing.Date = order.Date;
            existing.DeliveryDate = order.DeliveryDate;
            existing.Notes = order.Notes ?? "";
            await _context.SaveChangesAsync();

            TempData["Toast"] = T("Order #{0} was saved.", id);
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Admin/SalesInvoices/AddLine/5  – add units of a product, take them from stock
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddLine(int id, int itemId, int qty = 1)
        {
            if (!await _context.SalesInvoice.AnyAsync(s => s.SalesInvoiceId == id)) return NotFound();

            var item = await _context.ItemsInfo.AsNoTracking().FirstOrDefaultAsync(i => i.ItemId == itemId);
            if (item == null)
            {
                TempData["Error"] = T("Choose a product to add.");
                return RedirectToAction(nameof(Details), new { id });
            }

            if (qty < 1 || qty > MaxUnitsPerAdd)
            {
                TempData["Error"] = T("Quantity must be between 1 and {0}.", MaxUnitsPerAdd);
                return RedirectToAction(nameof(Details), new { id });
            }

            await using var tx = await _context.Database.BeginTransactionAsync();

            // take the stock only if there is enough (safe when two people sell at once)
            var taken = await _context.ItemsInfo
                .Where(i => i.ItemId == itemId && i.Qty >= qty)
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.Qty, i => i.Qty - qty));

            if (taken == 0)
            {
                await tx.RollbackAsync();
                TempData["Error"] = item.Qty <= 0
                    ? T("\"{0}\" is out of stock.", item.ItemName)
                    : T("Only {0} of \"{1}\" left in stock.", item.Qty, item.ItemName);
                return RedirectToAction(nameof(Details), new { id });
            }

            for (var i = 0; i < qty; i++)
                _context.SalesItemBridge.Add(new SalesItemBridge { SalesInvoiceId = id, ItemId = itemId, SalesPrice = item.SalesPrice });

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["Toast"] = T("Added {0} × \"{1}\".", qty, item.ItemName);
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Admin/SalesInvoices/RemoveLine/5  – remove one unit (or all units) and put them back in stock
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveLine(int id, int itemId, bool all = false, bool restock = true)
        {
            var units = await _context.SalesItemBridge
                .Where(b => b.SalesInvoiceId == id && b.ItemId == itemId)
                .OrderByDescending(b => b.BridgeId)
                .ToListAsync();

            if (units.Count == 0) return RedirectToAction(nameof(Details), new { id });

            var remove = all ? units : units.Take(1).ToList();

            await using var tx = await _context.Database.BeginTransactionAsync();
            _context.SalesItemBridge.RemoveRange(remove);
            await _context.SaveChangesAsync();

            if (restock)
            {
                var n = remove.Count;
                await _context.ItemsInfo
                    .Where(i => i.ItemId == itemId)
                    .ExecuteUpdateAsync(s => s.SetProperty(i => i.Qty, i => i.Qty + n));
            }
            await tx.CommitAsync();

            var name = await _context.ItemsInfo.Where(i => i.ItemId == itemId).Select(i => i.ItemName).FirstOrDefaultAsync() ?? "product";
            TempData["Toast"] = restock ? T("Removed {0} × \"{1}\" and returned it to stock.", remove.Count, name) : T("Removed {0} × \"{1}\".", remove.Count, name);
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Admin/SalesInvoices/SetDelivery/5  – mark delivered today / clear the date
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDelivery(int id, string mode)
        {
            var order = await _context.SalesInvoice.FindAsync(id);
            if (order == null) return NotFound();

            if (mode == "pending")
            {
                order.DeliveryDate = null;
                TempData["Toast"] = T("Order #{0} is pending again.", id);
            }
            else
            {
                order.DeliveryDate = DateTime.Today;
                TempData["Toast"] = T("Order #{0} was marked as delivered.", id);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Admin/SalesInvoices/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var details = await LoadDetails(id.Value);
            if (details == null) return NotFound();

            return View(new OrderDeleteViewModel { Order = details.Order, Lines = details.Lines });
        }

        // POST: Admin/SalesInvoices/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, bool restock = false)
        {
            var invoice = await _context.SalesInvoice.FirstOrDefaultAsync(s => s.SalesInvoiceId == id);
            if (invoice == null)
            {
                TempData["Toast"] = T("That order was already deleted.");
                return RedirectToAction(nameof(Index));
            }

            var units = await _context.SalesItemBridge.Where(b => b.SalesInvoiceId == id).ToListAsync();

            await using var tx = await _context.Database.BeginTransactionAsync();

            if (restock)
            {
                foreach (var g in units.GroupBy(u => u.ItemId))
                {
                    var n = g.Count();
                    await _context.ItemsInfo
                        .Where(i => i.ItemId == g.Key)
                        .ExecuteUpdateAsync(s => s.SetProperty(i => i.Qty, i => i.Qty + n));
                }
            }

            _context.SalesItemBridge.RemoveRange(units);
            _context.SalesInvoice.Remove(invoice);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["Toast"] = restock && units.Count > 0 ? T("Order #{0} was deleted and {1} returned to stock.", id, N(units.Count, "unit", "units")) : T("Order #{0} was deleted.", id);
            return RedirectToAction(nameof(Index));
        }

        // ------------------------------------------------------------------
        private async Task ValidateOrder(SalesInvoice order)
        {
            // Notes are optional (the column is NOT NULL, so "" is stored)
            ModelState.Remove("Order.Notes");
            order.Notes = order.Notes?.Trim() ?? "";
            if (order.Notes.Length > 1000)
                ModelState.AddModelError("Order.Notes", T("Keep the notes under 1000 characters"));

            if (order.CustomerId > 0 && !await _context.CustomersInfo.AnyAsync(c => c.CustomerId == order.CustomerId))
                ModelState.AddModelError("Order.CustomerId", T("Choose a customer"));

            if (order.Date == default)
                ModelState.AddModelError("Order.Date", T("Enter the order date"));
            else if (order.Date.Date > DateTime.Today.AddDays(1))
                ModelState.AddModelError("Order.Date", T("The order date can't be in the future"));

            if (order.DeliveryDate != null && order.Date != default && order.DeliveryDate.Value.Date < order.Date.Date)
                ModelState.AddModelError("Order.DeliveryDate", T("Delivery can't be before the order date"));
        }

        private async Task FillCustomers(OrderFormViewModel model)
        {
            var customers = await _context.CustomersInfo.AsNoTracking()
                .OrderBy(c => c.CustomerName)
                .Select(c => new { c.CustomerId, Text = c.CustomerName + " · " + c.CustomerPhone })
                .ToListAsync();
            model.Customers = new SelectList(customers, "CustomerId", "Text", model.Order.CustomerId);

            if (model.Order.SalesInvoiceId > 0)
            {
                var units = _context.SalesItemBridge.Where(b => b.SalesInvoiceId == model.Order.SalesInvoiceId);
                model.Units = await units.CountAsync();
                model.Total = await units.SumAsync(b => (decimal?)b.SalesPrice) ?? 0;
            }
        }

        private async Task<OrderDetailsViewModel?> LoadDetails(int id)
        {
            var order = await _context.SalesInvoice.AsNoTracking()
                .Include(s => s.Customer)
                .FirstOrDefaultAsync(s => s.SalesInvoiceId == id);
            if (order == null) return null;

            var lines = await _context.SalesItemBridge.AsNoTracking()
                .Where(b => b.SalesInvoiceId == id)
                .GroupBy(b => new { b.ItemId, b.SalesPrice })
                .Select(g => new OrderLine
                {
                    ItemId = g.Key.ItemId,
                    UnitPrice = g.Key.SalesPrice,
                    Qty = g.Count(),
                    Name = g.Select(b => b.Item.ItemName).FirstOrDefault() ?? T("Deleted product"),
                    InStock = g.Select(b => b.Item.Qty).FirstOrDefault(),
                    Image = g.SelectMany(b => b.Item.ItemImages).OrderBy(im => im.ImageId).Select(im => im.ImageName).FirstOrDefault()
                })
                .ToListAsync();

            return new OrderDetailsViewModel
            {
                Order = order,
                Lines = lines.OrderBy(l => l.Name).ToList(),
                Products = await _context.ItemsInfo.AsNoTracking().OrderBy(i => i.ItemName).ToListAsync(),
                CustomerOrders = await _context.SalesInvoice.CountAsync(s => s.CustomerId == order.CustomerId)
            };
        }
    }
}
