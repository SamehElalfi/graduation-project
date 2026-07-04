using MediSource.Api.Models;

namespace MediSource.Api.Repositories;

public interface IProductRepository : IRepository<Product>
{
    Task<List<Product>> GetFilteredAsync(
        Guid? categoryId, ProductCondition? condition,
        decimal? minPrice, decimal? maxPrice, string? search);
    Task<List<Product>> GetBySellerAsync(Guid sellerId);
    Task<Product?> GetWithDetailsAsync(Guid id);
    Task LoadReferencesAsync(Product product);
    Task<bool> HasOrderItemsAsync(Guid productId);
}
