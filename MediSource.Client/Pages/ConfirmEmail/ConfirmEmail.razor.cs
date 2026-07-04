using Microsoft.AspNetCore.Components;
using MediSource.Client.Repositories;

namespace MediSource.Client.Pages.ConfirmEmail;

public partial class ConfirmEmail
{
    [Inject] private IAuthRepository AuthRepo { get; set; } = default!;
    [Inject] private NavigationManager Nav { get; set; } = default!;

    private bool _loading = true;
    private bool _success;
    private string _error = "The confirmation link is invalid or has expired.";

    protected override async Task OnInitializedAsync()
    {
        var (email, token) = ParseQueryParams();

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
        {
            _error = "Invalid confirmation link.";
            _loading = false;
            return;
        }

        var result = await AuthRepo.ConfirmEmailAsync(email, token);
        _success = result.Success;
        if (!result.Success)
            _error = result.Error ?? _error;

        _loading = false;
    }

    private (string? email, string? token) ParseQueryParams()
    {
        var uri = Nav.Uri;
        var query = uri.Contains('?') ? uri[(uri.IndexOf('?') + 1)..] : string.Empty;

        string? email = null;
        string? token = null;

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
}
