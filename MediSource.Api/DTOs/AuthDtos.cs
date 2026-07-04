
namespace MediSource.Api.DTOs;

public record RegisterRequest(
    string FullName,
    string Email,
    string Password,
    string Role = "Buyer"
);

public record LoginRequest(
    string Email,
    string Password
);

public record AuthResponse(
    string Token,
    string Email,
    string FullName,
    string Role
);

public record ForgotPasswordRequest(string Email);

public record ResetPasswordRequest(string Email, string Token, string NewPassword);

public record ResendConfirmationRequest(string Email);