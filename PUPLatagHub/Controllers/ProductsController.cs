using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PUPLatagHub.Data;
using PUPLatagHub.Models;

namespace PUPLatagHub.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProductsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? searchString, bool? preSaleOnly, int? eventId)
        {
            var query = _context.Products
                .Include(p => p.Seller)
                .Include(p => p.CampusEvent)
                .Include(p => p.Reviews)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
                query = query.Where(p => p.Name.Contains(searchString) || p.Description.Contains(searchString));

            if (preSaleOnly == true)
                query = query.Where(p => p.IsPreSale);

            if (eventId.HasValue)
                query = query.Where(p => p.CampusEventId == eventId.Value);

            return View(await query.ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products
                .Include(p => p.Seller)
                .Include(p => p.CampusEvent)
                .Include(p => p.Reviews)
                    .ThenInclude(r => r.Student)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (product == null) return NotFound();

            return View(product);
        }

        [Authorize]
        public IActionResult Create()
        {
            ViewData["CampusEventId"] = new SelectList(_context.CampusEvents, "Id", "Title");
            return View();
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product)
        {
            product.SellerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            ModelState.Remove("SellerId");

            if (ModelState.IsValid)
            {
                _context.Add(product);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewData["CampusEventId"] = new SelectList(_context.CampusEvents, "Id", "Title", product.CampusEventId);
            return View(product);
        }

        [Authorize]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            if (product.SellerId != User.FindFirstValue(ClaimTypes.NameIdentifier))
                return Forbid();

            ViewData["CampusEventId"] = new SelectList(_context.CampusEvents, "Id", "Title", product.CampusEventId);
            return View(product);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product updatedProduct)
        {
            if (id != updatedProduct.Id) return NotFound();

            var existingProduct = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
            if (existingProduct == null) return NotFound();

            if (existingProduct.SellerId != User.FindFirstValue(ClaimTypes.NameIdentifier))
                return Forbid();

            updatedProduct.SellerId = existingProduct.SellerId;
            ModelState.Remove("SellerId");

            if (ModelState.IsValid)
            {
                _context.Update(updatedProduct);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewData["CampusEventId"] = new SelectList(_context.CampusEvents, "Id", "Title", updatedProduct.CampusEventId);
            return View(updatedProduct);
        }

        [Authorize]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products
                .Include(p => p.Seller)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (product == null) return NotFound();

            if (product.SellerId != User.FindFirstValue(ClaimTypes.NameIdentifier))
                return Forbid();

            return View(product);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                if (product.SellerId != User.FindFirstValue(ClaimTypes.NameIdentifier))
                    return Forbid();

                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}