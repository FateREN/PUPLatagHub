using Microsoft.AspNetCore.Mvc;
using PUPLatagHub.Services;

namespace PUPLatagHub.Controllers
{
    public class LeaderboardController : Controller
    {
        private readonly SellerStatsService _sellerStatsService;

        public LeaderboardController(SellerStatsService sellerStatsService)
        {
            _sellerStatsService = sellerStatsService;
        }

        public async Task<IActionResult> Index()
        {
            var topSellers = await _sellerStatsService.GetWeeklyLeaderboardAsync(10);
            return View(topSellers);
        }
    }
}