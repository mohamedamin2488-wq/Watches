using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Watches.Areas.Admin.ViewModels;
using Watches.Data;
using Watches.Models;

using static Watches.Areas.Admin.Localization.AdminLang;

namespace Watches.Areas.Admin.Controllers
{
    // Inbox for the messages sent from the store's "Contact Us" form
    // (and password-reset requests from the Forgot Password page).
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class WebmailController : Controller
    {
        public static readonly string[] Folders = { "inbox", "unread", "starred", "trash" };

        private readonly StoreDbContext _context;

        public WebmailController(StoreDbContext context)
        {
            _context = context;
        }

        // GET: /Admin/Webmail?folder=inbox&q=...&id=5
        public async Task<IActionResult> Index(string? folder, string? q, int? id)
        {
            folder = Folders.Contains(folder?.ToLower()) ? folder!.ToLower() : "inbox";

            var all = _context.ContactMessages.AsQueryable();

            IQueryable<ContactMessage> list = folder switch
            {
                "unread" => all.Where(m => !m.IsDeleted && !m.IsRead),
                "starred" => all.Where(m => !m.IsDeleted && m.IsStarred),
                "trash" => all.Where(m => m.IsDeleted),
                _ => all.Where(m => !m.IsDeleted)
            };

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                list = list.Where(m =>
                    m.Name.Contains(term) ||
                    m.Subject.Contains(term) ||
                    m.Body.Contains(term) ||
                    (m.Email != null && m.Email.Contains(term)) ||
                    (m.Phone != null && m.Phone.Contains(term)));
            }

            var model = new WebmailViewModel
            {
                Folder = folder,
                Search = q,
                Messages = await list.OrderByDescending(m => m.CreatedAt).Take(200).ToListAsync(),
                InboxCount = await all.CountAsync(m => !m.IsDeleted),
                UnreadCount = await all.CountAsync(m => !m.IsDeleted && !m.IsRead),
                StarredCount = await all.CountAsync(m => !m.IsDeleted && m.IsStarred),
                TrashCount = await all.CountAsync(m => m.IsDeleted),
                TodayCount = await all.CountAsync(m => !m.IsDeleted && m.CreatedAt >= DateTime.Today),
            };

            if (id.HasValue)
            {
                var open = await _context.ContactMessages.FindAsync(id.Value);
                if (open == null)
                {
                    return NotFound();
                }

                // Opening a message marks it as read
                if (!open.IsRead)
                {
                    open.IsRead = true;
                    await _context.SaveChangesAsync();
                    model.UnreadCount = Math.Max(0, model.UnreadCount - 1);
                    var inList = model.Messages.FirstOrDefault(m => m.ContactMessageId == open.ContactMessageId);
                    if (inList != null) inList.IsRead = true;
                }

                model.Open = open;
            }

            ViewData["Title"] = T("Webmail");
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStar(int id, string? folder, string? q, bool stay = false)
        {
            var msg = await _context.ContactMessages.FindAsync(id);
            if (msg == null) return NotFound();

            msg.IsStarred = !msg.IsStarred;
            await _context.SaveChangesAsync();

            return Back(folder, q, stay ? id : null);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkUnread(int id, string? folder, string? q)
        {
            var msg = await _context.ContactMessages.FindAsync(id);
            if (msg == null) return NotFound();

            msg.IsRead = false;
            await _context.SaveChangesAsync();

            TempData["Toast"] = T("Marked as unread");
            return Back(folder, q, null);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllRead()
        {
            var unread = await _context.ContactMessages.Where(m => !m.IsRead && !m.IsDeleted).ToListAsync();
            unread.ForEach(m => m.IsRead = true);
            await _context.SaveChangesAsync();

            TempData["Toast"] = unread.Count == 0 ? T("No unread messages") : T("{0} marked as read", N(unread.Count, "message", "messages"));
            return RedirectToAction(nameof(Index));
        }

        // Move to Trash
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string? folder, string? q)
        {
            var msg = await _context.ContactMessages.FindAsync(id);
            if (msg == null) return NotFound();

            msg.IsDeleted = true;
            await _context.SaveChangesAsync();

            TempData["Toast"] = T("Message moved to Trash");
            return Back(folder, q, null);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id)
        {
            var msg = await _context.ContactMessages.FindAsync(id);
            if (msg == null) return NotFound();

            msg.IsDeleted = false;
            await _context.SaveChangesAsync();

            TempData["Toast"] = T("Message restored to Inbox");
            return Back("trash", null, null);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteForever(int id)
        {
            var msg = await _context.ContactMessages.FindAsync(id);
            if (msg == null) return NotFound();

            _context.ContactMessages.Remove(msg);
            await _context.SaveChangesAsync();

            TempData["Toast"] = T("Message deleted permanently");
            return Back("trash", null, null);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EmptyTrash()
        {
            var trash = await _context.ContactMessages.Where(m => m.IsDeleted).ToListAsync();
            _context.ContactMessages.RemoveRange(trash);
            await _context.SaveChangesAsync();

            TempData["Toast"] = trash.Count == 0 ? T("Trash is already empty") : T("Trash emptied");
            return Back("trash", null, null);
        }

        private IActionResult Back(string? folder, string? q, int? id)
        {
            return RedirectToAction(nameof(Index), new
            {
                folder = string.IsNullOrEmpty(folder) || folder == "inbox" ? null : folder,
                q = string.IsNullOrWhiteSpace(q) ? null : q,
                id
            });
        }
    }
}
