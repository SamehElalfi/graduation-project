namespace MediSource.Api.Services;

public interface IAppwriteStorageService
{
    Task<string> UploadFileAsync(IFormFile file);
    Task<bool> DeleteFileAsync(string fileId);
    string GetViewUrl(string fileId);
}
