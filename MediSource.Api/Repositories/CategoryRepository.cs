using MediSource.Api.Data;
using MediSource.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace MediSource.Api.Repositories;

public class CategoryRepository(AppDbContext context) : Repository<Category>(context), ICategoryRepository
{
    public Task<List<Category>> GetAllAsync() =>
        Context.Categories.ToListAsync();

    public Task<bool> NameExistsAsync(string name, Guid? excludeId = null) =>
        excludeId.HasValue
            ? Context.Categories.AnyAsync(c => c.Name.ToLower() == name.ToLower() && c.Id != excludeId.Value)
            : Context.Categories.AnyAsync(c => c.Name.ToLower() == name.ToLower());

    public Task<bool> HasProductsAsync(Guid categoryId) =>
        Context.Products.AnyAsync(p => p.CategoryId == categoryId);
}
