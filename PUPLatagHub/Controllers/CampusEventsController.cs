using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PUPLatagHub.Data;
using PUPLatagHub.Models;

namespace PUPLatagHub.Controllers
{
    public class CampusEventsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CampusEventsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var events = await _context.CampusEvents
                .Include(e => e.Products)
                .OrderBy(e => e.EventDate)
                .ToListAsync();

            return View(events);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var campusEvent = await _context.CampusEvents
                .Include(e => e.Products)
                    .ThenInclude(p => p.Seller)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (campusEvent == null) return NotFound();

            return View(campusEvent);
        }

        [Authorize]
        public IActionResult Create() => View();

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CampusEvent campusEvent)
        {
            if (ModelState.IsValid)
            {
                _context.Add(campusEvent);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(campusEvent);
        }

        [Authorize]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var campusEvent = await _context.CampusEvents.FindAsync(id);
            if (campusEvent == null) return NotFound();

            return View(campusEvent);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CampusEvent campusEvent)
        {
            if (id != campusEvent.Id) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(campusEvent);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(campusEvent);
        }

        [Authorize]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var campusEvent = await _context.CampusEvents
                .FirstOrDefaultAsync(e => e.Id == id);

            if (campusEvent == null) return NotFound();

            return View(campusEvent);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var campusEvent = await _context.CampusEvents.FindAsync(id);
            if (campusEvent != null)
            {
                _context.CampusEvents.Remove(campusEvent);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}