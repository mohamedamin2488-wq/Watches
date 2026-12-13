using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Watches.Data;
using Watches.Models;
using Watches.Services;

namespace Watches.Controllers
{
    public class CartController : Controller
    {
        private readonly StoreDbContext _context;
        private readonly CartService _cart;
        private readonly ILogger<CartController> _logger;

        public CartController(StoreDbContext context, CartService cart, ILogger<CartController> logger)
        {
            _context = context;
            _cart = cart;
            _logger = logger;
        }

        // GET /cart
        public async Task<IActionResult> Index()
        {
            return View(await _cart.LoadAsync(_context));
        }

        // POST /cart/add  (normal form post, or fetch() with X-Requested-With)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int id, int quantity = 1, bool buyNow = false)
        {
            var item = await _context.ItemsInfo.FindAsync(id);
            var ajax = Request.Headers.XRequestedWith == "XMLHttpRequest";

            if (item == null)
            {
                return ajax ? NotFound(new { error = "This product no longer exists." }) : NotFound();
            }

            if (item.Qty <= 0)
            {
                if (ajax) return BadRequest(new { error = "Sorry, this product is out of stock." });
                TempData["CartError"] = "Sorry, this product is out of stock.";
                return RedirectToAction("Details", "Shop", new { id });
            }

            var already = _cart.Items.TryGetValue(id, out var q) ? q : 0;
            var allowed = Math.Min(item.Qty, CartService.MaxPerItem) - already;
            quantity = Math.Clamp(quantity, 1, CartService.MaxPerItem);

            string? note = null;
            if (allowed <= 0)
            {
                note = $"You already have the maximum available ({already}) in your cart.";
                quantity = 0;
            }
            else if (quantity > allowed)
            {
                note = $"Only {allowed} more available, so we added {allowed}.";
                quantity = allowed;
            }

            if (quantity > 0) _cart.Add(id, quantity);

            if (ajax)
            {
                return Json(new
                {
                    count = _cart.Count,
                    message = note ?? $"\"{item.ItemName}\" was added to your cart.",
                    warning = note != null
                });
            }

            TempData["CartMessage"] = note ?? $"\"{item.ItemName}\" was added to your cart.";
            return buyNow ? RedirectToAction(nameof(Checkout)) : RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int id, int quantity)
        {
            var item = await _context.ItemsInfo.FindAsync(id);
            if (item != null && quantity > item.Qty && item.Qty > 0)
            {
                quantity = item.Qty;
                TempData["CartMessage"] = $"Only {item.Qty} of \"{item.ItemName}\" available.";
            }

            _cart.Set(id, quantity);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int id)
        {
            _cart.Remove(id);
            TempData["CartMessage"] = "Item removed from your cart.";
            return RedirectToAction(nameof(Index));
        }

        // GET /cart/checkout
        public async Task<IActionResult> Checkout()
        {
            var cart = await _cart.LoadAsync(_context);
            if (cart.IsEmpty) return RedirectToAction(nameof(Index));

            ViewBag.Cart = cart;
            return View(new CheckoutViewModel());
        }

        // POST /cart/checkout → creates the customer, the order (invoice) and its lines
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            var cart = await _cart.LoadAsync(_context);
            if (cart.IsEmpty) return RedirectToAction(nameof(Index));

            if (cart.HasProblems)
            {
                ModelState.AddModelError("", "Some items in your cart are no longer available in that quantity. Please review your cart.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Cart = cart;
                return View(model);
            }

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                // 1) take the products out of stock (atomic: fails if someone bought them first)
                foreach (var line in cart.Lines)
                {
                    var qty = line.Quantity;
                    var updated = await _context.ItemsInfo
                        .Where(i => i.ItemId == line.Item.ItemId && i.Qty >= qty)
                        .ExecuteUpdateAsync(s => s.SetProperty(i => i.Qty, i => i.Qty - qty));

                    if (updated == 0)
                    {
                        await tx.RollbackAsync();
                        ModelState.AddModelError("", $"Sorry, \"{line.Item.ItemName}\" just sold out or has fewer items left. Please review your cart.");
                        ViewBag.Cart = await _cart.LoadAsync(_context);
                        return View(model);
                    }
                }

                // 2) the customer (reuse the same email + phone)
                var email = model.Email.Trim();
                var phone = model.Phone.Trim();
                var customer = await _context.CustomersInfo
                    .FirstOrDefaultAsync(c => c.CustomerEmail == email && c.CustomerPhone == phone);

                if (customer == null)
                {
                    customer = new CustomerInfo
                    {
                        CustomerName = model.FullName.Trim(),
                        CustomerEmail = email,
                        CustomerPhone = phone,
                        CustomerAddress = model.FullAddress
                    };
                    _context.CustomersInfo.Add(customer);
                }
                else
                {
                    customer.CustomerName = model.FullName.Trim();
                    customer.CustomerAddress = model.FullAddress;
                }

                // 3) the order: one line per unit (the order lines table has no quantity column)
                var invoice = new SalesInvoice
                {
                    Customer = customer,
                    Date = DateTime.Now,
                    DeliveryDate = null,
                    Notes = "Online order · Cash on delivery · Deliver to: " + model.FullAddress
                            + (string.IsNullOrWhiteSpace(model.Notes) ? "" : " · Customer note: " + model.Notes.Trim()),
                    SalesItemBridges = new List<SalesItemBridge>()
                };

                foreach (var line in cart.Lines)
                {
                    for (var n = 0; n < line.Quantity; n++)
                    {
                        invoice.SalesItemBridges.Add(new SalesItemBridge
                        {
                            ItemId = line.Item.ItemId,
                            SalesPrice = line.Item.SalesPrice
                        });
                    }
                }

                _context.SalesInvoice.Add(invoice);
                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                _cart.Clear();
                TempData["OrderId"] = invoice.SalesInvoiceId;
                return RedirectToAction(nameof(Confirmation), new { id = invoice.SalesInvoiceId });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                _logger.LogError(ex, "Checkout failed");
                ModelState.AddModelError("", "We couldn't place your order right now. Please try again.");
                ViewBag.Cart = await _cart.LoadAsync(_context);
                return View(model);
            }
        }

        // GET /cart/confirmation/12 — only right after placing that order
        public async Task<IActionResult> Confirmation(int id)
        {
            if (TempData.Peek("OrderId") is not int lastId || lastId != id)
            {
                return RedirectToAction("Index", "Home");
            }
            TempData.Keep("OrderId");

            var order = await _context.SalesInvoice
                .Include(s => s.Customer)
                .Include(s => s.SalesItemBridges).ThenInclude(b => b.Item).ThenInclude(i => i.ItemImages)
                .FirstOrDefaultAsync(s => s.SalesInvoiceId == id);

            if (order == null) return RedirectToAction("Index", "Home");

            return View(order);
        }
    }

    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Please enter your full name")]
        [StringLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Please enter your phone number")]
        [Phone(ErrorMessage = "Please enter a valid phone number")]
        [StringLength(30)]
        [Display(Name = "Phone number")]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Please enter your email")]
        [EmailAddress(ErrorMessage = "Please enter a valid email")]
        [StringLength(150)]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Please enter your city")]
        [StringLength(60)]
        public string City { get; set; } = "";

        [Required(ErrorMessage = "Please enter your address")]
        [StringLength(250)]
        [Display(Name = "Street address")]
        public string Address { get; set; } = "";

        [StringLength(500)]
        [Display(Name = "Order notes (optional)")]
        public string? Notes { get; set; }

        public string FullAddress => $"{Address.Trim()}, {City.Trim()}";
    }
}
