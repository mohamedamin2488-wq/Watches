using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Watches.Models
{
    public class ItemImages
    {
        [Key]
        public int ImageId { get; set; }

        // Web path of the picture, e.g. "/Images/Items/abc.png"
        [ValidateNever]
        public string ImageName { get; set; } = "";

        // Foreign Key
        [Range(1, int.MaxValue, ErrorMessage = "Choose a product")]
        [Display(Name = "Product")]
        public int ItemId { get; set; }

        // Navigation Property
        [ValidateNever]
        public ItemsInfo Item { get; set; } = null!;
    }
}
