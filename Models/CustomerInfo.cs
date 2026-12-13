using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Watches.Models
{
    public class CustomerInfo
    {
        [Key]
        public int CustomerId { get; set; }

        [Required(ErrorMessage = "Enter the customer's name")]
        [Display(Name = "Full name")]
        public string CustomerName { get; set; } = "";

        [Required(ErrorMessage = "Enter a phone number")]
        [RegularExpression(@"^[0-9+\-\s()]{6,20}$", ErrorMessage = "Enter a valid phone number")]
        [Display(Name = "Phone")]
        public string CustomerPhone { get; set; } = "";

        [Required(ErrorMessage = "Enter the address")]
        [Display(Name = "Address")]
        public string CustomerAddress { get; set; } = "";

        [Required(ErrorMessage = "Enter an email address")]
        [EmailAddress(ErrorMessage = "Enter a valid email address")]
        [Display(Name = "Email")]
        public string CustomerEmail { get; set; } = "";

        // العميل ممكن يكون عنده فواتير كتير
        [ValidateNever]
        public ICollection<SalesInvoice> SalesInvoices { get; set; } = new List<SalesInvoice>();
    }
}
