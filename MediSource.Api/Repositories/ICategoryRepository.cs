using MediSource.Api.Models;

namespace MediSource.Api.Repositories;

public interface ICategoryRepository : IRepository<Category>
{
    Task<List<Category>> GetAllAsync();
    Task<bool> NameExistsAsync(string name, Guid? excludeId = null);
    Task<bool> HasProductsAsync(Guid categoryId);
}
