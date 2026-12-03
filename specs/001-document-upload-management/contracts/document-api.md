# Contract: Document Operations

This feature uses application service methods and authorized Razor/Blazor endpoints rather than a separate public REST API.

## Storage Interface

```text
IFileStorageService.UploadAsync(stream, relativePath)
IFileStorageService.DownloadAsync(relativePath)
IFileStorageService.DeleteAsync(relativePath)
IFileStorageService.ExistsAsync(relativePath)
```

All operations reject absolute paths and paths outside the configured storage root.

## Document Service Operations

- `UploadAsync(request, requestingUserId, stream)` returns the created document or a validation/result outcome.
- `GetMyDocumentsAsync(requestingUserId, filters, sort)` returns permitted owned documents.
- `GetProjectDocumentsAsync(projectId, requestingUserId)` returns permitted project documents.
- `GetSharedDocumentsAsync(requestingUserId)` returns named and project-team shares.
- `SearchAsync(requestingUserId, query, filters, sort)` returns permitted matches.
- `GetDocumentAsync(documentId, requestingUserId)` returns accessible metadata or denies access.
- `UpdateMetadataAsync(documentId, request, requestingUserId)` updates only an owner or permitted manager.
- `ReplaceFileAsync(documentId, stream, metadata, requestingUserId)` validates/scans/stores the replacement and removes the prior file after success.
- `DeleteAsync(documentId, requestingUserId)` removes metadata and file after confirmation and permission checks.
- `ShareWithUserAsync(documentId, recipientUserId, requestingUserId)` creates a direct share and notification.
- `ShareWithProjectAsync(documentId, projectId, requestingUserId)` creates a project-team share and notifications.
- `RevokeShareAsync(documentShareId, requestingUserId)` revokes the share.

## Authorized File Endpoints

- Download: must authenticate, authorize, audit, and stream the stored file.
- Preview: must authenticate, authorize, verify a PDF/image MIME type, audit, and return a previewable response.
- Direct access: must deny any file outside the authorization and file-discovery rules.

## Validation Outcomes

- Unsupported file type: clear supported-format error.
- File over 25 MB: clear size-limit error.
- Malware scanner approves: continue upload.
- Malware scanner rejects: no storage or metadata change and clear rejection error.
- Scanner unavailable/fails: no storage or metadata change and clear retry/safety error.
- Storage failure: no orphan document metadata remains; clean up partial files.
- Database failure after file save: remove the newly saved file.
