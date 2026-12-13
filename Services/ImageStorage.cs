namespace Watches.Services
{
    // Saves and deletes uploaded pictures under wwwroot/Images/{folder}.
    // Used by the dashboard for product images and slider images.
    public class ImageStorage
    {
        public const long MaxBytes = 5 * 1024 * 1024; // 5 MB
        public static readonly string[] Extensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        public const string Accept = ".jpg,.jpeg,.png,.webp,.gif";

        private readonly IWebHostEnvironment _env;

        public ImageStorage(IWebHostEnvironment env)
        {
            _env = env;
        }

        // null when the file is fine, otherwise a message for the user
        public static string? Validate(IFormFile? file)
        {
            if (file == null || file.Length == 0)
                return Watches.Areas.Admin.Localization.AdminLang.T("Please choose an image.");

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!Extensions.Contains(ext))
                return Watches.Areas.Admin.Localization.AdminLang.T("\"{0}\" is not a supported image. Use JPG, PNG, WEBP or GIF.", file.FileName);

            if (file.Length > MaxBytes)
                return Watches.Areas.Admin.Localization.AdminLang.T("\"{0}\" is larger than 5 MB.", file.FileName);

            if (!string.IsNullOrEmpty(file.ContentType) &&
                !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                return Watches.Areas.Admin.Localization.AdminLang.T("\"{0}\" is not an image.", file.FileName);

            return null;
        }

        // Returns the new file name (e.g. "3f2a….png"). Call Validate first.
        public async Task<string> SaveAsync(IFormFile file, string folder)
        {
            var dir = Path.Combine(_env.WebRootPath, "Images", folder);
            Directory.CreateDirectory(dir);

            var name = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();
            await using var stream = new FileStream(Path.Combine(dir, name), FileMode.CreateNew);
            await file.CopyToAsync(stream);
            return name;
        }

        // Accepts a bare file name or a path like "/Images/Items/x.png".
        public void Delete(string? nameOrPath, string folder)
        {
            if (string.IsNullOrWhiteSpace(nameOrPath)) return;

            var file = Path.GetFileName(nameOrPath);
            if (string.IsNullOrEmpty(file)) return;

            var full = Path.Combine(_env.WebRootPath, "Images", folder, file);
            try
            {
                if (File.Exists(full)) File.Delete(full);
            }
            catch (IOException)
            {
                // file in use – leave it, the database row is what matters
            }
        }
    }
}
