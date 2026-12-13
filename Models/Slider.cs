
using System.ComponentModel.DataAnnotations;

namespace Watches.Models
{
    public class Slider
    {
        [Key]
        public int SliderId { get; set; }
        [Required]
        public string SliderImage { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;
    }
}
