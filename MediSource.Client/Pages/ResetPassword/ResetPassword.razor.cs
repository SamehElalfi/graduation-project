using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using MediSource.Client.Repositories;

namespace MediSource.Client.Pages.ResetPassword;

public partial class ResetPassword
{
    [Inject] private IAuthRepository AuthRepo { get; set; } = default!;
    [Inject] private NavigationManager Nav    { get; set; } = default!;

    private ResetPasswordModel _model       = new();
    private bool               _loading;
    private bool               _success;
    private bool               _invalidLink;
    private string             _email       = string.Empty;
    private string             _token       = string.Empty;
    private string             _error       = string.Empty;

    protected override void OnInitialized()
    {
        (_email, _token) = ParseQueryParams();
        if (string.IsNullOrEmpty(_email) || string.IsNullOrEmpty(_token))
            _invalidLink = true;
    }

    private async Task HandleSubmit()
    {
        _loading = true;
        _error   = string.Empty;

        try
        {
            var result = await AuthRepo.ResetPasswordAsync(_email, _token, _model.Password);
            if (result.Success)
                _success = true;
            else
                _error = result.Error ?? "Something went wrong. Please try again.";
        }
        finally
        {
            _loading = false;
        }
    }

    private (string email, string token) ParseQueryParams()
    {
        var uri   = Nav.Uri;
        var query = uri.Contains('?') ? uri[(uri.IndexOf('?') + 1)..] : string.Empty;

        string email = string.Empty;
        string token = string.Empty;

        foreach (var part in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var eq = part.IndexOf('=');
            if (eq < 0) continue;
            var key = Uri.UnescapeDataString(part[..eq]);
            var val = Uri.UnescapeDataString(part[(eq + 1)..]);

            if (key.Equals("email", StringComparison.OrdinalIgnoreCase)) email = val;
            else if (key.Equals("token", StringComparison.OrdinalIgnoreCase)) token = val;
        }

        return (email, token);
    }

    private class ResetPasswordModel
    {
        [Required(ErrorMessage = "Password is required.")]
        [MinLength(8, ErrorMessage = "At least 8 characters.")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm your password.")]
        [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
