using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Watches.Models
{
    public class SalesInvoice
    {
        [Key]
        public int SalesInvoiceId { get; set; }

        // Foreign Key
        [Range(1, int.MaxValue, ErrorMessage = "Choose a customer")]
        [Display(Name = "Customer")]
        public int CustomerId { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Order date")]
        public DateTime Date { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Delivery date")]
        public DateTime? DeliveryDate { get; set; }

        // The column is NOT NULL in the database; empty text is stored as "".
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        [Display(Name = "Notes")]
        public string Notes { get; set; } = "";

        // Navigation Property
        [ValidateNever]
        public CustomerInfo Customer { get; set; } = null!;

        // الفاتورة ممكن تحتوي على منتجات كتير
        [ValidateNever]
        public ICollection<SalesItemBridge> SalesItemBridges { get; set; } = new List<SalesItemBridge>();
    }
}
