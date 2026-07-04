namespace MediSource.Client.AI;

public record ProductGuidance(
    string HowToUse,
    List<string> Tips,
    List<string> Warnings,
    List<string> SuggestedSearchTerms
);

public record ProductSummaryForAi(Guid Id, string Title, string Category);

public record RecommendedProductResult(Guid ProductId, string ProductTitle, string Reason);

public record RecommendationsResult(string Summary, List<RecommendedProductResult> Recommendations);

public interface IAiService
{
    Task<ProductGuidance?> GetProductGuidanceAsync(
        string productTitle,
        string productDescription,
        string category,
        string condition,
        CancellationToken ct = default);

    Task<RecommendationsResult?> GetRecommendationsAsync(
        string purpose,
        IEnumerable<ProductSummaryForAi> products,
        CancellationToken ct = default);
}
