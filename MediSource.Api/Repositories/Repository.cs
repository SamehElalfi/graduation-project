using System.Linq.Expressions;
using MediSource.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace MediSource.Api.Repositories;

public abstract class Repository<T>(AppDbContext context) : IRepository<T> where T : class
{
    protected readonly AppDbContext Context = context;

    public async Task<T?> GetByIdAsync(Guid id) => await Context.Set<T>().FindAsync(id);

    public async Task AddAsync(T entity) => await Context.Set<T>().AddAsync(entity);

    public void Remove(T entity) => Context.Set<T>().Remove(entity);

    public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate) =>
        Context.Set<T>().AnyAsync(predicate);

    public Task<int> SaveChangesAsync() => Context.SaveChangesAsync();
}
