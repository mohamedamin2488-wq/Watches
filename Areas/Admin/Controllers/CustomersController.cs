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
    public class CustomersController : Controller
    {
        private readonly StoreDbContext _context;

        public CustomersController(StoreDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Customers
        public async Task<IActionResult> Index(string? q, string? filter, int page = 1)
        {
            var query = _context.CustomersInfo.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                query = query.Where(c => c.CustomerName.Contains(term) ||
                                         c.CustomerEmail.Contains(term) ||
                                         c.CustomerPhone.Contains(term) ||
                                         c.CustomerAddress.Contains(term));
            }

            if (filter == "buyers") query = query.Where(c => c.SalesInvoices.Any());
            else if (filter == "none") query = query.Where(c => !c.SalesInvoices.Any());

            var total = await query.CountAsync();
            var pager = PagerModel.Create(total, page, new() { ["q"] = q, ["filter"] = filter });

            var rows = await query
                .OrderByDescending(c => c.CustomerId)
                .Skip((pager.Page - 1) * pager.PageSize)
                .Take(pager.PageSize)
                .Select(c => new CustomerRow
                {
                    Id = c.CustomerId,
                    Name = c.CustomerName,
                    Email = c.CustomerEmail,
                    Phone = c.CustomerPhone,
                    Address = c.CustomerAddress,
                    Orders = c.SalesInvoices.Count,
                    Spent = c.SalesInvoices.SelectMany(s => s.SalesItemBridges).Sum(b => (decimal?)b.SalesPrice) ?? 0,
                    LastOrder = c.SalesInvoices.Max(s => (DateTime?)s.Date)
                })
                .ToListAsync();

            var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var model = new CustomerListViewModel
            {
                Q = q,
                Filter = filter,
                Rows = rows,
                Pager = pager,
                AllCount = await _context.CustomersInfo.CountAsync(),
                BuyersCount = await _context.CustomersInfo.CountAsync(c => c.SalesInvoices.Any()),
                // a customer is "new this month" when their first order is this month
                NewThisMonth = await _context.CustomersInfo.CountAsync(c => c.SalesInvoices.Any() &&
                                                                          c.SalesInvoices.Min(s => s.Date) >= monthStart)
            };

            return View(model);
        }

        // GET: Admin/Customers/Create
        public IActionResult Create()
        {
            return View("Form", new CustomerFormViewModel());
        }

        // POST: Admin/Customers/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "Customer")] CustomerInfo customer, string? after)
        {
            Clean(customer);
            await ValidateCustomer(customer);

            if (!ModelState.IsValid)
                return View("Form", new CustomerFormViewModel { Customer = customer });

            _context.CustomersInfo.Add(customer);
            await _context.SaveChangesAsync();

            TempData["Toast"] = T("Customer \"{0}\" was added.", customer.CustomerName);
            return after == "order"
                ? RedirectToAction("Create", "SalesInvoices", new { customer = customer.CustomerId })
                : RedirectToAction(nameof(Edit), new { id = customer.CustomerId });
        }

        // GET: Admin/Customers/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var customer = await _context.CustomersInfo.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerId == id);
            if (customer == null) return NotFound();

            return View("Form", await LoadForm(customer));
        }

        // POST: Admin/Customers/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind(Prefix = "Customer")] CustomerInfo customer)
        {
            if (id != customer.CustomerId) return NotFound();

            var existing = await _context.CustomersInfo.FindAsync(id);
            if (existing == null) return NotFound();

            Clean(customer);
            await ValidateCustomer(customer);

            if (!ModelState.IsValid)
                return View("Form", await LoadForm(customer));

            existing.CustomerName = customer.CustomerName;
            existing.CustomerEmail = customer.CustomerEmail;
            existing.CustomerPhone = customer.CustomerPhone;
            existing.CustomerAddress = customer.CustomerAddress;
            await _context.SaveChangesAsync();

            TempData["Toast"] = T("\"{0}\" was saved.", existing.CustomerName);
            return RedirectToAction(nameof(Edit), new { id });
        }

        // GET: Admin/Customers/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var customer = await _context.CustomersInfo.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerId == id);
            if (customer == null) return NotFound();

            return View(await LoadForm(customer));
        }

        // POST: Admin/Customers/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var customer = await _context.CustomersInfo.FindAsync(id);
            if (customer == null)
            {
                TempData["Toast"] = T("That customer was already deleted.");
                return RedirectToAction(nameof(Index));
            }

            var orders = await _context.SalesInvoice.CountAsync(s => s.CustomerId == id);
            if (orders > 0)
            {
                TempData["Error"] = T("\"{0}\" has {1}, so the customer can't be deleted. Delete the orders first.", customer.CustomerName, N(orders, "order", "orders"));
                return RedirectToAction(nameof(Delete), new { id });
            }

            _context.CustomersInfo.Remove(customer);
            await _context.SaveChangesAsync();

            TempData["Toast"] = T("Customer \"{0}\" was deleted.", customer.CustomerName);
            return RedirectToAction(nameof(Index));
        }

        // ------------------------------------------------------------------
        private static void Clean(CustomerInfo c)
        {
            c.CustomerName = c.CustomerName?.Trim() ?? "";
            c.CustomerEmail = c.CustomerEmail?.Trim() ?? "";
            c.CustomerPhone = c.CustomerPhone?.Trim() ?? "";
            c.CustomerAddress = c.CustomerAddress?.Trim() ?? "";
        }

        private Task ValidateCustomer(CustomerInfo c)
        {
            if (c.CustomerName.Length > 100)
                ModelState.AddModelError("Customer.CustomerName", T("Keep the name under 100 characters"));
            if (c.CustomerAddress.Length > 250)
                ModelState.AddModelError("Customer.CustomerAddress", T("Keep the address under 250 characters"));

            // Emails are not unique on purpose: the store's checkout keeps a
            // separate customer when the same email comes with another phone.
            return Task.CompletedTask;
        }

        private async Task<CustomerFormViewModel> LoadForm(CustomerInfo customer)
        {
            var model = new CustomerFormViewModel { Customer = customer };
            if (customer.CustomerId > 0)
            {
                model.Orders = await _context.SalesInvoice.AsNoTracking()
                    .Where(s => s.CustomerId == customer.CustomerId)
                    .OrderByDescending(s => s.Date)
                    .ThenByDescending(s => s.SalesInvoiceId)
                    .Select(s => new OrderRow
                    {
                        Id = s.SalesInvoiceId,
                        CustomerId = s.CustomerId,
                        Date = s.Date,
                        DeliveryDate = s.DeliveryDate,
                        Notes = s.Notes ?? "",
                        Units = s.SalesItemBridges.Count,
                        Total = s.SalesItemBridges.Sum(b => (decimal?)b.SalesPrice) ?? 0
                    })
                    .ToListAsync();
            }
            return model;
        }
    }
}
