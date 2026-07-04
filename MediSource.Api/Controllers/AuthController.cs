
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using MediSource.Api.DTOs;
using MediSource.Api.Models;
using MediSource.Api.Services;
using Microsoft.AspNetCore.Identity;

namespace MediSource.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(
    UserManager<AppUser> users,
    IConfiguration config,
    IEmailService email,
    ILogger<AuthController> logger) : ControllerBase
{
    // POST /api/auth/register
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        if (!Enum.TryParse<UserRole>(request.Role, ignoreCase: true, out var role) || role == UserRole.Admin)
            return BadRequest(new { error = "Role must be 'Buyer' or 'Seller'" });

        var user = new AppUser
        {
            FullName = request.FullName,
            Email    = request.Email,
            UserName = request.Email,
            Role     = role
        };

        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return Conflict(new { errors = result.Errors.Select(e => e.Description) });

        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = Uri.EscapeDataString(token);
        var encodedEmail = Uri.EscapeDataString(user.Email!);
        var clientBase   = config["Client:BaseUrl"]!.TrimEnd('/');
        var link = $"{clientBase}/confirm-email?email={encodedEmail}&token={encodedToken}";

        try
        {
            await email.SendEmailConfirmationAsync(user.Email!, user.FullName, link);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Brevo send failed for {Email}: {Message}", user.Email, ex.Message);
            return Ok(new { message = "Account created but confirmation email failed to send. Check API logs." });
        }

        return Ok(new { message = "Account created. Please check your email to confirm your account." });
    }

    // POST /api/auth/login
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null || !await users.CheckPasswordAsync(user, request.Password))
            return Unauthorized(new { error = "Invalid credentials" });

        if (!user.EmailConfirmed)
            return StatusCode(403, new { error = "Please confirm your email before logging in.", code = "email_not_confirmed" });

        return Ok(new AuthResponse(
            GenerateJwt(user), user.Email!, user.FullName, user.Role.ToString()));
    }

    // GET /api/auth/confirm-email?email=...&token=...
    [HttpGet("confirm-email")]
    public async Task<IActionResult> ConfirmEmail([FromQuery] string email, [FromQuery] string token)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null)
            return BadRequest(new { error = "Invalid confirmation link." });

        if (user.EmailConfirmed)
            return Ok(new { message = "Email already confirmed. You can log in." });

        var result = await users.ConfirmEmailAsync(user, token);
        if (!result.Succeeded)
            return BadRequest(new { error = "Confirmation link is invalid or has expired." });

        return Ok(new { message = "Email confirmed successfully. You can now log in." });
    }

    // POST /api/auth/resend-confirmation
    [HttpPost("resend-confirmation")]
    public async Task<IActionResult> ResendConfirmation(ResendConfirmationRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is not null && !user.EmailConfirmed)
        {
            try
            {
                var token        = await users.GenerateEmailConfirmationTokenAsync(user);
                var encodedToken = Uri.EscapeDataString(token);
                var encodedEmail = Uri.EscapeDataString(user.Email!);
                var clientBase   = config["Client:BaseUrl"]!.TrimEnd('/');
                var link = $"{clientBase}/confirm-email?email={encodedEmail}&token={encodedToken}";

                await email.SendEmailConfirmationAsync(user.Email!, user.FullName, link);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Brevo resend failed for {Email}: {Message}", request.Email, ex.Message);
            }
        }

        return Ok(new { message = "If that email is pending confirmation, a new link has been sent." });
    }

    // POST /api/auth/forgot-password
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request)
    {
        // Always return 200 — never reveal whether the email is registered
        var user = await users.FindByEmailAsync(request.Email);
        if (user is not null && user.EmailConfirmed)
        {
            try
            {
                var token        = await users.GeneratePasswordResetTokenAsync(user);
                var encodedToken = Uri.EscapeDataString(token);
                var encodedEmail = Uri.EscapeDataString(user.Email!);
                var clientBase   = config["Client:BaseUrl"]!.TrimEnd('/');
                var link = $"{clientBase}/reset-password?email={encodedEmail}&token={encodedToken}";

                await email.SendPasswordResetAsync(user.Email!, user.FullName, link);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send password reset email to {Email}", request.Email);
            }
        }

        return Ok(new { message = "If that email is registered, a reset link has been sent." });
    }

    // POST /api/auth/reset-password
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null)
            return BadRequest(new { error = "Invalid request." });

        var result = await users.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(e => e.Description) });

        return Ok(new { message = "Password reset successfully. You can now log in." });
    }

    private string GenerateJwt(AppUser user)
    {
        var key   = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub,   user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email!),
            new Claim(ClaimTypes.Role,               user.Role.ToString()),
            new Claim("fullName",                    user.FullName),
            new Claim(JwtRegisteredClaimNames.Jti,   Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer:            config["Jwt:Issuer"],
            audience:          config["Jwt:Audience"],
            claims:            claims,
            expires:           DateTime.UtcNow.AddDays(7),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
