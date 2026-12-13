using System.ComponentModel.DataAnnotations;

namespace Watches.Areas.Admin.ViewModels
{
    // Forgot Password page: sends a reset request to the admins' Webmail.
    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "Enter your username or email")]
        [StringLength(150)]
        [Display(Name = "Username or email")]
        public string UserNameOrEmail { get; set; } = "";

        [StringLength(500)]
        [Display(Name = "Message (optional)")]
        public string? Note { get; set; }
    }
}
