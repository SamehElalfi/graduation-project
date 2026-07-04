using System.Net.Http.Json;
using MediSource.Client.Constants;
using MediSource.Client.Repositories.Models;

namespace MediSource.Client.Repositories;

public interface ICategoryRepository
{
    Task<IEnumerable<CategoryResponse>> GetCategoriesAsync();
    Task<CategoryResponse?> GetCategoryAsync(Guid id);
    Task<bool> CreateCategoryAsync(string name);
    Task<bool> UpdateCategoryAsync(Guid id, string name);
    Task<bool> DeleteCategoryAsync(Guid id);
}

public class CategoryRepository(HttpClient http) : ICategoryRepository
{
    public async Task<IEnumerable<CategoryResponse>> GetCategoriesAsync()
    {
        return await http.GetFromJsonAsync<IEnumerable<CategoryResponse>>(ApiEndpoints.Categories.BaseUrl) ?? [];
    }

    public async Task<CategoryResponse?> GetCategoryAsync(Guid id)
    {
        return await http.GetFromJsonAsync<CategoryResponse>($"{ApiEndpoints.Categories.BaseUrl}/{id}");
    }

    public async Task<bool> CreateCategoryAsync(string name)
    {
        var response = await http.PostAsJsonAsync(ApiEndpoints.Categories.BaseUrl, new { name });
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> UpdateCategoryAsync(Guid id, string name)
    {
        var response = await http.PutAsJsonAsync($"{ApiEndpoints.Categories.BaseUrl}/{id}", new { name });
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteCategoryAsync(Guid id)
    {
        var response = await http.DeleteAsync($"{ApiEndpoints.Categories.BaseUrl}/{id}");
        return response.IsSuccessStatusCode;
    }
}