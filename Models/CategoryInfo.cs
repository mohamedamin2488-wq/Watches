using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Watches.Models
{
    public class CategoryInfo
    {
        [Key]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Enter the category name")]
        [Display(Name = "Category name")]
        public string CategoryName { get; set; } = "";

        // القسم ممكن يحتوي على منتجات كتير
        [ValidateNever]
        public ICollection<ItemsInfo> Items { get; set; } = new List<ItemsInfo>();
    }
}
