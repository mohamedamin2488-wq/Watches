using System.ComponentModel.DataAnnotations;

namespace Watches.Models
{
    // A message sent to the store: from the "Contact Us" form on the website,
    // or a password-reset request from the dashboard. Shown in Admin > Webmail.
    public class ContactMessage
    {
        [Key]
        public int ContactMessageId { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; } = "";

        [EmailAddress, StringLength(150)]
        public string? Email { get; set; }

        [StringLength(30)]
        public string? Phone { get; set; }

        [Required, StringLength(150)]
        public string Subject { get; set; } = "";

        [Required, StringLength(4000)]
        public string Body { get; set; } = "";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public bool IsRead { get; set; }

        public bool IsStarred { get; set; }

        // Moved to Trash (can be restored or deleted forever)
        public bool IsDeleted { get; set; }
    }
}
