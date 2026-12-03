using Microsoft.EntityFrameworkCore;
using ContosoDashboard.Data;
using ContosoDashboard.Models;

namespace ContosoDashboard.Services;

public class DocumentFilters
{
    public string? Search { get; set; }
    public string? Category { get; set; }
    public int? ProjectId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string SortBy { get; set; } = "UploadedDate";
    public bool SortDescending { get; set; } = true;
}

public class DocumentReport
{
    public int DocumentCount { get; set; }
    public Dictionary<string, int> FileTypes { get; set; } = new();
    public Dictionary<string, int> Ownership { get; set; } = new();
    public Dictionary<string, int> Categories { get; set; } = new();
    public List<DocumentActivity> RecentActivity { get; set; } = new();
}

public interface IDocumentService
{
    Task<DocumentOperationResult> UploadAsync(DocumentUploadRequest request, int requestingUserId, Stream stream, string originalFileName, string contentType, long fileSize);
    Task<List<Document>> GetMyDocumentsAsync(int requestingUserId, DocumentFilters? filters = null);
    Task<List<Document>> GetProjectDocumentsAsync(int projectId, int requestingUserId);
    Task<List<Document>> GetSharedDocumentsAsync(int requestingUserId);
    Task<List<Document>> SearchAsync(int requestingUserId, DocumentFilters? filters = null);
    Task<List<Document>> GetTaskDocumentsAsync(int taskId, int requestingUserId);
    Task<Document?> GetDocumentAsync(int documentId, int requestingUserId);
    Task<DocumentOperationResult> UpdateMetadataAsync(int documentId, DocumentUploadRequest request, int requestingUserId);
    Task<DocumentOperationResult> ReplaceFileAsync(int documentId, DocumentUploadRequest metadata, int requestingUserId, Stream stream, string originalFileName, string contentType, long fileSize);
    Task<DocumentOperationResult> DeleteAsync(int documentId, int requestingUserId);
    Task<DocumentOperationResult> ShareWithUserAsync(int documentId, int recipientUserId, int requestingUserId);
    Task<DocumentOperationResult> ShareWithProjectAsync(int documentId, int projectId, int requestingUserId);
    Task<DocumentOperationResult> RevokeShareAsync(int documentShareId, int requestingUserId);
    Task<List<DocumentShare>> GetActiveSharesAsync(int documentId, int requestingUserId);
    Task<bool> CanAccessAsync(int documentId, int requestingUserId);
    Task RecordActivityAsync(int? documentId, int actorUserId, string action, string? details = null);
    Task<DocumentReport> GetAdministratorReportAsync(int requestingUserId);
}

