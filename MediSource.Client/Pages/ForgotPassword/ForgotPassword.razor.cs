using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using MediSource.Client.Repositories;

namespace MediSource.Client.Pages.ForgotPassword;

public partial class ForgotPassword
{
    [Inject] private IAuthRepository AuthRepo { get; set; } = default!;

    private ForgotPasswordModel _model          = new();
    private bool                _loading;
    private bool                _sent;
    private string              _submittedEmail = string.Empty;
    private string              _error          = string.Empty;

    private async Task HandleSubmit()
    {
        _loading = true;
        _error   = string.Empty;

        try
        {
            var result = await AuthRepo.ForgotPasswordAsync(_model.Email);

            if (result.Success)
            {
                _submittedEmail = _model.Email;
                _sent = true;
            }
            else
            {
                _error = result.Error ?? "Something went wrong. Please try again.";
            }
        }
        finally
        {
            _loading = false;
        }
    }

    private class ForgotPasswordModel
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email.")]
        public string Email { get; set; } = string.Empty;
    }
}
