using MediSource.Api.Data;
using MediSource.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace MediSource.Api.Repositories;

public class ResourceRepository(AppDbContext context) : Repository<Resource>(context), IResourceRepository
{
    public Task<List<Resource>> GetByProductAsync(Guid productId) =>
        Context.Resources
            .Where(r => r.ProductId == productId)
            .ToListAsync();

    public Task<Resource?> GetWithProductAsync(Guid id) =>
        Context.Resources
            .Include(r => r.Product)
            .FirstOrDefaultAsync(r => r.Id == id);
}
