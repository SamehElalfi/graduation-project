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
public class ResourcesController(
    IResourceRepository resourceRepo,
    IProductRepository productRepo,
    IAppwriteStorageService appwriteStorage) : ControllerBase
{
    [HttpGet("{productId}")]
    public async Task<ActionResult<IEnumerable<ResourceResponse>>> GetResources(Guid productId)
    {
        if (!await productRepo.AnyAsync(p => p.Id == productId))
            return NotFound(new { error = "Product not found" });

        var resources = await resourceRepo.GetByProductAsync(productId);
        return Ok(resources.Select(r => new ResourceResponse(r.Id, r.Type.ToString(), r.Url, r.ProductId)));
    }

    [HttpPost]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<ActionResult<ResourceResponse>> CreateResource(CreateResourceRequest request)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var product = await productRepo.GetByIdAsync(request.ProductId);
        if (product == null) return NotFound(new { error = "Product not found" });

        var userRole = User.FindFirstValue(ClaimTypes.Role);
        if (product.SellerId != userId.Value && userRole != "Admin")
            return Forbid();

        if (!Enum.TryParse<ResourceType>(request.Type, true, out var type))
            return BadRequest(new { error = "Invalid resource type. Use 'Pdf' or 'Link'" });

        var resource = new Resource { Type = type, Url = request.Url, ProductId = request.ProductId };
        await resourceRepo.AddAsync(resource);
        await resourceRepo.SaveChangesAsync();

        return CreatedAtAction(nameof(GetResources), new { productId = resource.ProductId },
            new ResourceResponse(resource.Id, resource.Type.ToString(), resource.Url, resource.ProductId));
    }

    [HttpPost("upload")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<ActionResult<ResourceResponse>> UploadResource([FromForm] Guid productId, IFormFile file)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var product = await productRepo.GetByIdAsync(productId);
        if (product == null) return NotFound(new { error = "Product not found" });

        var userRole = User.FindFirstValue(ClaimTypes.Role);
        if (product.SellerId != userId.Value && userRole != "Admin")
            return Forbid();

        if (file.Length > 10 * 1024 * 1024)
            return BadRequest(new { error = "File size cannot exceed 10MB." });

        try
        {
            var fileId = await appwriteStorage.UploadFileAsync(file);
            var url = appwriteStorage.GetViewUrl(fileId);

            var resource = new Resource { Type = ResourceType.Pdf, Url = url, ProductId = productId };
            await resourceRepo.AddAsync(resource);
            await resourceRepo.SaveChangesAsync();

            return CreatedAtAction(nameof(GetResources), new { productId = resource.ProductId },
                new ResourceResponse(resource.Id, resource.Type.ToString(), resource.Url, resource.ProductId));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "Failed to upload file to storage. " + ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<IActionResult> DeleteResource(Guid id)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var resource = await resourceRepo.GetWithProductAsync(id);
        if (resource == null) return NotFound();

        var userRole = User.FindFirstValue(ClaimTypes.Role);
        if (resource.Product.SellerId != userId.Value && userRole != "Admin")
            return Forbid();

        if (resource.Url.Contains("/storage/buckets/"))
        {
            var parts = resource.Url.Split("/files/");
            if (parts.Length > 1)
            {
                var idPart = parts[1].Split('/')[0];
                try { await appwriteStorage.DeleteFileAsync(idPart); } catch { /* ignore */ }
            }
        }

        resourceRepo.Remove(resource);
        await resourceRepo.SaveChangesAsync();
        return NoContent();
    }

    private Guid? GetUserId()
    {
        var idClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                   ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(idClaim, out var id) ? id : null;
    }
}
