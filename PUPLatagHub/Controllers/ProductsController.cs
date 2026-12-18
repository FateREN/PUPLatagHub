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
        private const int MaxProductImages = 5;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public ProductsController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public async Task<IActionResult> Index(
            string? searchString,
            bool? preSaleOnly,
            int? eventId,
            string? listingType,
            string? category,
            string? campus,
            string? condition,
            string? budget)
        {
            var query = _context.Products
                .Include(p => p.Seller)
                .Include(p => p.CampusEvent)
                .Include(p => p.Reviews)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                query = query.Where(p =>
                    p.Name.Contains(searchString) ||
                    p.Description.Contains(searchString) ||
                    p.Category.Contains(searchString) ||
                    p.Campus.Contains(searchString));
            }

            if (preSaleOnly == true)
                query = query.Where(p => p.IsPreSale);

            if (eventId.HasValue)
                query = query.Where(p => p.CampusEventId == eventId.Value);

            if (!string.IsNullOrWhiteSpace(listingType))
                query = query.Where(p => p.ListingType == listingType);

            if (!string.IsNullOrWhiteSpace(category))
                query = query.Where(p => p.Category == category);

            if (!string.IsNullOrWhiteSpace(campus))
                query = query.Where(p => p.Campus == campus);

            if (!string.IsNullOrWhiteSpace(condition))
                query = query.Where(p => p.Condition == condition);

            if (!string.IsNullOrWhiteSpace(budget))
            {
                query = budget switch
                {
                    "Under PHP 500" => query.Where(p => p.Price < 500),
                    "PHP 500 - 2,000" => query.Where(p => p.Price >= 500 && p.Price <= 2000),
                    "PHP 2,000+" => query.Where(p => p.Price > 2000),
                    _ => query
                };
            }

            // Pass active filters back to the view so dropdowns stay selected
            ViewBag.SearchString = searchString;
            ViewBag.PreSaleOnly = preSaleOnly;
            ViewBag.EventId = eventId;
            ViewBag.ListingType = listingType;
            ViewBag.Category = category;
            ViewBag.Campus = campus;
            ViewBag.Condition = condition;
            ViewBag.Budget = budget;

            return View(await query.OrderByDescending(p => p.Id).ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products
                .Include(p => p.Seller)
                .Include(p => p.CampusEvent)
                .Include(p => p.Images)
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
        public async Task<IActionResult> Create(Product product, List<IFormFile>? imageFiles)
        {
            product.SellerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            ModelState.Remove("SellerId");

            var validFiles = imageFiles?
                .Where(f => f != null && f.Length > 0)
                .ToList() ?? new List<IFormFile>();

            if (validFiles.Count > MaxProductImages)
            {
                ModelState.AddModelError("Images", $"You can upload a maximum of {MaxProductImages} images per listing.");
            }
            else
            {
                var fileError = ValidateUploadedImages(validFiles);
                if (fileError != null)
                {
                    ModelState.AddModelError("Images", fileError);
                }
            }

            if (ModelState.IsValid)
            {
                var savedPaths = await SaveUploadedImagesAsync(validFiles);

                for (int i = 0; i < savedPaths.Count; i++)
                {
                    product.Images.Add(new ProductImage
                    {
                        ImageUrl = savedPaths[i],
                        DisplayOrder = i
                    });
                }

                if (savedPaths.Any())
                {
                    product.ImageUrl = savedPaths[0];
                }

                try
                {
                    _context.Add(product);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch
                {
                    foreach (var path in savedPaths)
                        DeleteUploadedImageIfExists(path);
                    throw;
                }
            }

            ViewData["CampusEventId"] = new SelectList(_context.CampusEvents, "Id", "Title", product.CampusEventId);
            return View(product);
        }

        [Authorize]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (product == null) return NotFound();

            if (product.SellerId != User.FindFirstValue(ClaimTypes.NameIdentifier))
                return Forbid();

            ViewData["CampusEventId"] = new SelectList(_context.CampusEvents, "Id", "Title", product.CampusEventId);
            return View(product);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            Product updatedProduct,
            List<IFormFile>? imageFiles,
            int[]? removeImageIds)
        {
            if (id != updatedProduct.Id) return NotFound();

            var existingProduct = await _context.Products
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (existingProduct == null) return NotFound();

            if (existingProduct.SellerId != User.FindFirstValue(ClaimTypes.NameIdentifier))
                return Forbid();

            updatedProduct.SellerId = existingProduct.SellerId;
            ModelState.Remove("SellerId");

            var toRemove = existingProduct.Images
                .Where(i => removeImageIds != null && removeImageIds.Contains(i.Id))
                .ToList();

            var validNewFiles = imageFiles?
                .Where(f => f != null && f.Length > 0)
                .ToList() ?? new List<IFormFile>();

            var keptCount = existingProduct.Images.Count - toRemove.Count;
            if (keptCount + validNewFiles.Count > MaxProductImages)
            {
                ModelState.AddModelError("Images",
                    $"Maximum of {MaxProductImages} images per listing. You are keeping {keptCount} and tried to add {validNewFiles.Count}.");
            }
            else
            {
                var fileError = ValidateUploadedImages(validNewFiles);
                if (fileError != null)
                {
                    ModelState.AddModelError("Images", fileError);
                }
            }

            if (ModelState.IsValid)
            {
                var savedPaths = await SaveUploadedImagesAsync(validNewFiles);
                var removedPaths = toRemove.Select(i => i.ImageUrl).ToList();

                foreach (var img in toRemove)
                {
                    existingProduct.Images.Remove(img);
                    _context.ProductImages.Remove(img);
                }

                var nextOrder = existingProduct.Images
                    .Select(i => i.DisplayOrder)
                    .DefaultIfEmpty(-1)
                    .Max() + 1;

                foreach (var path in savedPaths)
                {
                    existingProduct.Images.Add(new ProductImage
                    {
                        ProductId = existingProduct.Id,
                        ImageUrl = path,
                        DisplayOrder = nextOrder++
                    });
                }

                existingProduct.Name = updatedProduct.Name;
                existingProduct.Description = updatedProduct.Description;
                existingProduct.Price = updatedProduct.Price;
                existingProduct.StockQuantity = updatedProduct.StockQuantity;
                existingProduct.IsPreSale = updatedProduct.IsPreSale;
                existingProduct.ListingType = updatedProduct.ListingType;
                existingProduct.Category = updatedProduct.Category;
                existingProduct.Campus = updatedProduct.Campus;
                existingProduct.Condition = updatedProduct.Condition;
                existingProduct.CampusEventId = updatedProduct.CampusEventId;

                if (toRemove.Any() || savedPaths.Any())
                {
                    var firstRemaining = existingProduct.Images
                        .OrderBy(i => i.DisplayOrder)
                        .ThenBy(i => i.Id)
                        .FirstOrDefault();
                    existingProduct.ImageUrl = firstRemaining?.ImageUrl;
                }

                try
                {
                    await _context.SaveChangesAsync();
                }
                catch
                {
                    foreach (var path in savedPaths)
                        DeleteUploadedImageIfExists(path);
                    throw;
                }

                foreach (var oldPath in removedPaths)
                    DeleteUploadedImageIfExists(oldPath);

                return RedirectToAction(nameof(Index));
            }

            updatedProduct.Images = existingProduct.Images;
            updatedProduct.ImageUrl = existingProduct.ImageUrl;
            ViewData["CampusEventId"] = new SelectList(_context.CampusEvents, "Id", "Title", updatedProduct.CampusEventId);
            return View(updatedProduct);
        }

        [Authorize]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products
                .Include(p => p.Seller)
                .Include(p => p.Images)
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
            var product = await _context.Products
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product != null)
            {
                if (product.SellerId != User.FindFirstValue(ClaimTypes.NameIdentifier))
                    return Forbid();

                var pathsToDelete = product.Images
                    .Select(i => i.ImageUrl)
                    .Append(product.ImageUrl)
                    .Where(u => !string.IsNullOrWhiteSpace(u))
                    .Distinct()
                    .ToList();

                _context.Products.Remove(product);
                await _context.SaveChangesAsync();

                foreach (var path in pathsToDelete)
                    DeleteUploadedImageIfExists(path);
            }

            return RedirectToAction(nameof(Index));
        }

        private string? ValidateUploadedImages(List<IFormFile> files)
        {
            const long maxBytes = 5 * 1024 * 1024; // 5 MB per image
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };

            foreach (var file in files)
            {
                if (file.Length > maxBytes)
                    return $"'{file.FileName}' exceeds the 5 MB limit.";

                var ext = Path.GetExtension(file.FileName);
                if (string.IsNullOrWhiteSpace(ext) || !allowedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
                    return $"'{file.FileName}' is not supported. Use JPG, PNG, or WEBP.";
            }

            return null;
        }

        private async Task<List<string>> SaveUploadedImagesAsync(List<IFormFile> files)
        {
            var savedPaths = new List<string>();
            if (!files.Any())
                return savedPaths;

            var webRoot = string.IsNullOrWhiteSpace(_env.WebRootPath)
                ? Path.Combine(_env.ContentRootPath, "wwwroot")
                : _env.WebRootPath;

            var uploadsFolder = Path.Combine(webRoot, "images", "uploads");
            Directory.CreateDirectory(uploadsFolder);

            try
            {
                foreach (var file in files)
                {
                    var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                    var uniqueFileName = $"{Guid.NewGuid():N}{ext}";
                    var fullPath = Path.Combine(uploadsFolder, uniqueFileName);

                    await using var stream = new FileStream(fullPath, FileMode.Create);
                    await file.CopyToAsync(stream);

                    savedPaths.Add($"uploads/{uniqueFileName}");
                }

                return savedPaths;
            }
            catch
            {
                foreach (var path in savedPaths)
                    DeleteUploadedImageIfExists(path);
                throw;
            }
        }

        private void DeleteUploadedImageIfExists(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl) || !imageUrl.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase))
                return;

            var webRoot = string.IsNullOrWhiteSpace(_env.WebRootPath)
                ? Path.Combine(_env.ContentRootPath, "wwwroot")
                : _env.WebRootPath;

            var fileName = Path.GetFileName(imageUrl);
            var fullPath = Path.Combine(webRoot, "images", "uploads", fileName);
            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
        }
    }
}