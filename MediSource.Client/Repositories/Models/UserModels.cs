namespace MediSource.Client.Repositories.Models;

public record UserProfileResponse(Guid Id, string FullName, string Email, string Role, DateTime CreatedAt);
