namespace ContosoDashboard.Services;

public interface IFileStorageService
{
    Task<string> UploadAsync(Stream stream, string relativePath);
    Task<Stream?> DownloadAsync(string relativePath);
    Task<bool> ExistsAsync(string relativePath);
    Task DeleteAsync(string relativePath);
}
