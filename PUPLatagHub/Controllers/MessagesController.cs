using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PUPLatagHub.Data;
using PUPLatagHub.Models;

namespace PUPLatagHub.Controllers
{
    [Authorize]
    public class MessagesController : Controller
    {
        private const int MaxMessageLength = 500;
        private readonly ApplicationDbContext _context;

        public MessagesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Messages/Chat?preOrderId=5
        [HttpGet]
        public async Task<IActionResult> Chat(int preOrderId)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId))
                return Challenge();

            var preOrder = await _context.PreOrders
                .AsNoTracking()
                .Include(po => po.Product)
                    .ThenInclude(p => p!.Seller)
                .Include(po => po.Buyer)
                .FirstOrDefaultAsync(po => po.Id == preOrderId);

            if (preOrder == null || preOrder.Product == null)
                return NotFound();

            bool isBuyer = preOrder.BuyerId == currentUserId;
            bool isSeller = preOrder.Product.SellerId == currentUserId;

            if (!isBuyer && !isSeller)
                return Forbid();

            var messages = await _context.OrderMessages
                .AsNoTracking()
                .Include(m => m.Sender)
                .Where(m => m.PreOrderId == preOrderId)
                .OrderBy(m => m.SentAt)
                .ThenBy(m => m.Id)
                .ToListAsync();

            var otherParty = isSeller ? preOrder.Buyer : preOrder.Product.Seller;

            var model = new OrderChatViewModel
            {
                PreOrder = preOrder,
                Messages = messages,
                CurrentUserId = currentUserId,
                IsSeller = isSeller,
                OtherPartyName = otherParty?.FullName ?? (isSeller ? "PUP Buyer" : "PUP Seller"),
                OtherPartyBlock = otherParty?.CourseYearBlock ?? "PUP Iskolar"
            };

            return View(model);
        }

        // POST: /Messages/Send
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(int preOrderId, string? content)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId))
                return Challenge();

            var preOrder = await _context.PreOrders
                .Include(po => po.Product)
                .FirstOrDefaultAsync(po => po.Id == preOrderId);

            if (preOrder == null || preOrder.Product == null)
                return NotFound();

            bool isBuyer = preOrder.BuyerId == currentUserId;
            bool isSeller = preOrder.Product.SellerId == currentUserId;

            if (!isBuyer && !isSeller)
                return Forbid();

            var trimmedContent = content?.Trim() ?? string.Empty;

            if (string.IsNullOrEmpty(trimmedContent))
            {
                TempData["Error"] = "Please enter a message before sending.";
                return RedirectToAction(nameof(Chat), new { preOrderId });
            }

            if (trimmedContent.Length > MaxMessageLength)
            {
                TempData["Error"] = $"Messages cannot exceed {MaxMessageLength} characters.";
                return RedirectToAction(nameof(Chat), new { preOrderId });
            }

            var message = new OrderMessage
            {
                PreOrderId = preOrderId,
                SenderId = currentUserId,
                Content = trimmedContent,
                SentAt = DateTime.UtcNow
            };

            _context.OrderMessages.Add(message);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Chat), new { preOrderId });
        }
    }

    public class OrderChatViewModel
    {
        public PreOrder PreOrder { get; set; } = new();
        public List<OrderMessage> Messages { get; set; } = new();
        public string CurrentUserId { get; set; } = string.Empty;
        public bool IsSeller { get; set; }
        public string OtherPartyName { get; set; } = string.Empty;
        public string OtherPartyBlock { get; set; } = string.Empty;
    }
}