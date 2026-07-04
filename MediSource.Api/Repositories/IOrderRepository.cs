using MediSource.Api.Models;

namespace MediSource.Api.Repositories;

public interface IOrderRepository : IRepository<Order>
{
    Task<List<Order>> GetByBuyerAsync(Guid buyerId);
    Task<List<Order>> GetBySellerAsync(Guid sellerId);
    Task<Order?> GetWithItemsAsync(Guid id);
    Task LoadItemsWithProductAsync(Order order);
}
