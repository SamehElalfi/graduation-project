using Microsoft.AspNetCore.Components;
using MediSource.Client.Repositories;
using MediSource.Client.Services;

namespace MediSource.Client.Layout;

public partial class NavMenu : ComponentBase
{
    [Inject] private IAuthRepository AuthRepository { get; set; } = default!;
    [Inject] private IMessageRepository MessageRepository { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private CultureService CultureService { get; set; } = default!;

    private bool collapseNavMenu = true;
    private int unreadCount;

    private string? NavMenuCssClass => collapseNavMenu ? "collapse" : null;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            unreadCount = await MessageRepository.GetUnreadCountAsync();
        }
        catch
        {
            unreadCount = 0;
        }
    }

    private void ToggleNavMenu()
    {
        collapseNavMenu = !collapseNavMenu;
    }

    private async Task HandleLogout()
    {
        await AuthRepository.LogoutAsync();
        Navigation.NavigateTo("/login");
    }
}
