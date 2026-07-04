using MediSource.Api.DTOs;
using MediSource.Api.Models;
using MediSource.Api.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace MediSource.Api.Controllers;


[ApiController]
[Route("api/[controller]")]
public class CategoriesController(ICategoryRepository categoryRepo) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoryResponse>>> GetCategories()
    {
        var categories = await categoryRepo.GetAllAsync();
        return Ok(categories.Select(c => new CategoryResponse(c.Id, c.Name)));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CategoryResponse>> GetCategory(Guid id)
    {
        var category = await categoryRepo.GetByIdAsync(id);
        if (category == null) return NotFound();
        return Ok(new CategoryResponse(category.Id, category.Name));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<CategoryResponse>> CreateCategory(CreateCategoryRequest request)
    {
        if (await categoryRepo.NameExistsAsync(request.Name))
            return Conflict(new { error = "Category with this name already exists" });

        var category = new Category { Name = request.Name };
        await categoryRepo.AddAsync(category);
        await categoryRepo.SaveChangesAsync();

        return CreatedAtAction(nameof(GetCategory), new { id = category.Id },
            new CategoryResponse(category.Id, category.Name));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateCategory(Guid id, UpdateCategoryRequest request)
    {
        var category = await categoryRepo.GetByIdAsync(id);
        if (category == null) return NotFound();

        if (await categoryRepo.NameExistsAsync(request.Name, excludeId: id))
            return Conflict(new { error = "Another category with this name already exists" });

        category.Name = request.Name;
        await categoryRepo.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteCategory(Guid id)
    {
        var category = await categoryRepo.GetByIdAsync(id);
        if (category == null) return NotFound();

        if (await categoryRepo.HasProductsAsync(id))
            return Conflict(new { error = "Cannot delete category with linked products" });

        categoryRepo.Remove(category);
        await categoryRepo.SaveChangesAsync();
        return NoContent();
    }
}
