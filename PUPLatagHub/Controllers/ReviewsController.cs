using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PUPLatagHub.Data;
using PUPLatagHub.Models;
using PUPLatagHub.Services;

namespace PUPLatagHub.Controllers
{
    [Authorize]
    public class ReviewsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly SellerStatsService _sellerStatsService;

        public ReviewsController(ApplicationDbContext context, SellerStatsService sellerStatsService)
        {
            _context = context;
            _sellerStatsService = sellerStatsService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int productId, int rating, string comment)
        {
            var review = new Review
            {
                ProductId = productId,
                StudentId = User.FindFirstValue(ClaimTypes.NameIdentifier)!,
                Rating = rating,
                Comment = comment,
                CreatedAt = DateTime.Now
            };

            if (TryValidateModel(review))
            {
                _context.Reviews.Add(review);
                await _context.SaveChangesAsync();

                var product = await _context.Products.FindAsync(productId);
                if (product != null)
                {
                    await _sellerStatsService.EvaluateTrustedSellerBadgeAsync(product.SellerId);
                }
            }

            return RedirectToAction("Details", "Products", new { id = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, int rating, string comment)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review == null) return NotFound();

            if (review.StudentId != User.FindFirstValue(ClaimTypes.NameIdentifier))
                return Forbid();

            review.Rating = rating;
            review.Comment = comment;
            await _context.SaveChangesAsync();

            var product = await _context.Products.FindAsync(review.ProductId);
            if (product != null)
            {
                await _sellerStatsService.EvaluateTrustedSellerBadgeAsync(product.SellerId);
            }

            return RedirectToAction("Details", "Products", new { id = review.ProductId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review == null) return NotFound();

            if (review.StudentId != User.FindFirstValue(ClaimTypes.NameIdentifier))
                return Forbid();

            int productId = review.ProductId;
            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();

            var product = await _context.Products.FindAsync(productId);
            if (product != null)
            {
                await _sellerStatsService.EvaluateTrustedSellerBadgeAsync(product.SellerId);
            }

            return RedirectToAction("Details", "Products", new { id = productId });
        }
    }
}