public class DocumentService : IDocumentService
{
    private const long MaxFileSize = 25 * 1024 * 1024;
    private readonly ApplicationDbContext _context;
    private readonly IFileStorageService _storage;
    private readonly IDocumentScanner _scanner;
    private readonly INotificationService _notifications;
    private readonly IConfiguration _configuration;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".jpg", ".jpeg", ".png"
    };

    private static readonly Dictionary<string, string[]> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = ["application/pdf"],
        [".doc"] = ["application/msword"],
        [".docx"] = ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"],
        [".xls"] = ["application/vnd.ms-excel"],
        [".xlsx"] = ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"],
        [".ppt"] = ["application/vnd.ms-powerpoint"],
        [".pptx"] = ["application/vnd.openxmlformats-officedocument.presentationml.presentation"],
        [".txt"] = ["text/plain"],
        [".jpg"] = ["image/jpeg"],
        [".jpeg"] = ["image/jpeg"],
        [".png"] = ["image/png"]
    };

    public DocumentService(ApplicationDbContext context, IFileStorageService storage, IDocumentScanner scanner,
        INotificationService notifications, IConfiguration configuration)
    {
        _context = context;
        _storage = storage;
        _scanner = scanner;
        _notifications = notifications;
        _configuration = configuration;
    }

    public async Task<DocumentOperationResult> UploadAsync(DocumentUploadRequest request, int requestingUserId, Stream stream,
        string originalFileName, string contentType, long fileSize)
    {
        var validation = await ValidateUploadAsync(request, requestingUserId, originalFileName, contentType, fileSize);
        if (!validation.Success) return validation;

        var scan = await _scanner.ScanAsync(stream, originalFileName, contentType);
        if (scan.Status == DocumentScanStatus.Rejected)
            return DocumentOperationResult.Fail(scan.Message ?? "The mock scanner rejected this file.");
        if (scan.Status == DocumentScanStatus.Failed)
            return DocumentOperationResult.Fail(scan.Message ?? "The mock scanner failed. Retry the upload.");

        var extension = Path.GetExtension(originalFileName).ToLowerInvariant();
        var relativePath = $"{requestingUserId}/{(request.ProjectId.HasValue ? $"project-{request.ProjectId}" : "personal")}/{Guid.NewGuid():N}{extension}";

        try
        {
            await _storage.UploadAsync(stream, relativePath);
            var document = new Document
            {
                Title = request.Title.Trim(),
                Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
                Category = request.Category.Trim(),
                Tags = string.IsNullOrWhiteSpace(request.Tags) ? null : request.Tags.Trim(),
                OriginalFileName = Path.GetFileName(originalFileName),
                FilePath = relativePath,
                FileType = contentType,
                FileSize = fileSize,
                UploadedByUserId = requestingUserId,
                ProjectId = request.ProjectId,
                CreatedTaskId = request.CreatedTaskId,
                UploadedDate = DateTime.UtcNow,
                UpdatedDate = DateTime.UtcNow
            };

            _context.Documents.Add(document);
            await _context.SaveChangesAsync();
            await RecordActivityAsync(document.DocumentId, requestingUserId, "Upload", "Document uploaded");
            await NotifyProjectMembersAsync(document, requestingUserId, includeUploader: false);
            return DocumentOperationResult.Ok(document);
        }
        catch
        {
            await _storage.DeleteAsync(relativePath);
            return DocumentOperationResult.Fail("The file could not be stored or saved. Any partial upload was cleaned up.");
        }
    }

    private async Task<DocumentOperationResult> ValidateUploadAsync(DocumentUploadRequest request, int requestingUserId,
        string originalFileName, string contentType, long fileSize)
    {
        if (string.IsNullOrWhiteSpace(request.Title)) return DocumentOperationResult.Fail("Document title is required.");
        if (request.Title.Length > 255) return DocumentOperationResult.Fail("Document title must be 255 characters or fewer.");
        var categories = _configuration.GetSection("DocumentCategories").Get<string[]>() ?? Array.Empty<string>();
        if (string.IsNullOrWhiteSpace(request.Category) || !categories.Contains(request.Category, StringComparer.OrdinalIgnoreCase))
            return DocumentOperationResult.Fail("Select a valid document category.");
        if (fileSize <= 0) return DocumentOperationResult.Fail("The selected file is empty.");
        if (fileSize > MaxFileSize) return DocumentOperationResult.Fail("The file exceeds the 25 MB limit.");

        var extension = Path.GetExtension(originalFileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension) || !AllowedMimeTypes.TryGetValue(extension, out var allowedTypes)
            || !allowedTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
            return DocumentOperationResult.Fail("Unsupported file type. Upload PDF, Word, Excel, PowerPoint, text, JPEG, or PNG files.");

        if (request.ProjectId.HasValue)
        {
            var project = await _context.Projects.FindAsync(request.ProjectId.Value);
            if (project == null) return DocumentOperationResult.Fail("The selected project does not exist.");
            if (!await IsProjectMemberOrManagerAsync(project.ProjectId, requestingUserId))
                return DocumentOperationResult.Fail("You are not permitted to associate a document with this project.");
        }

        if (request.CreatedTaskId.HasValue)
        {
            var task = await _context.Tasks.FindAsync(request.CreatedTaskId.Value);
            if (task == null) return DocumentOperationResult.Fail("The selected task does not exist.");
            if (!await CanAccessTaskAsync(task, requestingUserId))
                return DocumentOperationResult.Fail("You are not permitted to associate a document with this task.");
            if (task.ProjectId.HasValue)
                request.ProjectId = task.ProjectId;
        }

        return DocumentOperationResult.Ok(new Document());
    }

    public async Task<List<Document>> GetMyDocumentsAsync(int requestingUserId, DocumentFilters? filters = null)
    {
        var query = _context.Documents.Include(d => d.Project).Include(d => d.UploadedBy)
            .Where(d => d.UploadedByUserId == requestingUserId);
        return await ApplyFiltersAndSortAsync(query, filters);
    }

    public async Task<List<Document>> GetProjectDocumentsAsync(int projectId, int requestingUserId)
    {
        if (!await IsProjectMemberOrManagerAsync(projectId, requestingUserId)) return new List<Document>();
        return await _context.Documents.Include(d => d.UploadedBy).Include(d => d.Project)
            .Where(d => d.ProjectId == projectId).OrderByDescending(d => d.UploadedDate).ToListAsync();
    }

    public async Task<List<Document>> GetSharedDocumentsAsync(int requestingUserId)
    {
        var projectIds = await _context.ProjectMembers.Where(pm => pm.UserId == requestingUserId)
            .Select(pm => pm.ProjectId).ToListAsync();
        var managerProjectIds = await _context.Projects.Where(p => p.ProjectManagerId == requestingUserId)
            .Select(p => p.ProjectId).ToListAsync();
        projectIds.AddRange(managerProjectIds);

        return await _context.Documents.Include(d => d.UploadedBy).Include(d => d.Project)
            .Where(d => d.Shares.Any(s => s.IsActive
                && (s.RecipientUserId == requestingUserId || (s.ProjectId.HasValue && projectIds.Contains(s.ProjectId.Value)))))
            .Distinct().OrderByDescending(d => d.UploadedDate).ToListAsync();
    }

    public async Task<List<Document>> SearchAsync(int requestingUserId, DocumentFilters? filters = null)
    {
        var owned = _context.Documents.Where(d => d.UploadedByUserId == requestingUserId);
        var projectIds = await _context.ProjectMembers.Where(pm => pm.UserId == requestingUserId).Select(pm => pm.ProjectId).ToListAsync();
        projectIds.AddRange(await _context.Projects.Where(p => p.ProjectManagerId == requestingUserId).Select(p => p.ProjectId).ToListAsync());

        var permitted = _context.Documents.Where(d => d.UploadedByUserId == requestingUserId
            || (d.ProjectId.HasValue && projectIds.Contains(d.ProjectId.Value))
            || d.Shares.Any(s => s.IsActive && s.RecipientUserId == requestingUserId)
            || d.Shares.Any(s => s.IsActive && s.ProjectId.HasValue && projectIds.Contains(s.ProjectId.Value)));

        var user = await _context.Users.FindAsync(requestingUserId);
        if (user?.Role == UserRole.Administrator)
            permitted = _context.Documents;

        var query = permitted.Include(d => d.UploadedBy).Include(d => d.Project);
        return await ApplyFiltersAndSortAsync(query, filters);
    }

    public async Task<List<Document>> GetTaskDocumentsAsync(int taskId, int requestingUserId)
    {
        var task = await _context.Tasks.FindAsync(taskId);
        if (task == null || !await CanAccessTaskAsync(task, requestingUserId)) return new List<Document>();
        return await _context.Documents.Include(d => d.UploadedBy).Include(d => d.Project)
            .Where(d => d.CreatedTaskId == taskId).OrderByDescending(d => d.UploadedDate).ToListAsync();
    }

    public async Task<Document?> GetDocumentAsync(int documentId, int requestingUserId)
    {
        var document = await _context.Documents.Include(d => d.Project).Include(d => d.UploadedBy)
            .FirstOrDefaultAsync(d => d.DocumentId == documentId);
        if (document == null || !await CanAccessAsync(documentId, requestingUserId)) return null;
        return document;
    }

    public async Task<DocumentOperationResult> UpdateMetadataAsync(int documentId, DocumentUploadRequest request, int requestingUserId)
    {
        var document = await _context.Documents.FindAsync(documentId);
        if (document == null) return DocumentOperationResult.Fail("Document not found.");
        if (!await CanEditAsync(document, requestingUserId)) return DocumentOperationResult.Fail("You are not permitted to edit this document.");
        if (string.IsNullOrWhiteSpace(request.Title)) return DocumentOperationResult.Fail("Document title is required.");

        var categories = _configuration.GetSection("DocumentCategories").Get<string[]>() ?? Array.Empty<string>();
        if (!categories.Contains(request.Category, StringComparer.OrdinalIgnoreCase)) return DocumentOperationResult.Fail("Select a valid document category.");

        if (request.CreatedTaskId.HasValue)
        {
            var task = await _context.Tasks.FindAsync(request.CreatedTaskId.Value);
            if (task == null || !await CanAccessTaskAsync(task, requestingUserId)) return DocumentOperationResult.Fail("Invalid task association.");
            request.ProjectId = task.ProjectId;
        }

        document.Title = request.Title.Trim();
        document.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        document.Category = request.Category.Trim();
        document.Tags = string.IsNullOrWhiteSpace(request.Tags) ? null : request.Tags.Trim();
        document.ProjectId = request.ProjectId;
        document.CreatedTaskId = request.CreatedTaskId;
        document.UpdatedDate = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        await RecordActivityAsync(documentId, requestingUserId, "edit", null);
        return DocumentOperationResult.Ok(document);
    }

    public async Task<DocumentOperationResult> ReplaceFileAsync(int documentId, DocumentUploadRequest metadata, int requestingUserId,
        Stream stream, string originalFileName, string contentType, long fileSize)
    {
        var document = await _context.Documents.FindAsync(documentId);
        if (document == null) return DocumentOperationResult.Fail("Document not found.");
        if (!await CanEditAsync(document, requestingUserId)) return DocumentOperationResult.Fail("You are not permitted to replace this document.");

        var validation = await ValidateUploadAsync(metadata, requestingUserId, originalFileName, contentType, fileSize);
        if (!validation.Success) return validation;
        var scan = await _scanner.ScanAsync(stream, originalFileName, contentType);
        if (scan.Status != DocumentScanStatus.Clean) return DocumentOperationResult.Fail(scan.Message ?? "The replacement did not pass scanning.");

        var extension = Path.GetExtension(originalFileName).ToLowerInvariant();
        var newPath = $"{document.UploadedByUserId}/{(metadata.ProjectId.HasValue ? $"project-{metadata.ProjectId}" : "personal")}/{Guid.NewGuid():N}{extension}";
        try
        {
            await _storage.UploadAsync(stream, newPath);
            var oldPath = document.FilePath;
            document.OriginalFileName = Path.GetFileName(originalFileName);
            document.FilePath = newPath;
            document.FileType = contentType;
            document.FileSize = fileSize;
            document.UpdatedDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            await _storage.DeleteAsync(oldPath);
            await RecordActivityAsync(documentId, requestingUserId, "replace", null);
            return DocumentOperationResult.Ok(document);
        }
        catch
        {
            await _storage.DeleteAsync(newPath);
            return DocumentOperationResult.Fail("The replacement failed. The previous document file remains available.");
        }
    }

    public async Task<DocumentOperationResult> DeleteAsync(int documentId, int requestingUserId)
    {
        var document = await _context.Documents.FindAsync(documentId);
        if (document == null) return DocumentOperationResult.Fail("Document not found.");
        if (!await CanDeleteAsync(document, requestingUserId)) return DocumentOperationResult.Fail("You are not permitted to delete this document.");

        var storedPath = document.FilePath;
        try
        {
            _context.Documents.Remove(document);
            await _context.SaveChangesAsync();
            await _storage.DeleteAsync(storedPath);
            await RecordActivityAsync(null, requestingUserId, "delete", "Document metadata deleted");
            return DocumentOperationResult.Ok(document);
        }
        catch
        {
            return DocumentOperationResult.Fail("Deletion could not be completed consistently. Retry the operation.");
        }
    }

    public async Task<DocumentOperationResult> ShareWithUserAsync(int documentId, int recipientUserId, int requestingUserId)
    {
        var document = await _context.Documents.FindAsync(documentId);
        if (document == null || !await CanShareAsync(document, requestingUserId)) return DocumentOperationResult.Fail("Sharing is not permitted.");
        if (!await _context.Users.AnyAsync(u => u.UserId == recipientUserId)) return DocumentOperationResult.Fail("Recipient not found.");

        var existing = await _context.DocumentShares.FirstOrDefaultAsync(s => s.DocumentId == documentId
            && s.RecipientUserId == recipientUserId && s.IsActive);
        if (existing == null)
        {
            _context.DocumentShares.Add(new DocumentShare
            {
                DocumentId = documentId,
                RecipientUserId = recipientUserId,
                SharedByUserId = requestingUserId,
                SharedDate = DateTime.UtcNow,
                IsActive = true
            });
            await _context.SaveChangesAsync();
        }

        await _notifications.CreateNotificationAsync(new Notification
        {
            UserId = recipientUserId,
            Title = "Document shared",
            Message = $"A document named \"{document.Title}\" was shared with you.",
            Type = NotificationType.DocumentShared,
            Priority = NotificationPriority.Informational
        });
        await RecordActivityAsync(documentId, requestingUserId, "share", "Shared with named user");
        return DocumentOperationResult.Ok(document);
    }

    public async Task<DocumentOperationResult> ShareWithProjectAsync(int documentId, int projectId, int requestingUserId)
    {
        var document = await _context.Documents.FindAsync(documentId);
        if (document == null || !await CanShareAsync(document, requestingUserId)) return DocumentOperationResult.Fail("Sharing is not permitted.");

        var project = await _context.Projects.Include(p => p.ProjectMembers).FirstOrDefaultAsync(p => p.ProjectId == projectId);
        if (project == null) return DocumentOperationResult.Fail("Project not found.");

        var existing = await _context.DocumentShares.FirstOrDefaultAsync(s => s.DocumentId == documentId
            && s.ProjectId == projectId && s.IsActive);
        if (existing == null)
        {
            _context.DocumentShares.Add(new DocumentShare
            {
                DocumentId = documentId,
                ProjectId = projectId,
                SharedByUserId = requestingUserId,
                SharedDate = DateTime.UtcNow,
                IsActive = true
            });
            await _context.SaveChangesAsync();
        }

        var recipientIds = project.ProjectMembers.Select(pm => pm.UserId)
            .Append(project.ProjectManagerId).Distinct().Where(id => id != requestingUserId).ToList();
        foreach (var recipientId in recipientIds)
        {
            await _notifications.CreateNotificationAsync(new Notification
            {
                UserId = recipientId,
                Title = "Project document shared",
                Message = $"A document named \"{document.Title}\" was shared with the project.",
                Type = NotificationType.ProjectDocument,
                Priority = NotificationPriority.Informational
            });
        }
        await RecordActivityAsync(documentId, requestingUserId, "share", "Shared with project team");
        return DocumentOperationResult.Ok(document);
    }

    public async Task<List<DocumentShare>> GetActiveSharesAsync(int documentId, int requestingUserId)
    {
        var document = await _context.Documents.FindAsync(documentId);
        if (document == null || !await CanShareAsync(document, requestingUserId)) return new List<DocumentShare>();
        return await _context.DocumentShares.Include(s => s.RecipientUser).Include(s => s.Project)
            .Where(s => s.DocumentId == documentId && s.IsActive).OrderByDescending(s => s.SharedDate).ToListAsync();
    }

    public async Task<DocumentOperationResult> RevokeShareAsync(int documentShareId, int requestingUserId)
    {
        var share = await _context.DocumentShares.Include(s => s.Document).FirstOrDefaultAsync(s => s.DocumentShareId == documentShareId);
        if (share == null) return DocumentOperationResult.Fail("Share not found.");
        if (!await CanShareAsync(share.Document, requestingUserId)) return DocumentOperationResult.Fail("Revoking this share is not permitted.");
        share.IsActive = false;
        await _context.SaveChangesAsync();
        await RecordActivityAsync(share.DocumentId, requestingUserId, "revoke", null);
        return DocumentOperationResult.Ok(share.Document);
    }

    public async Task<bool> CanAccessAsync(int documentId, int requestingUserId)
    {
        var document = await _context.Documents.Include(d => d.Shares).FirstOrDefaultAsync(d => d.DocumentId == documentId);
        if (document == null) return false;
        var user = await _context.Users.FindAsync(requestingUserId);
        if (user?.Role == UserRole.Administrator) return true;
        if (document.UploadedByUserId == requestingUserId) return true;

        if (document.ProjectId.HasValue && await IsProjectMemberOrManagerAsync(document.ProjectId.Value, requestingUserId)) return true;

        var projectIds = await _context.ProjectMembers.Where(pm => pm.UserId == requestingUserId).Select(pm => pm.ProjectId).ToListAsync();
        return document.Shares.Any(s => s.IsActive
            && (s.RecipientUserId == requestingUserId || (s.ProjectId.HasValue && projectIds.Contains(s.ProjectId.Value))));
    }

    public async Task RecordActivityAsync(int? documentId, int actorUserId, string action, string? details = null)
    {
        _context.DocumentActivities.Add(new DocumentActivity
        {
            DocumentId = documentId,
            ActorUserId = actorUserId,
            Action = action,
            Details = string.IsNullOrWhiteSpace(details) ? null : details,
            ActivityDate = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();
    }

    public async Task<DocumentReport> GetAdministratorReportAsync(int requestingUserId)
    {
        var user = await _context.Users.FindAsync(requestingUserId);
        if (user?.Role != UserRole.Administrator) return new DocumentReport();

        var documents = await _context.Documents.Include(d => d.UploadedBy).ToListAsync();
        var activities = await _context.DocumentActivities.Include(a => a.Actor)
            .OrderByDescending(a => a.ActivityDate).Take(100).ToListAsync();

        return new DocumentReport
        {
            DocumentCount = documents.Count,
            FileTypes = documents.GroupBy(d => d.FileType).ToDictionary(g => g.Key, g => g.Count()),
            Ownership = documents.GroupBy(d => d.UploadedBy.DisplayName).ToDictionary(g => g.Key, g => g.Count()),
            Categories = documents.GroupBy(d => d.Category).ToDictionary(g => g.Key, g => g.Count()),
            RecentActivity = activities
        };
    }

    private async Task<List<Document>> ApplyFiltersAndSortAsync(IQueryable<Document> query, DocumentFilters? filters)
    {
        if (filters == null) return await query.OrderByDescending(d => d.UploadedDate).ToListAsync();
        if (!string.IsNullOrWhiteSpace(filters.Search))
        {
            var search = filters.Search.Trim().ToLower();
            query = query.Where(d => d.Title.ToLower().Contains(search)
                || (d.Description != null && d.Description.ToLower().Contains(search))
                || (d.Tags != null && d.Tags.ToLower().Contains(search))
                || d.UploadedBy.DisplayName.ToLower().Contains(search)
                || (d.Project != null && d.Project.Name.ToLower().Contains(search)));
        }
        if (!string.IsNullOrWhiteSpace(filters.Category)) query = query.Where(d => d.Category == filters.Category);
        if (filters.ProjectId.HasValue) query = query.Where(d => d.ProjectId == filters.ProjectId.Value);
        if (filters.FromDate.HasValue) query = query.Where(d => d.UploadedDate >= filters.FromDate.Value);
        if (filters.ToDate.HasValue) query = query.Where(d => d.UploadedDate <= filters.ToDate.Value);

        IOrderedQueryable<Document> ordered = filters.SortBy.ToLowerInvariant() switch
        {
            "title" => filters.SortDescending ? query.OrderByDescending(d => d.Title) : query.OrderBy(d => d.Title),
            "category" => filters.SortDescending ? query.OrderByDescending(d => d.Category) : query.OrderBy(d => d.Category),
            "filesize" => filters.SortDescending ? query.OrderByDescending(d => d.FileSize) : query.OrderBy(d => d.FileSize),
            _ => filters.SortDescending ? query.OrderByDescending(d => d.UploadedDate) : query.OrderBy(d => d.UploadedDate)
        };
        return await ordered.ToListAsync();
    }

    private async Task<bool> IsProjectMemberOrManagerAsync(int projectId, int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user?.Role == UserRole.Administrator) return true;
        return await _context.Projects.AnyAsync(p => p.ProjectId == projectId
            && (p.ProjectManagerId == userId || p.ProjectMembers.Any(pm => pm.UserId == userId)));
    }

    private async Task<bool> CanAccessTaskAsync(TaskItem task, int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user?.Role == UserRole.Administrator) return true;
        if (task.AssignedUserId == userId || task.CreatedByUserId == userId) return true;
        if (task.ProjectId.HasValue) return await IsProjectMemberOrManagerAsync(task.ProjectId.Value, userId);
        return false;
    }

    private async Task<bool> CanEditAsync(Document document, int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user?.Role == UserRole.Administrator) return true;
        if (document.UploadedByUserId == userId) return true;
        if (document.ProjectId.HasValue)
        {
            var project = await _context.Projects.FindAsync(document.ProjectId.Value);
            return project?.ProjectManagerId == userId;
        }
        return false;
    }

    private async Task<bool> CanDeleteAsync(Document document, int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user?.Role == UserRole.Administrator) return true;
        if (document.UploadedByUserId == userId) return true;
        if (document.ProjectId.HasValue)
        {
            var project = await _context.Projects.FindAsync(document.ProjectId.Value);
            return project?.ProjectManagerId == userId;
        }
        return false;
    }

    private async Task<bool> CanShareAsync(Document document, int userId)
        => await CanEditAsync(document, userId);

    private async Task NotifyProjectMembersAsync(Document document, int requestingUserId, bool includeUploader)
    {
        if (!document.ProjectId.HasValue) return;
        var project = await _context.Projects.Include(p => p.ProjectMembers).FirstOrDefaultAsync(p => p.ProjectId == document.ProjectId.Value);
        if (project == null) return;
        var recipientIds = project.ProjectMembers.Select(pm => pm.UserId).Append(project.ProjectManagerId).Distinct().ToList();
        foreach (var recipientId in recipientIds)
        {
            if (!includeUploader && recipientId == requestingUserId) continue;
            await _notifications.CreateNotificationAsync(new Notification
            {
                UserId = recipientId,
                Title = "Project document added",
                Message = $"A document named \"{document.Title}\" was added to the project.",
                Type = NotificationType.ProjectDocument,
                Priority = NotificationPriority.Informational
            });
        }
    }
}
