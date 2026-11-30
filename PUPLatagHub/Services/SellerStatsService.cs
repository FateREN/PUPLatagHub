using Microsoft.EntityFrameworkCore;
using PUPLatagHub.Data;

namespace PUPLatagHub.Services
{
    public class SellerStatsService
    {
        private readonly ApplicationDbContext _context;

        public SellerStatsService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<SellerLeaderboardEntry>> GetWeeklyLeaderboardAsync(int top = 10)
        {
            var today = DateTime.Today;
            int daysSinceMonday = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
            var weekStart = today.AddDays(-daysSinceMonday);

            var topSales = await _context.PreOrders
                .AsNoTracking()
                .Where(po => po.Status == "Completed" && po.OrderDate >= weekStart)
                .GroupBy(po => po.Product!.SellerId)
                .Select(g => new
                {
                    SellerId = g.Key,
                    WeeklyRevenue = g.Sum(po => po.TotalPrice),
                    WeeklyItemsSold = g.Sum(po => po.Quantity),
                    CompletedOrders = g.Count()
                })
                .OrderByDescending(x => x.WeeklyRevenue)
                .ThenByDescending(x => x.WeeklyItemsSold)
                .Take(top)
                .ToListAsync();

            var sellerIds = topSales.Select(x => x.SellerId).ToList();

            var sellers = await _context.Users
                .AsNoTracking()
                .Where(u => sellerIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id);

            var leaderboard = new List<SellerLeaderboardEntry>();
            int rank = 1;

            foreach (var item in topSales)
            {
                if (sellers.TryGetValue(item.SellerId, out var seller))
                {
                    leaderboard.Add(new SellerLeaderboardEntry
                    {
                        Rank = rank++,
                        SellerId = seller.Id,
                        FullName = seller.FullName,
                        CourseYearBlock = seller.CourseYearBlock,
                        IsTrustedSeller = seller.IsTrustedSeller,
                        WeeklyRevenue = item.WeeklyRevenue,
                        WeeklyItemsSold = item.WeeklyItemsSold,
                        CompletedOrders = item.CompletedOrders
                    });
                }
            }

            return leaderboard;
        }

        public async Task EvaluateTrustedSellerBadgeAsync(string sellerId)
        {
            var seller = await _context.Users.FindAsync(sellerId);
            if (seller == null) return;

            int totalItemsSold = await _context.PreOrders
                .Where(po => po.Product!.SellerId == sellerId && po.Status == "Completed")
                .SumAsync(po => (int?)po.Quantity) ?? 0;

            var sellerReviews = _context.Reviews
                .Where(r => r.Product!.SellerId == sellerId);

            int reviewCount = await sellerReviews.CountAsync();
            double averageRating = reviewCount > 0
                ? await sellerReviews.AverageAsync(r => (double)r.Rating)
                : 0;

            seller.IsTrustedSeller = totalItemsSold >= 10 && reviewCount >= 3 && averageRating >= 4.5;
            await _context.SaveChangesAsync();
        }
    }

    public class SellerLeaderboardEntry
    {
        public int Rank { get; set; }
        public string SellerId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string CourseYearBlock { get; set; } = string.Empty;
        public bool IsTrustedSeller { get; set; }
        public decimal WeeklyRevenue { get; set; }
        public int WeeklyItemsSold { get; set; }
        public int CompletedOrders { get; set; }
    }
}