using System.Net.Http.Json;
using MediSource.Client.Constants;
using MediSource.Client.Repositories.Models;

namespace MediSource.Client.Repositories;

public interface IResourceRepository
{
    Task<IEnumerable<ResourceResponse>> GetResourcesAsync(Guid productId);
    Task<bool> CreateResourceAsync(CreateResourceRequest request);
    Task<bool> UploadResourceAsync(Guid productId, Microsoft.AspNetCore.Components.Forms.IBrowserFile file);
    Task<bool> DeleteResourceAsync(Guid id);
}

public class ResourceRepository(HttpClient http) : IResourceRepository
{
    public async Task<IEnumerable<ResourceResponse>> GetResourcesAsync(Guid productId)
    {
        return await http.GetFromJsonAsync<IEnumerable<ResourceResponse>>($"{ApiEndpoints.Resources.BaseUrl}/{productId}") ?? [];
    }

    public async Task<bool> CreateResourceAsync(CreateResourceRequest request)
    {
        var response = await http.PostAsJsonAsync(ApiEndpoints.Resources.BaseUrl, request);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteResourceAsync(Guid id)
    {
        var response = await http.DeleteAsync($"{ApiEndpoints.Resources.BaseUrl}/{id}");
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> UploadResourceAsync(Guid productId, Microsoft.AspNetCore.Components.Forms.IBrowserFile file)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(productId.ToString()), "productId");
        
        var fileContent = new StreamContent(file.OpenReadStream(10 * 1024 * 1024));
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(file.ContentType);
        content.Add(fileContent, "file", file.Name);

        var response = await http.PostAsync($"{ApiEndpoints.Resources.BaseUrl}/upload", content);
        return response.IsSuccessStatusCode;
    }
}
