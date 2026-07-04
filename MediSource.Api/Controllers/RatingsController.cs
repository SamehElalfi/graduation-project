using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediSource.Api.DTOs;
using MediSource.Api.Models;
using MediSource.Api.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediSource.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RatingsController(IRatingRepository ratingRepo, IProductRepository productRepo) : ControllerBase
{
    [HttpGet("product/{productId:guid}")]
    public async Task<ActionResult<ProductRatingsResponse>> GetProductRatings(Guid productId)
    {
        var ratings = await ratingRepo.GetByProductAsync(productId);
        double avg = ratings.Count > 0 ? ratings.Average(r => r.Stars) : 0;

        bool canRate = false, hasRated = false;
        var userId = GetUserId();
        if (userId.HasValue)
        {
            hasRated = ratings.Any(r => r.ReviewerId == userId.Value);
            if (!hasRated)
                canRate = await ratingRepo.BuyerHasConfirmedOrderAsync(userId.Value, productId);
        }

        return Ok(new ProductRatingsResponse(
            avg, ratings.Count, canRate, hasRated,
            ratings.Select(r => new RatingResponse(r.Id, r.Reviewer.FullName, r.Stars, r.Comment, r.CreatedAt))));
    }

    [HttpGet("seller/{sellerId:guid}")]
    public async Task<ActionResult<SellerRatingsResponse>> GetSellerRatings(Guid sellerId)
    {
        var stats = await ratingRepo.GetStatsBySellerAsync(sellerId);
        return Ok(new SellerRatingsResponse(stats?.Avg ?? 0, stats?.Count ?? 0));
    }

    [HttpPost]
    [Authorize(Roles = "Buyer")]
    public async Task<ActionResult> Submit(SubmitRatingRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        if (request.Stars is < 1 or > 5)
            return BadRequest(new { error = "Stars must be between 1 and 5" });

        var product = await productRepo.GetByIdAsync(request.ProductId);
        if (product == null)
            return NotFound(new { error = "Product not found" });

        if (!await ratingRepo.BuyerHasConfirmedOrderAsync(userId.Value, request.ProductId))
            return BadRequest(new { error = "You can only rate products from confirmed orders" });

        if (await ratingRepo.HasRatedAsync(userId.Value, request.ProductId))
            return Conflict(new { error = "You have already rated this product" });

        await ratingRepo.AddAsync(new Rating
        {
            ProductId  = request.ProductId,
            ReviewerId = userId.Value,
            SellerId   = product.SellerId,
            Stars      = request.Stars,
            Comment    = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim()
        });

        await ratingRepo.SaveChangesAsync();
        return Ok();
    }

    private Guid? GetUserId()
    {
        var idClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                   ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idClaim, out var id) ? id : null;
    }
}
