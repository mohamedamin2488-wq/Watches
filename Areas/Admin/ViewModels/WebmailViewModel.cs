using Watches.Models;

namespace Watches.Areas.Admin.ViewModels
{
    public class WebmailViewModel
    {
        public string Folder { get; set; } = "inbox";
        public string? Search { get; set; }

        public List<ContactMessage> Messages { get; set; } = new();
        public ContactMessage? Open { get; set; }

        public int InboxCount { get; set; }
        public int UnreadCount { get; set; }
        public int StarredCount { get; set; }
        public int TrashCount { get; set; }
        public int TodayCount { get; set; }
    }
}
