using System.Net.Http.Json;
using MediSource.Client.Constants;
using MediSource.Client.Repositories.Models;

namespace MediSource.Client.Repositories;

public interface IRatingRepository
{
    Task<ProductRatingsResponse?> GetProductRatingsAsync(Guid productId);
    Task<bool> SubmitAsync(SubmitRatingRequest request);
}

public class RatingRepository(HttpClient http) : IRatingRepository
{
    public async Task<ProductRatingsResponse?> GetProductRatingsAsync(Guid productId)
    {
        try { return await http.GetFromJsonAsync<ProductRatingsResponse>(ApiEndpoints.Ratings.Product(productId)); }
        catch { return null; }
    }

    public async Task<bool> SubmitAsync(SubmitRatingRequest request)
    {
        var response = await http.PostAsJsonAsync(ApiEndpoints.Ratings.BaseUrl, request);
        return response.IsSuccessStatusCode;
    }
}
