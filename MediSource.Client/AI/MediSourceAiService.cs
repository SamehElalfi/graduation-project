using System.Net.Http.Json;
using MediSource.Client.AI;

namespace MediSource.Client.AI;

public sealed class MediSourceAiService(HttpClient http) : IAiService
{
    public async Task<ProductGuidance?> GetProductGuidanceAsync(
        string productTitle,
        string productDescription,
        string category,
        string condition,
        CancellationToken ct = default)
    {
        try
        {
            var response = await http.PostAsJsonAsync("api/ai/product-guidance", new
            {
                title       = productTitle,
                description = productDescription,
                category,
                condition
            }, ct);

            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<ProductGuidance>(cancellationToken: ct);
        }
        catch { return null; }
    }

    public async Task<RecommendationsResult?> GetRecommendationsAsync(
        string purpose,
        IEnumerable<ProductSummaryForAi> products,
        CancellationToken ct = default)
    {
        try
        {
            var response = await http.PostAsJsonAsync("api/ai/recommendations", new
            {
                purpose,
                products = products.Select(p => new { id = p.Id, title = p.Title, category = p.Category }).ToList()
            }, ct);

            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<RecommendationsResult>(cancellationToken: ct);
        }
        catch { return null; }
    }
}
