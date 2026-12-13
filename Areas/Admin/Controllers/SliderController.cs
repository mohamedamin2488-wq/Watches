using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Watches.Areas.Admin.ViewModels;
using Watches.Data;
using Watches.Models;
using Watches.Services;

using static Watches.Areas.Admin.Localization.AdminLang;

namespace Watches.Areas.Admin.Controllers
{
    // The slides of the big carousel on the store's home page.
    // Slider.SliderImage holds only the file name (wwwroot/Images/Sliders/...).
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class SliderController : Controller
    {
        private const string Folder = "Sliders";

        private readonly StoreDbContext _context;
        private readonly ImageStorage _images;

        public SliderController(StoreDbContext context, ImageStorage images)
        {
            _context = context;
            _images = images;
        }

        // GET: Admin/Slider
        public async Task<IActionResult> Index()
        {
            var slides = await _context.Sliders.AsNoTracking().OrderBy(s => s.SliderId).ToListAsync();
            return View(slides);
        }

        // GET: Admin/Slider/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View("Form", new SlideFormViewModel());
        }

        // POST: Admin/Slider/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SlideFormViewModel model, IFormFile? ImageFile)
        {
            model.SliderId = 0;
            model.Description = model.Description?.Trim();

            var err = ImageStorage.Validate(ImageFile);
            if (err != null) ModelState.AddModelError("ImageFile", err);

            if (!ModelState.IsValid)
                return View("Form", model);

            var slide = new Slider
            {
                SliderImage = await _images.SaveAsync(ImageFile!, Folder),
                Description = model.Description ?? ""
            };
            _context.Sliders.Add(slide);
            await _context.SaveChangesAsync();

            TempData["Toast"] = T("Slide added. It now shows on the store's home page.");
            return RedirectToAction(nameof(Index));
        }

        // GET: Admin/Slider/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var slide = await _context.Sliders.AsNoTracking().FirstOrDefaultAsync(s => s.SliderId == id);
            if (slide == null) return NotFound();

            return View("Form", new SlideFormViewModel
            {
                SliderId = slide.SliderId,
                Description = slide.Description,
                CurrentImage = slide.SliderImage
            });
        }

        // POST: Admin/Slider/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SlideFormViewModel model, IFormFile? ImageFile)
        {
            var slide = await _context.Sliders.FindAsync(id);
            if (slide == null) return NotFound();

            model.SliderId = id;
            model.CurrentImage = slide.SliderImage;
            model.Description = model.Description?.Trim();

            if (ImageFile != null && ImageFile.Length > 0)
            {
                var err = ImageStorage.Validate(ImageFile);
                if (err != null) ModelState.AddModelError("ImageFile", err);
            }

            if (!ModelState.IsValid)
                return View("Form", model);

            string? oldImage = null;
            if (ImageFile != null && ImageFile.Length > 0)
            {
                oldImage = slide.SliderImage;
                slide.SliderImage = await _images.SaveAsync(ImageFile, Folder);
            }

            slide.Description = model.Description ?? "";
            await _context.SaveChangesAsync();
            _images.Delete(oldImage, Folder);

            TempData["Toast"] = T("Slide saved.");
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Slider/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var slide = await _context.Sliders.FindAsync(id);
            if (slide == null)
            {
                TempData["Toast"] = T("That slide was already deleted.");
                return RedirectToAction(nameof(Index));
            }

            _context.Sliders.Remove(slide);
            await _context.SaveChangesAsync();
            _images.Delete(slide.SliderImage, Folder);

            TempData["Toast"] = T("Slide deleted.");
            return RedirectToAction(nameof(Index));
        }
    }
}
