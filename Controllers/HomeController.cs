using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Watches.Data;
using Watches.Models;

namespace Watches.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly StoreDbContext _context;

        public HomeController(
            ILogger<HomeController> logger,
            StoreDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.Sliders = await _context.Sliders
                .OrderByDescending(s => s.SliderId)
                .ToListAsync();

            // latest 8 products
            ViewBag.LatestWatches = await _context.ItemsInfo
                .Include(item => item.ItemImages)
                .Include(item => item.Category)
                .OrderByDescending(item => item.ItemId)
                .Take(8)
                .ToListAsync();

            // categories that have products, for the "Shop by category" strip
            ViewBag.Categories = await _context.CategoryInfo
                .Where(c => c.Items.Any())
                .Select(c => new CategoryCount
                {
                    Id = c.CategoryId,
                    Name = c.CategoryName,
                    Count = c.Items.Count,
                    Image = c.Items
                        .SelectMany(i => i.ItemImages)
                        .OrderBy(im => im.ImageId)
                        .Select(im => im.ImageName)
                        .FirstOrDefault()
                })
                .OrderByDescending(c => c.Count)
                .ToListAsync();

            return View();
        }

        public IActionResult About()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Contact()
        {
            return View();
        }

        // "Contact Us" form (home page and contact page) → Admin > Webmail
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contact(
            string? name, string? email, string? phone, string? message, string? returnTo)
        {
            name = name?.Trim();
            email = email?.Trim();
            phone = phone?.Trim();
            message = message?.Trim();

            var back = returnTo == "home"
                ? Url.Action(nameof(Index))! + "#contact"
                : Url.Action(nameof(Contact))! + "#contact-form";

            var emailOk = !string.IsNullOrEmpty(email) && new EmailAddressAttribute().IsValid(email);

            if (string.IsNullOrEmpty(name) || !emailOk || string.IsNullOrEmpty(message))
            {
                TempData["ContactError"] = "Please enter your name, a valid email and your message.";
                TempData["ContactName"] = name;
                TempData["ContactEmail"] = email;
                TempData["ContactPhone"] = phone;
                TempData["ContactMessage"] = message;
                return Redirect(back);
            }

            _context.ContactMessages.Add(new ContactMessage
            {
                Name = Cut(name, 100),
                Email = Cut(email!, 150),
                Phone = string.IsNullOrEmpty(phone) ? null : Cut(phone, 30),
                Subject = Cut("Message from " + name, 150),
                Body = Cut(message, 4000),
                CreatedAt = DateTime.Now
            });
            await _context.SaveChangesAsync();

            TempData["ContactSuccess"] = "Thank you! Your message was sent. We'll get back to you soon.";
            return Redirect(back);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        // 404 and other status pages for the store (see Program.cs)
        [Route("/Home/StatusCode")]
        public IActionResult StatusCodePage(int code = 404)
        {
            Response.StatusCode = code is >= 400 and <= 599 ? code : 404;
            ViewData["Code"] = Response.StatusCode;
            return View("StatusCode");
        }

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }

        private static string Cut(string s, int max) => s.Length <= max ? s : s.Substring(0, max);
    }

    public class CategoryCount
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int Count { get; set; }
        public string? Image { get; set; }
    }
}
