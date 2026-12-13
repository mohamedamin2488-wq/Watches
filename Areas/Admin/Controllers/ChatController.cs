using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Watches.Areas.Admin.ViewModels;
using Watches.Data;
using Watches.Models;

using static Watches.Areas.Admin.Localization.AdminLang;

namespace Watches.Areas.Admin.Controllers
{
    // Internal chat between the dashboard users.
    // The page polls /Admin/Chat/Poll every few seconds for new messages.
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ChatController : Controller
    {
        private const int MaxLength = 2000;

        private readonly StoreDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ChatController(StoreDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Admin/Chat?id={userId}
        public async Task<IActionResult> Index(string? id)
        {
            var me = _userManager.GetUserId(User)!;

            var model = new ChatViewModel
            {
                MyId = me,
                Contacts = await GetContactsAsync(me)
            };

            if (!string.IsNullOrEmpty(id))
            {
                var other = await _userManager.FindByIdAsync(id);
                if (other == null || other.Id == me || !await _userManager.IsInRoleAsync(other, "Admin"))
                {
                    // plain URL: RedirectToAction would keep the bad {id} and loop
                    TempData["Toast"] = T("That user can't be messaged.");
                    return LocalRedirect("~/Admin/Chat");
                }

                model.Other = other;
                model.Messages = await _context.ChatMessages
                    .Where(m => (m.SenderId == me && m.ReceiverId == id) ||
                                (m.SenderId == id && m.ReceiverId == me))
                    .OrderByDescending(m => m.ChatMessageId)
                    .Take(200)
                    .OrderBy(m => m.ChatMessageId)
                    .ToListAsync();

                await MarkReadAsync(me, id);

                var c = model.Contacts.FirstOrDefault(x => x.UserId == id);
                if (c != null) c.Unread = 0;
            }

            ViewData["Title"] = T("Team chat");
            return View(model);
        }

        // GET: /Admin/Chat/Poll?id={userId}&afterId=123
        // New messages in the open conversation + fresh contact list.
        [HttpGet]
        public async Task<IActionResult> Poll(string? id, int afterId = 0)
        {
            var me = _userManager.GetUserId(User)!;
            var messages = new List<object>();

            if (!string.IsNullOrEmpty(id))
            {
                messages = (await _context.ChatMessages
                    .Where(m => m.ChatMessageId > afterId &&
                                ((m.SenderId == me && m.ReceiverId == id) ||
                                 (m.SenderId == id && m.ReceiverId == me)))
                    .OrderBy(m => m.ChatMessageId)
                    .Take(200)
                    .ToListAsync())
                    .Select(m => ToJson(m, me))
                    .ToList();

                await MarkReadAsync(me, id);
            }

            var contacts = await GetContactsAsync(me);

            // Has the other side read my messages? (for the ✓✓ ticks)
            var lastReadByOther = string.IsNullOrEmpty(id) ? 0 :
                await _context.ChatMessages
                    .Where(m => m.SenderId == me && m.ReceiverId == id && m.IsRead)
                    .MaxAsync(m => (int?)m.ChatMessageId) ?? 0;

            return Json(new
            {
                messages,
                lastReadByOther,
                totalUnread = contacts.Sum(c => c.Unread),
                contacts = contacts.Select(c => new
                {
                    c.UserId,
                    c.UserName,
                    c.LastText,
                    lastAt = c.LastAt?.ToString("o"),
                    c.LastFromMe,
                    c.Unread
                })
            });
        }

        // POST: /Admin/Chat/Send  (id, text)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(string id, string text)
        {
            var me = _userManager.GetUserId(User)!;
            text = (text ?? "").Trim();

            if (string.IsNullOrEmpty(text))
            {
                return BadRequest(new { error = T("Message is empty.") });
            }

            if (text.Length > MaxLength)
            {
                return BadRequest(new { error = T("Message is too long (max {0} characters).", MaxLength) });
            }

            var receiver = await _userManager.FindByIdAsync(id);
            if (id == me || receiver == null || !await _userManager.IsInRoleAsync(receiver, "Admin"))
            {
                return BadRequest(new { error = T("This user cannot receive chat messages.") });
            }

            var msg = new ChatMessage
            {
                SenderId = me,
                ReceiverId = id,
                Text = text,
                SentAt = DateTime.Now
            };

            _context.ChatMessages.Add(msg);
            await _context.SaveChangesAsync();

            return Json(ToJson(msg, me));
        }

        private async Task MarkReadAsync(string me, string other)
        {
            await _context.ChatMessages
                .Where(m => m.SenderId == other && m.ReceiverId == me && !m.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, true));
        }

        private static object ToJson(ChatMessage m, string me) => new
        {
            id = m.ChatMessageId,
            text = m.Text,
            at = m.SentAt.ToString("o"),
            mine = m.SenderId == me,
            read = m.IsRead
        };

        // Every other user, with the last message and unread count.
        // People you talked to most recently come first.
        private async Task<List<ChatContact>> GetContactsAsync(string me)
        {
            // Only accounts that can log in to the dashboard (Admin role)
            var users = (await _userManager.GetUsersInRoleAsync("Admin"))
                .Where(u => u.Id != me)
                .Select(u => new { u.Id, u.UserName })
                .ToList();

            var mine = await _context.ChatMessages
                .Where(m => m.SenderId == me || m.ReceiverId == me)
                .GroupBy(m => m.SenderId == me ? m.ReceiverId : m.SenderId)
                .Select(g => new
                {
                    Other = g.Key,
                    LastId = g.Max(m => m.ChatMessageId),
                    Unread = g.Count(m => m.ReceiverId == me && !m.IsRead)
                })
                .ToListAsync();

            var lastIds = mine.Select(x => x.LastId).ToList();
            var lastMessages = await _context.ChatMessages
                .Where(m => lastIds.Contains(m.ChatMessageId))
                .ToDictionaryAsync(m => m.ChatMessageId);

            return users
                .Select(u =>
                {
                    var info = mine.FirstOrDefault(x => x.Other == u.Id);
                    var last = info != null && lastMessages.TryGetValue(info.LastId, out var lm) ? lm : null;
                    return new ChatContact
                    {
                        UserId = u.Id,
                        UserName = u.UserName ?? "(no name)",
                        LastText = last?.Text,
                        LastAt = last?.SentAt,
                        LastFromMe = last?.SenderId == me,
                        Unread = info?.Unread ?? 0
                    };
                })
                .OrderByDescending(c => c.LastAt ?? DateTime.MinValue)
                .ThenBy(c => c.UserName)
                .ToList();
        }
    }
}
