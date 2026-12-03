namespace ContosoDashboard.Models;

public class DocumentOperationResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public Document? Document { get; set; }

    public static DocumentOperationResult Ok(Document document) => new() { Success = true, Document = document };
    public static DocumentOperationResult Fail(string error) => new() { Success = false, Error = error };
}
