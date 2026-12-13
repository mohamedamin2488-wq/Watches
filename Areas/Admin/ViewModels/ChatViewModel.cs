using Microsoft.AspNetCore.Identity;
using Watches.Models;

namespace Watches.Areas.Admin.ViewModels
{
    public class ChatViewModel
    {
        public string MyId { get; set; } = "";
        public List<ChatContact> Contacts { get; set; } = new();
        public IdentityUser? Other { get; set; }
        public List<ChatMessage> Messages { get; set; } = new();
    }

    public class ChatContact
    {
        public string UserId { get; set; } = "";
        public string UserName { get; set; } = "";
        public string? LastText { get; set; }
        public DateTime? LastAt { get; set; }
        public bool LastFromMe { get; set; }
        public int Unread { get; set; }
    }
}
