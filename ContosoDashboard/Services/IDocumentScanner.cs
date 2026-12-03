namespace ContosoDashboard.Services;

public enum DocumentScanStatus
{
    Clean,
    Rejected,
    Failed
}

public record DocumentScanResult(DocumentScanStatus Status, string? Message = null);

public interface IDocumentScanner
{
    Task<DocumentScanResult> ScanAsync(Stream stream, string fileName, string contentType);
}
