using MediSource.Api.Data;
using MediSource.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace MediSource.Api.Repositories;

public class UserRepository(AppDbContext context) : IUserRepository
{
    public Task<AppUser?> FindByEmailAsync(string email) =>
        context.Users.FirstOrDefaultAsync(u => u.Email == email);

    public async Task<AppUser?> FindByIdAsync(Guid id) =>
        await context.Users.FindAsync(id);
}
