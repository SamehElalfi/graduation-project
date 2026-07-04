using MediSource.Client.Repositories.Models;

namespace MediSource.Client.Repositories;

public interface IUserRepository
{
    Task<UserProfileResponse?> GetProfileAsync();
    Task<SimpleResult> UpdateProfileAsync(string fullName);
}
