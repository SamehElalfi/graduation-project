using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediSource.Api.DTOs;
using MediSource.Api.Models;
using MediSource.Api.Repositories;
using MediSource.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediSource.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController(
    IProductRepository productRepo,
    IRatingRepository ratingRepo,
    IAppwriteStorageService appwriteStorage) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductResponse>>> GetProducts(
        [FromQuery] Guid? category,
        [FromQuery] string? condition,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] string? search)
    {
        ProductCondition? parsedCondition = null;
        if (!string.IsNullOrWhiteSpace(condition) &&
            Enum.TryParse<ProductCondition>(condition, true, out var pc))
            parsedCondition = pc;

        var products = await productRepo.GetFilteredAsync(category, parsedCondition, minPrice, maxPrice, search);
        return Ok(products.Select(MapToResponse));
    }

    [HttpGet("my")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<ActionResult<IEnumerable<ProductResponse>>> GetMyProducts()
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var products = await productRepo.GetBySellerAsync(userId.Value);
        return Ok(products.Select(MapToResponse));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProductDetailResponse>> GetProduct(Guid id)
    {
        var product = await productRepo.GetWithDetailsAsync(id);
        if (product == null) return NotFound();

        var productStats = await ratingRepo.GetStatsByProductAsync(id);
        var sellerStats  = await ratingRepo.GetStatsBySellerAsync(product.SellerId);

        var resources = product.Resources
            .Select(r => new ResourceResponse(r.Id, r.Type.ToString(), r.Url, r.ProductId))
            .ToList();

        return Ok(new ProductDetailResponse(
            product.Id, product.Title, product.Description, product.Price, product.Stock,
            product.Condition.ToString(), product.CreatedAt, product.CategoryId, product.Category.Name,
            product.SellerId, product.Seller.FullName, product.Seller.Email!, product.ImageUrl, resources,
            productStats?.Avg ?? 0, productStats?.Count ?? 0,
            sellerStats?.Avg ?? 0, sellerStats?.Count ?? 0));
    }

    [HttpPost]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<ActionResult<ProductResponse>> CreateProduct(CreateProductRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        if (!Enum.TryParse<ProductCondition>(request.Condition, true, out var condition))
            return BadRequest(new { error = "Invalid condition" });

        var product = new Product
        {
            Title = request.Title, Description = request.Description,
            Price = request.Price, Stock = request.Stock,
            Condition = condition, CategoryId = request.CategoryId,
            ImageUrl = request.ImageUrl,
            SellerId = userId.Value
        };

        await productRepo.AddAsync(product);
        await productRepo.SaveChangesAsync();
        await productRepo.LoadReferencesAsync(product);

        return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, new ProductResponse(
            product.Id, product.Title, product.Description, product.Price, product.Stock,
            product.Condition.ToString(), product.CreatedAt, product.CategoryId,
            product.Category.Name, product.SellerId, product.Seller.FullName, product.ImageUrl, 0, 0));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<IActionResult> UpdateProduct(Guid id, UpdateProductRequest request)
    {
        var product = await productRepo.GetByIdAsync(id);
        if (product == null || product.IsDeleted) return NotFound();

        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var userRole = User.FindFirstValue(ClaimTypes.Role);
        if (product.SellerId != userId.Value && userRole != "Admin")
            return Forbid();

        if (!Enum.TryParse<ProductCondition>(request.Condition, true, out var condition))
            return BadRequest(new { error = "Invalid condition" });

        product.Title = request.Title; product.Description = request.Description;
        product.Price = request.Price; product.Stock = request.Stock;
        product.Condition = condition; product.CategoryId = request.CategoryId;
        product.ImageUrl = request.ImageUrl;

        await productRepo.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<IActionResult> DeleteProduct(Guid id)
    {
        var product = await productRepo.GetByIdAsync(id);
        if (product == null || product.IsDeleted) return NotFound();

        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var userRole = User.FindFirstValue(ClaimTypes.Role);
        if (product.SellerId != userId.Value && userRole != "Admin")
            return Forbid();

        if (await productRepo.HasOrderItemsAsync(id))
        {
            // Product has purchase history — soft delete to preserve order records
            product.IsDeleted = true;
            product.Stock = 0;
        }
        else
        {
            productRepo.Remove(product);
        }

        await productRepo.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("upload-image")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<ActionResult> UploadImage(IFormFile file)
    {
        if (file.Length > 5 * 1024 * 1024)
            return BadRequest(new { error = "File size cannot exceed 5MB." });

        if (!file.ContentType.StartsWith("image/"))
            return BadRequest(new { error = "Only image files are allowed." });

        try
        {
            var fileId = await appwriteStorage.UploadFileAsync(file);
            var url = appwriteStorage.GetViewUrl(fileId);
            return Ok(new { url });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "Failed to upload image. " + ex.Message });
        }
    }

    private static ProductResponse MapToResponse(Product p) => new(
        p.Id, p.Title, p.Description, p.Price, p.Stock, p.Condition.ToString(),
        p.CreatedAt, p.CategoryId, p.Category.Name, p.SellerId, p.Seller.FullName, p.ImageUrl,
        p.Ratings.Count > 0 ? p.Ratings.Average(r => (double)r.Stars) : 0.0,
        p.Ratings.Count);

    private Guid? GetUserId()
    {
        var idClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                   ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idClaim, out var id) ? id : null;
    }
}
