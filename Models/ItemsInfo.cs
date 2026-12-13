using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace Watches.Models
{
    public class ItemsInfo
    {
        [Key]
        public int ItemId { get; set; }

        [Required(ErrorMessage = "Enter the product name")]
        [Display(Name = "Product name")]
        public string ItemName { get; set; } = "";

        [Range(0.01, 10_000_000, ErrorMessage = "Enter a price greater than 0")]
        [Display(Name = "Price")]
        public decimal SalesPrice { get; set; }

        [Range(0, 1_000_000, ErrorMessage = "Quantity can't be negative")]
        [Display(Name = "Quantity in stock")]
        public int Qty { get; set; }

        // Foreign Key
        [Range(1, int.MaxValue, ErrorMessage = "Choose a category")]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }

        // Navigation Property
        [ValidateNever]
        public CategoryInfo Category { get; set; } = null!;

        // المنتج ممكن يكون له صور كتير
        [ValidateNever]
        public ICollection<ItemImages> ItemImages { get; set; } = new List<ItemImages>();

        // المنتج ممكن يظهر في فواتير كتير
        [ValidateNever]
        public ICollection<SalesItemBridge> SalesItemBridges { get; set; } = new List<SalesItemBridge>();
    }
}
