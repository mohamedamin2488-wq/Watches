using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Watches.Models
{
    // One unit of a product in an order (the table has no quantity column,
    // so 3 pieces of the same product are 3 rows).
    public class SalesItemBridge
    {
        [Key]
        public int BridgeId { get; set; }

        // Foreign Key
        public int ItemId { get; set; }

        // Foreign Key
        public int SalesInvoiceId { get; set; }

        public decimal SalesPrice { get; set; }

        // Navigation Properties
        [ValidateNever]
        public ItemsInfo Item { get; set; } = null!;

        [ValidateNever]
        public SalesInvoice SalesInvoice { get; set; } = null!;
    }
}
