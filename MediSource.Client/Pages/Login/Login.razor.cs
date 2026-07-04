using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using MediSource.Client.Repositories;

namespace MediSource.Client.Pages.Login;

public partial class Login
{
    [Inject] private IAuthRepository AuthRepo { get; set; } = default!;
    [Inject] private NavigationManager Nav { get; set; } = default!;

    private LoginModel _model = new();
    private bool _loading;
    private bool _rememberMe;
    private string _error = string.Empty;

    private bool _requiresConfirmation;
    private bool _resentLoading;
    private bool _resentSuccess;

    private async Task HandleLogin()
    {
        _loading = true;
        _error = string.Empty;
        _requiresConfirmation = false;
        _resentSuccess = false;

        try
        {
            var result = await AuthRepo.LoginAsync(_model.Email, _model.Password);

            if (result.Success)
            {
                Nav.NavigateTo("/");
            }
            else if (result.RequiresEmailConfirmation)
            {
                _requiresConfirmation = true;
            }
            else
            {
                _error = result.Error!;
            }
        }
        finally
        {
            _loading = false;
        }
    }

    private async Task HandleResend()
    {
        _resentLoading = true;
        _resentSuccess = false;
        _error = string.Empty;

        try
        {
            var result = await AuthRepo.ResendConfirmationAsync(_model.Email);
            if (result.Success)
                _resentSuccess = true;
            else
                _error = result.Error ?? "Failed to resend. Please try again.";
        }
        finally
        {
            _resentLoading = false;
        }
    }

    private class LoginModel
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [MinLength(6, ErrorMessage = "At least 6 characters.")]
        public string Password { get; set; } = string.Empty;
    }
}
