using System.ComponentModel.DataAnnotations;

namespace MediSource.Api.DTOs;

// ── AI Guidance DTOs ──────────────────────────────────────────────────────────

/// <summary>Request body the client sends to POST /api/ai/product-guidance.</summary>
public record AiGuidanceRequest(
    [Required, MaxLength(200)] string Title,
    [Required, MaxLength(4000)] string Description,
    [Required, MaxLength(100)] string Category,
    [MaxLength(50)] string Condition = "New"
);

/// <summary>Response the API returns to the client.</summary>
public record AiGuidanceResponse(
    string HowToUse,
    List<string> Tips,
    List<string> Warnings,
    List<string> SuggestedSearchTerms
);

// ── AI Recommendation DTOs ────────────────────────────────────────────────────

public record AiProductItem(Guid Id, string Title, string Category);

public record AiRecommendationRequest(
    [Required, MaxLength(500)] string Purpose,
    [Required] List<AiProductItem> Products
);

public record RecommendedProductDto(Guid ProductId, string ProductTitle, string Reason);

public record AiRecommendationResponse(string Summary, List<RecommendedProductDto> Recommendations);
