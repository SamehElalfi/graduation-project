using System.Net.Http.Json;
using System.Web;
using MediSource.Client.Constants;
using MediSource.Client.Repositories.Models;

namespace MediSource.Client.Repositories;

public interface IProductRepository
{
    Task<IEnumerable<ProductResponse>> GetProductsAsync(Guid? categoryId = null, string? condition = null, decimal? minPrice = null, decimal? maxPrice = null, string? search = null);
    Task<IEnumerable<ProductResponse>> GetMyProductsAsync();
    Task<ProductDetailResponse?> GetProductAsync(Guid id);
    Task<bool> CreateProductAsync(CreateProductRequest request);
    Task<bool> UpdateProductAsync(Guid id, UpdateProductRequest request);
    Task<bool> DeleteProductAsync(Guid id);
    Task<string?> UploadImageAsync(Microsoft.AspNetCore.Components.Forms.IBrowserFile file);
}

public class ProductRepository(HttpClient http) : IProductRepository
{
    public async Task<IEnumerable<ProductResponse>> GetProductsAsync(Guid? categoryId = null, string? condition = null, decimal? minPrice = null, decimal? maxPrice = null, string? search = null)
    {
        var query = HttpUtility.ParseQueryString(string.Empty);
        if (categoryId.HasValue) query["category"] = categoryId.Value.ToString();
        if (!string.IsNullOrWhiteSpace(condition)) query["condition"] = condition;
        if (minPrice.HasValue) query["minPrice"] = minPrice.Value.ToString();
        if (maxPrice.HasValue) query["maxPrice"] = maxPrice.Value.ToString();
        if (!string.IsNullOrWhiteSpace(search)) query["search"] = search;

        var url = query.Count > 0
            ? $"{ApiEndpoints.Products.BaseUrl}?{query}"
            : ApiEndpoints.Products.BaseUrl;

        return await http.GetFromJsonAsync<IEnumerable<ProductResponse>>(url) ?? [];
    }

    public async Task<IEnumerable<ProductResponse>> GetMyProductsAsync()
    {
        return await http.GetFromJsonAsync<IEnumerable<ProductResponse>>(ApiEndpoints.Products.My) ?? [];
    }

    public async Task<ProductDetailResponse?> GetProductAsync(Guid id)
    {
        try
        {
            return await http.GetFromJsonAsync<ProductDetailResponse>($"{ApiEndpoints.Products.BaseUrl}/{id}");
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<bool> CreateProductAsync(CreateProductRequest request)
    {
        var response = await http.PostAsJsonAsync(ApiEndpoints.Products.BaseUrl, request);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> UpdateProductAsync(Guid id, UpdateProductRequest request)
    {
        var response = await http.PutAsJsonAsync($"{ApiEndpoints.Products.BaseUrl}/{id}", request);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteProductAsync(Guid id)
    {
        var response = await http.DeleteAsync($"{ApiEndpoints.Products.BaseUrl}/{id}");
        return response.IsSuccessStatusCode;
    }

    public async Task<string?> UploadImageAsync(Microsoft.AspNetCore.Components.Forms.IBrowserFile file)
    {
        using var content = new MultipartFormDataContent();
        var fileContent = new StreamContent(file.OpenReadStream(5 * 1024 * 1024));
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(file.ContentType);
        content.Add(fileContent, "file", file.Name);

        var response = await http.PostAsync($"{ApiEndpoints.Products.BaseUrl}/upload-image", content);
        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<UploadImageResponse>();
            return result?.Url;
        }
        return null;
    }

    private class UploadImageResponse { public string Url { get; set; } = ""; }
}
