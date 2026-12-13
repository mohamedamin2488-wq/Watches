using System.ComponentModel.DataAnnotations;

namespace Watches.Areas.Admin.ViewModels
{
    // Admin > Users > Add user. New users get the Admin role (only admins
    // can sign in to the dashboard).
    public class CreateUserViewModel
    {
        [Required(ErrorMessage = "Username is required")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be 3–50 characters")]
        [RegularExpression(@"^[a-zA-Z0-9._@+-]+$", ErrorMessage = "Use letters, numbers and . _ @ + - only (no spaces)")]
        [Display(Name = "Username")]
        public string UserName { get; set; } = "";

        [EmailAddress(ErrorMessage = "Enter a valid email")]
        [Display(Name = "Email (optional)")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "At least 6 characters")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Confirm the password")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "The passwords do not match")]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = "";
    }
}
