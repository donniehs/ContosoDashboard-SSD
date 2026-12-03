namespace ContosoDashboard.Services;

public class MockDocumentScanner : IDocumentScanner
{
    private readonly IConfiguration _configuration;

    public MockDocumentScanner(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<DocumentScanResult> ScanAsync(Stream stream, string fileName, string contentType)
    {
        var outcome = _configuration["DocumentScanner:Outcome"] ?? "clean";
        return Task.FromResult(outcome.Trim().ToLowerInvariant() switch
        {
            "reject" => new DocumentScanResult(DocumentScanStatus.Rejected, "The mock scanner rejected this file."),
            "failure" => new DocumentScanResult(DocumentScanStatus.Failed, "The mock scanner is unavailable. Retry the upload."),
            _ => new DocumentScanResult(DocumentScanStatus.Clean)
        });
    }
}
