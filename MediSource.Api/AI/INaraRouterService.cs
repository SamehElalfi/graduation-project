namespace MediSource.Api.AI;

/// <summary>Structured AI guidance returned for a single product.</summary>
public record ProductGuidance(
    string HowToUse,
    List<string> Tips,
    List<string> Warnings,
    List<string> SuggestedSearchTerms
);

/// <summary>Slim product summary sent to the recommendation engine.</summary>
public record ProductSummary(Guid Id, string Title, string Category);

/// <summary>A single product recommendation returned by the AI.</summary>
public record RecommendedProductResult(Guid ProductId, string ProductTitle, string Reason);

/// <summary>AI recommendation results: a summary message and matched products.</summary>
public record RecommendationsResult(string Summary, List<RecommendedProductResult> Recommendations);

/// <summary>
/// Provider-agnostic interface for the AI gateway service.
/// To swap providers: update AiOptions in appsettings.json only.
/// </summary>
public interface IAiGatewayService
{
    Task<ProductGuidance?> GetProductGuidanceAsync(
        string productTitle,
        string productDescription,
        string category,
        string condition,
        CancellationToken ct = default);

    Task<RecommendationsResult?> GetRecommendationsAsync(
        string purpose,
        IReadOnlyList<ProductSummary> products,
        CancellationToken ct = default);
}
