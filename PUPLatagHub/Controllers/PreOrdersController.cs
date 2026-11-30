using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PUPLatagHub.Data;
using PUPLatagHub.Models;
using PUPLatagHub.Services;

namespace PUPLatagHub.Controllers
{
    [Authorize]
    public class PreOrdersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly SellerStatsService _sellerStatsService;

        public PreOrdersController(ApplicationDbContext context, SellerStatsService sellerStatsService)
        {
            _context = context;
            _sellerStatsService = sellerStatsService;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var myOrders = await _context.PreOrders
                .Include(po => po.Product)
                    .ThenInclude(p => p!.Seller)
                .Where(po => po.BuyerId == userId)
                .OrderByDescending(po => po.OrderDate)
                .ToListAsync();

            ViewBag.IncomingOrders = await _context.PreOrders
                .Include(po => po.Product)
                .Include(po => po.Buyer)
                .Where(po => po.Product!.SellerId == userId)
                .OrderByDescending(po => po.OrderDate)
                .ToListAsync();

            return View(myOrders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int productId, int quantity, string pickupLocation)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product == null) return NotFound();

            var buyerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            if (product.SellerId == buyerId)
            {
                TempData["Error"] = "You cannot pre-order your own listing.";
                return RedirectToAction("Details", "Products", new { id = productId });
            }

            if (quantity <= 0 || product.StockQuantity < quantity)
            {
                TempData["Error"] = "Not enough stock available for this pre-order.";
                return RedirectToAction("Details", "Products", new { id = productId });
            }

            var preOrder = new PreOrder
            {
                ProductId = productId,
                BuyerId = buyerId,
                Quantity = quantity,
                TotalPrice = product.Price * quantity,
                PickupLocation = pickupLocation,
                Status = "Pending",
                OrderDate = DateTime.Now
            };

            product.StockQuantity -= quantity;

            _context.PreOrders.Add(preOrder);
            _context.Products.Update(product);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Pre-order submitted successfully!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var preOrder = await _context.PreOrders
                .Include(po => po.Product)
                .FirstOrDefaultAsync(po => po.Id == id);

            if (preOrder == null) return NotFound();

            if (preOrder.Product?.SellerId != User.FindFirstValue(ClaimTypes.NameIdentifier))
                return Forbid();

            preOrder.Status = status;
            await _context.SaveChangesAsync();

            if (status == "Completed" && preOrder.Product != null)
            {
                await _sellerStatsService.EvaluateTrustedSellerBadgeAsync(preOrder.Product.SellerId);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var preOrder = await _context.PreOrders
                .Include(po => po.Product)
                .FirstOrDefaultAsync(po => po.Id == id);

            if (preOrder == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (preOrder.BuyerId != userId && preOrder.Product?.SellerId != userId)
                return Forbid();

            if (preOrder.Status == "Pending" && preOrder.Product != null)
            {
                preOrder.Product.StockQuantity += preOrder.Quantity;
                _context.PreOrders.Remove(preOrder);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}