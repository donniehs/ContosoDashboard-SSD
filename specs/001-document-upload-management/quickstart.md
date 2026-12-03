# Quickstart: Document Upload and Management

## Prerequisites

- .NET 10 SDK
- The ContosoDashboard SQLite database initialized by the application
- A writable `ContosoDashboard/AppData/uploads` directory
- Existing mock login users and project membership seed data

## Start the Application

```bash
cd ContosoDashboard
dotnet restore
dotnet build
dotnet run
```

Open `http://localhost:5000` or the URL reported by `dotnet run`.

## Validate Upload

1. Sign in as an Employee or Project Manager.
2. Open `/documents`.
3. Select a PDF or image of at least one byte and no more than 25 MB.
4. Enter a title and select a category.
5. Associate a project when testing project-team access.
6. Submit the upload.

Expected outcome: progress appears, the mock scanner approves the file, metadata is created, and the document appears in My Documents.

## Validate Rejection

1. Attempt to upload a file larger than 25 MB.
2. Attempt to upload an unsupported extension.
3. Configure the mock scanner to reject a file.
4. Configure the mock scanner to report an unavailable or failed state.

Expected outcome: no metadata or accessible file is created for every rejection and the UI explains the result.

## Validate Access

1. Sign in as the document owner and create a project document.
2. Sign in as another project member and open project details.
3. Verify preview/download and unauthorized direct access behavior.
4. Sign in as a project manager and verify permitted deletion.
5. Sign in as an unrelated employee and verify direct access denial.

## Validate Sharing

1. Share a document with a named user.
2. Verify the recipient sees the document in Shared with Me and receives a notification.
3. Revoke the share and verify direct access is removed.
4. Share a document with an associated project team.
5. Verify project members receive access and notifications.

## Validate Task and Dashboard Integration

1. Open a permitted task.
2. Upload or attach a document.
3. Verify the document shows on the task and inherits the task project.
4. Open the dashboard and verify document count and five most recent documents.

## Validate Audit and Reporting

1. Perform upload, preview/download, edit, replace, share, revoke, and delete operations.
2. Sign in as an administrator.
3. Generate or inspect activity reports for uploader, document type, access, and delete actions.

## Build Validation

```bash
dotnet restore
dotnet build --no-restore
```

Expected outcome: restore and build complete without errors. Existing package vulnerability warnings remain visible and require separate review.
