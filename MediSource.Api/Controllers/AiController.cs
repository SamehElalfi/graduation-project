using MediSource.Api.AI;
using MediSource.Api.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace MediSource.Api.Controllers;

[ApiController]
[Route("api/ai")]
public class AiController(IAiGatewayService ai) : ControllerBase
{
    [HttpPost("product-guidance")]
    public async Task<IActionResult> GetProductGuidance(
        [FromBody] AiGuidanceRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var guidance = await ai.GetProductGuidanceAsync(
            request.Title,
            request.Description,
            request.Category,
            request.Condition,
            ct);

        if (guidance is null)
            return StatusCode(502, new { error = "AI service is temporarily unavailable. Please try again later." });

        return Ok(new AiGuidanceResponse(
            guidance.HowToUse,
            guidance.Tips,
            guidance.Warnings,
            guidance.SuggestedSearchTerms
        ));
    }

    [HttpPost("recommendations")]
    public async Task<IActionResult> GetRecommendations(
        [FromBody] AiRecommendationRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (request.Products.Count == 0)
            return BadRequest(new { error = "At least one product is required." });

        var summaries = request.Products
            .Take(30)
            .Select(p => new ProductSummary(p.Id, p.Title, p.Category))
            .ToList();

        var result = await ai.GetRecommendationsAsync(request.Purpose, summaries, ct);

        if (result is null)
            return StatusCode(502, new { error = "AI service is temporarily unavailable. Please try again later." });

        return Ok(new AiRecommendationResponse(
            result.Summary,
            result.Recommendations
                .Select(r => new RecommendedProductDto(r.ProductId, r.ProductTitle, r.Reason))
                .ToList()
        ));
    }
}
