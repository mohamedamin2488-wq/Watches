using System.ComponentModel.DataAnnotations;

namespace Watches.Models
{
    // A chat message between two dashboard users (Admin > Chat).
    public class ChatMessage
    {
        [Key]
        public int ChatMessageId { get; set; }

        // IdentityUser.Id of the sender / receiver
        [Required, StringLength(450)]
        public string SenderId { get; set; } = "";

        [Required, StringLength(450)]
        public string ReceiverId { get; set; } = "";

        [Required, StringLength(2000)]
        public string Text { get; set; } = "";

        public DateTime SentAt { get; set; } = DateTime.Now;

        public bool IsRead { get; set; }
    }
}
