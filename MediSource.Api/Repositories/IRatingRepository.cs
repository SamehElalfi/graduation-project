using MediSource.Api.Models;

namespace MediSource.Api.Repositories;

public interface IRatingRepository : IRepository<Rating>
{
    Task<List<Rating>> GetByProductAsync(Guid productId);
    Task<(double Avg, int Count)?> GetStatsByProductAsync(Guid productId);
    Task<(double Avg, int Count)?> GetStatsBySellerAsync(Guid sellerId);
    Task<bool> HasRatedAsync(Guid reviewerId, Guid productId);
    Task<bool> BuyerHasConfirmedOrderAsync(Guid buyerId, Guid productId);
}
