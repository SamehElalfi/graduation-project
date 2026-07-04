using System.Net.Http.Json;
using MediSource.Client.Constants;
using MediSource.Client.Repositories.Models;

namespace MediSource.Client.Repositories;

public class UserRepository(HttpClient http) : IUserRepository
{
    public async Task<UserProfileResponse?> GetProfileAsync()
    {
        try
        {
            return await http.GetFromJsonAsync<UserProfileResponse>(ApiEndpoints.Users.Me);
        }
        catch
        {
            return null;
        }
    }

    public async Task<SimpleResult> UpdateProfileAsync(string fullName)
    {
        try
        {
            var response = await http.PutAsJsonAsync(ApiEndpoints.Users.Me, new { fullName });
            return response.IsSuccessStatusCode
                ? new SimpleResult(true)
                : new SimpleResult(false, "Failed to update profile. Please try again.");
        }
        catch
        {
            return new SimpleResult(false, "Unable to reach the server. Check your connection.");
        }
    }
}
