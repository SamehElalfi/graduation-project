using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using MediSource.Client.Repositories;

namespace MediSource.Client.Pages.Register;

public partial class Register
{
    [Inject] private IAuthRepository AuthRepo { get; set; } = default!;

    private RegisterModel  _model        = new();
    private bool           _loading;
    private bool           _success;
    private string         _successEmail = string.Empty;
    private List<string>   _errors       = [];

    private async Task HandleRegister()
    {
        _loading = true;
        _errors.Clear();

        try
        {
            var result = await AuthRepo.RegisterAsync(
                _model.FullName, _model.Email, _model.Password, _model.Role);

            if (result.Success)
            {
                _successEmail = _model.Email;
                _success = true;
            }
            else if (result.Errors is not null)
            {
                _errors = result.Errors.ToList();
            }
            else
            {
                _errors = [result.Error ?? "Something went wrong."];
            }
        }
        finally
        {
            _loading = false;
        }
    }

    private class RegisterModel
    {
        [Required(ErrorMessage = "Full name is required.")]
        [MinLength(2, ErrorMessage = "Enter your full name.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [MinLength(8, ErrorMessage = "At least 8 characters.")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm your password.")]
        [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        public string Role { get; set; } = "Buyer";
    }
}
