
namespace MediSource.Api.DTOs;

public record CategoryResponse(Guid Id, string Name);

public record CreateCategoryRequest(string Name);

public record UpdateCategoryRequest(string Name);