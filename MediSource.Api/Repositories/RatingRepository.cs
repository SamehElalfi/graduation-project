using MediSource.Api.Data;
using MediSource.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace MediSource.Api.Repositories;

public class RatingRepository(AppDbContext context) : Repository<Rating>(context), IRatingRepository
{
    public Task<List<Rating>> GetByProductAsync(Guid productId) =>
        Context.Ratings
            .Include(r => r.Reviewer)
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

    public async Task<(double Avg, int Count)?> GetStatsByProductAsync(Guid productId)
    {
        var stats = await Context.Ratings
            .Where(r => r.ProductId == productId)
            .GroupBy(r => 1)
            .Select(g => new { Avg = g.Average(r => (double)r.Stars), Count = g.Count() })
            .FirstOrDefaultAsync();
        return stats == null ? null : (stats.Avg, stats.Count);
    }

    public async Task<(double Avg, int Count)?> GetStatsBySellerAsync(Guid sellerId)
    {
        var stats = await Context.Ratings
            .Where(r => r.SellerId == sellerId)
            .GroupBy(r => 1)
            .Select(g => new { Avg = g.Average(r => (double)r.Stars), Count = g.Count() })
            .FirstOrDefaultAsync();
        return stats == null ? null : (stats.Avg, stats.Count);
    }

    public Task<bool> HasRatedAsync(Guid reviewerId, Guid productId) =>
        Context.Ratings.AnyAsync(r => r.ReviewerId == reviewerId && r.ProductId == productId);

    public Task<bool> BuyerHasConfirmedOrderAsync(Guid buyerId, Guid productId) =>
        Context.OrderItems
            .Include(oi => oi.Order)
            .AnyAsync(oi => oi.ProductId == productId &&
                           oi.Order.BuyerId == buyerId &&
                           oi.Order.Status == OrderStatus.Confirmed);
}
