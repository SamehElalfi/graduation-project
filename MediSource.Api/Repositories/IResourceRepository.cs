using MediSource.Api.Models;

namespace MediSource.Api.Repositories;

public interface IResourceRepository : IRepository<Resource>
{
    Task<List<Resource>> GetByProductAsync(Guid productId);
    Task<Resource?> GetWithProductAsync(Guid id);
}
