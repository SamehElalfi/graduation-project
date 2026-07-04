using System.Net.Http.Headers;
using System.Text.Json;

namespace MediSource.Api.Services;

public class AppwriteStorageService : IAppwriteStorageService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public AppwriteStorageService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task<string> UploadFileAsync(IFormFile file)
    {
        var endpoint = _configuration["Appwrite:Endpoint"];
        var projectId = _configuration["Appwrite:ProjectId"];
        var apiKey = _configuration["Appwrite:ApiKey"];
        var bucketId = _configuration["Appwrite:BucketId"];

        var request = new HttpRequestMessage(HttpMethod.Post, $"{endpoint}/storage/buckets/{bucketId}/files");
        request.Headers.Add("X-Appwrite-Project", projectId);
        request.Headers.Add("X-Appwrite-Key", apiKey);

        using var content = new MultipartFormDataContent();
        content.Add(new StringContent("unique()"), "fileId");
        
        var fileStreamContent = new StreamContent(file.OpenReadStream());
        fileStreamContent.Headers.ContentType = MediaTypeHeaderValue.Parse(file.ContentType ?? "application/octet-stream");
        content.Add(fileStreamContent, "file", file.FileName);

        request.Content = content;

        var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new Exception($"Failed to upload to Appwrite: {error}");
        }

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("$id").GetString()!;
    }

    public async Task<bool> DeleteFileAsync(string fileId)
    {
        var endpoint = _configuration["Appwrite:Endpoint"];
        var projectId = _configuration["Appwrite:ProjectId"];
        var apiKey = _configuration["Appwrite:ApiKey"];
        var bucketId = _configuration["Appwrite:BucketId"];

        var request = new HttpRequestMessage(HttpMethod.Delete, $"{endpoint}/storage/buckets/{bucketId}/files/{fileId}");
        request.Headers.Add("X-Appwrite-Project", projectId);
        request.Headers.Add("X-Appwrite-Key", apiKey);

        var response = await _httpClient.SendAsync(request);
        return response.IsSuccessStatusCode;
    }

    public string GetViewUrl(string fileId)
    {
        var endpoint = _configuration["Appwrite:Endpoint"];
        var projectId = _configuration["Appwrite:ProjectId"];
        var bucketId = _configuration["Appwrite:BucketId"];
        
        return $"{endpoint}/storage/buckets/{bucketId}/files/{fileId}/view?project={projectId}";
    }
}
