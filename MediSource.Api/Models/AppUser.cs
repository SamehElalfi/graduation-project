using Microsoft.AspNetCore.Identity;

namespace MediSource.Api.Models;

public enum UserRole { Buyer, Seller, Admin }

public class AppUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Buyer;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

}