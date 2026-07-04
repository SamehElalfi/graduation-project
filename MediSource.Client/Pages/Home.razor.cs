using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MediSource.Client.Repositories;
using MediSource.Client.Repositories.Models;

namespace MediSource.Client.Pages; // Change to your namespace

public partial class Home : ComponentBase, IDisposable
{
    private IEnumerable<CategoryResponse>? categories;
    private IEnumerable<ProductResponse>? products;

    private Guid? selectedCategoryId;

    private string searchText = string.Empty;
    private string selectedCondition = string.Empty;

    private decimal? minPrice;
    private decimal? maxPrice;

    private System.Timers.Timer? debounce;

    protected override async Task OnInitializedAsync()
    {
        await Task.WhenAll(
            LoadCategories(),
            LoadProducts());
    }

    private async Task LoadCategories()
    {
        try
        {
            categories = await CategoryRepository.GetCategoriesAsync();
        }
        catch
        {
            categories = [];
        }
    }

    private async Task LoadProducts()
    {
        try
        {
            products = await ProductRepository.GetProductsAsync(
                selectedCategoryId,
                string.IsNullOrWhiteSpace(selectedCondition) ? null : selectedCondition,
                minPrice,
                maxPrice,
                string.IsNullOrWhiteSpace(searchText) ? null : searchText);
        }
        catch
        {
            products = [];
        }
    }

    private async Task SelectCategory(Guid? id)
    {
        selectedCategoryId = id;
        await RefreshProducts();
    }

    private async Task ApplyFilters()
    {
        await RefreshProducts();
    }

    private void OnSearchKeyUp(KeyboardEventArgs _)
    {
        debounce?.Dispose();

        debounce = new System.Timers.Timer(400)
        {
            AutoReset = false
        };

        debounce.Elapsed += async (_, _) =>
        {
            debounce?.Dispose();

            await InvokeAsync(async () =>
            {
                await RefreshProducts();
                StateHasChanged();
            });
        };

        debounce.Start();
    }

    private async Task RefreshProducts()
    {
        products = null;
        await LoadProducts();
    }

    public void Dispose()
    {
        debounce?.Dispose();
    }
}