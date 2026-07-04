using MediSource.Api.Data;
using MediSource.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace MediSource.Api.Repositories;

public class ProductRepository(AppDbContext context) : Repository<Product>(context), IProductRepository
{
    public Task<List<Product>> GetFilteredAsync(
        Guid? categoryId, ProductCondition? condition,
        decimal? minPrice, decimal? maxPrice, string? search)
    {
        var query = Context.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .Include(p => p.Ratings)
            .AsQueryable();

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);
        if (condition.HasValue)
            query = query.Where(p => p.Condition == condition.Value);
        if (minPrice.HasValue)
            query = query.Where(p => p.Price >= minPrice.Value);
        if (maxPrice.HasValue)
            query = query.Where(p => p.Price <= maxPrice.Value);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Title.ToLower().Contains(search.ToLower()) ||
                                     p.Description.ToLower().Contains(search.ToLower()));

        return query.ToListAsync();
    }

    public Task<List<Product>> GetBySellerAsync(Guid sellerId) =>
        Context.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .Include(p => p.Ratings)
            .Where(p => p.SellerId == sellerId)
            .ToListAsync();

    public Task<Product?> GetWithDetailsAsync(Guid id) =>
        Context.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .Include(p => p.Resources)
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task LoadReferencesAsync(Product product)
    {
        await Context.Entry(product).Reference(p => p.Category).LoadAsync();
        await Context.Entry(product).Reference(p => p.Seller).LoadAsync();
    }

    public Task<bool> HasOrderItemsAsync(Guid productId) =>
        Context.OrderItems.AnyAsync(oi => oi.ProductId == productId);
}
