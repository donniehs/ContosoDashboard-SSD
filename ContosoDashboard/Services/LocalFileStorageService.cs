namespace ContosoDashboard.Services;

public class LocalFileStorageService : IFileStorageService
{
    private readonly string _rootPath;

    public LocalFileStorageService(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configuredRoot = configuration["DocumentStorage:RootPath"] ?? "AppData/uploads";
        _rootPath = Path.GetFullPath(configuredRoot, environment.ContentRootPath);
        Directory.CreateDirectory(_rootPath);
    }

    private string ResolveSafePath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath))
            throw new InvalidOperationException("Invalid storage path.");

        var fullPath = Path.GetFullPath(relativePath, _rootPath);
        var rootWithSeparator = _rootPath.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Storage path escapes the document root.");

        return fullPath;
    }

    public async Task<string> UploadAsync(Stream stream, string relativePath)
    {
        var fullPath = ResolveSafePath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await stream.CopyToAsync(output);
        await output.FlushAsync();
        return relativePath.Replace('\\', '/');
    }

    public Task<Stream?> DownloadAsync(string relativePath)
    {
        try
        {
            var fullPath = ResolveSafePath(relativePath);
            return Task.FromResult<Stream?>(File.Exists(fullPath)
                ? new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read)
                : null);
        }
        catch
        {
            return Task.FromResult<Stream?>(null);
        }
    }

    public Task<bool> ExistsAsync(string relativePath)
    {
        try
        {
            return Task.FromResult(File.Exists(ResolveSafePath(relativePath)));
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    public Task DeleteAsync(string relativePath)
    {
        try
        {
            var fullPath = ResolveSafePath(relativePath);
            if (File.Exists(fullPath)) File.Delete(fullPath);
        }
        catch
        {
            // The caller reports partial-operation state; storage cleanup is best-effort here.
        }
        return Task.CompletedTask;
    }
}
