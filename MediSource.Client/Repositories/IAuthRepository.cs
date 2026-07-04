using MediSource.Client.Repositories.Models;

namespace MediSource.Client.Repositories;

public interface IAuthRepository
{
    Task<AuthResult>    LoginAsync(string email, string password);
    Task<RegisterResult> RegisterAsync(string fullName, string email, string password, string role);
    Task LogoutAsync();
    Task<SimpleResult> ConfirmEmailAsync(string email, string token);
    Task<SimpleResult> ResendConfirmationAsync(string email);
    Task<SimpleResult> ForgotPasswordAsync(string email);
    Task<SimpleResult> ResetPasswordAsync(string email, string token, string newPassword);
}
