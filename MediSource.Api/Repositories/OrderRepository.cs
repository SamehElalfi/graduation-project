using MediSource.Api.Data;
using MediSource.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace MediSource.Api.Repositories;

public class OrderRepository(AppDbContext context) : Repository<Order>(context), IOrderRepository
{
    public Task<List<Order>> GetByBuyerAsync(Guid buyerId) =>
        Context.Orders
            .Where(o => o.BuyerId == buyerId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

    public Task<List<Order>> GetBySellerAsync(Guid sellerId) =>
        Context.Orders
            .IgnoreQueryFilters()
            .Include(o => o.Buyer)
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
            .Where(o => o.Items.Any(i => i.Product.SellerId == sellerId))
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

    public Task<Order?> GetWithItemsAsync(Guid id) =>
        Context.Orders
            .IgnoreQueryFilters()
            .Include(o => o.Buyer)
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

    public Task LoadItemsWithProductAsync(Order order) =>
        Context.Entry(order).Collection(o => o.Items).Query()
            .IgnoreQueryFilters()
            .Include(i => i.Product)
            .LoadAsync();
}
