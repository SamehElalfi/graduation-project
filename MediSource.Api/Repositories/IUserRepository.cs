using MediSource.Api.Models;

namespace MediSource.Api.Repositories;

public interface IUserRepository
{
    Task<AppUser?> FindByEmailAsync(string email);
    Task<AppUser?> FindByIdAsync(Guid id);
}
