
namespace MediSource.Api.DTOs;

public record UserProfileResponse(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    DateTime CreatedAt
);

public record UpdateProfileRequest(string FullName);