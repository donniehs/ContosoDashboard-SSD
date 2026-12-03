using System.Security.Claims;
using ContosoDashboard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ContosoDashboard.Pages;

[Authorize]
public class DocumentFileModel : PageModel
{
    private readonly IDocumentService _documentService;
    private readonly IFileStorageService _storage;

    public DocumentFileModel(IDocumentService documentService, IFileStorageService storage)
    {
        _documentService = documentService;
        _storage = storage;
    }

    public async Task<IActionResult> OnGetAsync(int documentId, string mode)
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idClaim, out var userId)) return Challenge();

        var document = await _documentService.GetDocumentAsync(documentId, userId);
        if (document == null) return Forbid();

        var isPreview = string.Equals(mode, "preview", StringComparison.OrdinalIgnoreCase);
        if (isPreview && !document.FileType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
            && !document.FileType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Preview is available only for PDF and image documents.");

        var stream = await _storage.DownloadAsync(document.FilePath);
        if (stream == null) return NotFound("The stored file is unavailable.");

        await _documentService.RecordActivityAsync(documentId, userId, isPreview ? "preview" : "download", null);
        var downloadName = document.OriginalFileName;
        if (isPreview)
            return File(stream, document.FileType);

        return File(stream, document.FileType, downloadName);
    }
}
