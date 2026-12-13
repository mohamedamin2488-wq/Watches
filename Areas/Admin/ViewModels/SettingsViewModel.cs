using System.ComponentModel.DataAnnotations;

namespace Watches.Areas.Admin.ViewModels
{
    public class SettingsViewModel
    {
        public string ActiveSection { get; set; } = "profile";

        public ProfileSettingsModel Profile { get; set; } = new();
        public PasswordSettingsModel Password { get; set; } = new();

        // read-only info
        public string UserId { get; set; } = "";
        public IList<string> Roles { get; set; } = new List<string>();
        public int UsersCount { get; set; }
    }

    public class ProfileSettingsModel
    {
        [Required(ErrorMessage = "Username is required")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be 3–50 characters")]
        [RegularExpression(@"^[a-zA-Z0-9._@+-]+$", ErrorMessage = "Use letters, numbers and . _ @ + - only (no spaces)")]
        [Display(Name = "Username")]
        public string UserName { get; set; } = "";

        [EmailAddress(ErrorMessage = "Enter a valid email")]
        [Display(Name = "Email")]
        public string? Email { get; set; }

        [Phone(ErrorMessage = "Enter a valid phone number")]
        [Display(Name = "Phone")]
        public string? PhoneNumber { get; set; }
    }

    public class PasswordSettingsModel
    {
        [Required(ErrorMessage = "Enter your current password")]
        [DataType(DataType.Password)]
        [Display(Name = "Current password")]
        public string CurrentPassword { get; set; } = "";

        [Required(ErrorMessage = "Enter a new password")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "At least 6 characters")]
        [DataType(DataType.Password)]
        [Display(Name = "New password")]
        public string NewPassword { get; set; } = "";

        [Required(ErrorMessage = "Confirm the new password")]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "The passwords do not match")]
        [Display(Name = "Confirm new password")]
        public string ConfirmPassword { get; set; } = "";
    }
}
