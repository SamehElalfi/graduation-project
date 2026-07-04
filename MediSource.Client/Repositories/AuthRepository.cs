using System.Net;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using MediSource.Client.Constants;
using MediSource.Client.Providers;
using MediSource.Client.Repositories.Models;

namespace MediSource.Client.Repositories;

public class AuthRepository(
    HttpClient http,
    ILocalStorageService localStorage,
    JwtAuthenticationStateProvider authStateProvider) : IAuthRepository
{
    public async Task<AuthResult> LoginAsync(string email, string password)
    {
        try
        {
            var response = await http.PostAsJsonAsync(ApiEndpoints.Auth.Login, new { email, password });

            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<AuthResponse>();
                await localStorage.SetItemAsync("jwt_token", data!.Token);
                authStateProvider.NotifyUserAuthentication(data.Token);
                return new AuthResult(true, data.Token, data.Email, data.FullName, data.Role, null);
            }

            if (response.StatusCode == HttpStatusCode.Forbidden)
                return new AuthResult(false, null, null, null, null,
                    "Please confirm your email before logging in.",
                    RequiresEmailConfirmation: true);

            var err = await response.Content.ReadFromJsonAsync<ErrorBody>();
            var message = err?.Error ?? (response.StatusCode == HttpStatusCode.Unauthorized
                ? "Invalid email or password."
                : "Something went wrong. Please try again.");

            return new AuthResult(false, null, null, null, null, message);
        }
        catch
        {
            return new AuthResult(false, null, null, null, null, "Unable to reach the server. Check your connection.");
        }
    }

    public async Task LogoutAsync()
    {
        await localStorage.RemoveItemAsync("jwt_token");
        authStateProvider.NotifyUserLogout();
    }

    public async Task<RegisterResult> RegisterAsync(string fullName, string email, string password, string role)
    {
        try
        {
            var response = await http.PostAsJsonAsync(ApiEndpoints.Auth.Register, new { fullName, email, password, role });

            if (response.IsSuccessStatusCode)
                return new RegisterResult(true);

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var body = await response.Content.ReadFromJsonAsync<ConflictBody>();
                return new RegisterResult(false, Errors: body?.Errors ?? ["This email is already registered."]);
            }

            return new RegisterResult(false, "Something went wrong. Please try again.");
        }
        catch
        {
            return new RegisterResult(false, "Unable to reach the server. Check your connection.");
        }
    }

    public async Task<SimpleResult> ResendConfirmationAsync(string email)
    {
        try
        {
            var response = await http.PostAsJsonAsync(ApiEndpoints.Auth.ResendConfirmation, new { email });
            return response.IsSuccessStatusCode
                ? new SimpleResult(true)
                : new SimpleResult(false, "Something went wrong. Please try again.");
        }
        catch
        {
            return new SimpleResult(false, "Unable to reach the server. Check your connection.");
        }
    }

    public async Task<SimpleResult> ConfirmEmailAsync(string email, string token)
    {
        try
        {
            var url = $"{ApiEndpoints.Auth.ConfirmEmail}?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
            var response = await http.GetAsync(url);
            if (response.IsSuccessStatusCode)
                return new SimpleResult(true);

            var err = await response.Content.ReadFromJsonAsync<ErrorBody>();
            return new SimpleResult(false, err?.Error ?? "Confirmation failed. The link may be invalid or expired.");
        }
        catch
        {
            return new SimpleResult(false, "Unable to reach the server. Check your connection.");
        }
    }

    public async Task<SimpleResult> ForgotPasswordAsync(string email)
    {
        try
        {
            var response = await http.PostAsJsonAsync(ApiEndpoints.Auth.ForgotPassword, new { email });
            return response.IsSuccessStatusCode
                ? new SimpleResult(true)
                : new SimpleResult(false, "Something went wrong. Please try again.");
        }
        catch
        {
            return new SimpleResult(false, "Unable to reach the server. Check your connection.");
        }
    }

    public async Task<SimpleResult> ResetPasswordAsync(string email, string token, string newPassword)
    {
        try
        {
            var response = await http.PostAsJsonAsync(ApiEndpoints.Auth.ResetPassword,
                new { email, token, newPassword });

            if (response.IsSuccessStatusCode)
                return new SimpleResult(true);

            var err = await response.Content.ReadFromJsonAsync<ConflictBody>();
            var message = err?.Errors?.FirstOrDefault() ?? "Reset failed. The link may be invalid or expired.";
            return new SimpleResult(false, message);
        }
        catch
        {
            return new SimpleResult(false, "Unable to reach the server. Check your connection.");
        }
    }

    private record AuthResponse(string Token, string Email, string FullName, string Role);
    private record ErrorBody(string? Error);
    private record ConflictBody(IEnumerable<string>? Errors);
}
