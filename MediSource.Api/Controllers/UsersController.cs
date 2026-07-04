
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediSource.Api.DTOs;
using Microsoft.AspNetCore.Identity;
using MediSource.Api.Models;

namespace MediSource.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly UserManager<AppUser> _userManager;

    public UsersController(UserManager<AppUser> userManager) => _userManager = userManager;

    // GET /api/users/me
    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        var user = await GetCurrentUser();
        if (user is null) return NotFound();

        return Ok(new UserProfileResponse(
            user.Id, user.FullName, user.Email ?? string.Empty, user.Role.ToString(), user.CreatedAt));
    }

    // PUT /api/users/me
    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe(UpdateProfileRequest request)
    {
        var user = await GetCurrentUser();
        if (user is null) return NotFound();

        user.FullName = request.FullName;
        await _userManager.UpdateAsync(user);

        return Ok(new { message = "Profile updated" });
    }

    private async Task<AppUser?> GetCurrentUser()
    {
        var idClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                   ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(idClaim, out var id)) return null;
        return await _userManager.FindByIdAsync(id.ToString());
    }
}
