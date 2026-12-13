using System.ComponentModel.DataAnnotations;

namespace Watches.Areas.Admin.ViewModels
{
    public class EditUserViewModel
    {
        public string Id { get; set; } = "";

        [Required(ErrorMessage = "Username is required")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be 3–50 characters")]
        [RegularExpression(@"^[a-zA-Z0-9._@+-]+$", ErrorMessage = "Use letters, numbers and . _ @ + - only (no spaces)")]
        [Display(Name = "Username")]
        public string UserName { get; set; } = "";

        [EmailAddress(ErrorMessage = "Enter a valid email")]
        [Display(Name = "Email")]
        public string? Email { get; set; }

        [StringLength(100, MinimumLength = 6, ErrorMessage = "At least 6 characters")]
        [DataType(DataType.Password)]
        [Display(Name = "New password")]
        public string? Password { get; set; }

        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "The passwords do not match")]
        [Display(Name = "Confirm new password")]
        public string? ConfirmPassword { get; set; }

        // read-only info shown on the page
        public List<string> Roles { get; set; } = new();
        public bool IsMe { get; set; }
        public bool IsAdmin { get; set; }
    }
}
