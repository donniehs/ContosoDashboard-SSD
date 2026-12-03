# Contract: Document User Experience

## Documents Page

Route: `/documents`

Controls:
- Upload action
- Search field
- Category filter
- Project filter
- Date-range filter
- Sort by title, upload date, category, or file size
- Owned/shared scope selector

Table fields:
- Title
- Category
- Upload date
- File size
- Associated project
- Preview, download, edit, share, replace, and delete actions when permitted

States:
- Loading
- Empty
- Filtered/no matches
- Upload success
- Validation error
- Authorization denied
- Stored file unavailable

## Upload Experience

Required fields:
- File selection, one or more files
- Document title
- Category

Optional fields:
- Description
- Associated project
- Associated task
- Tags

Behavior:
- Show per-file progress and overall status.
- Complete validation before storage begins.
- Display the scanner, save, metadata, and completion status without exposing internal paths.
- Limit primary user interactions to file selection plus upload metadata and confirmation.

## Project Details Integration

- Show project documents in the project detail view.
- Project team members can list, preview, and download permitted documents.
- Project managers can upload and delete project documents.

## Task Integration

- Show attached documents on task details.
- Upload or attach actions inherit the task project.
- Unauthorized task users receive no document controls or records.

## Dashboard Integration

- Add document count to dashboard summaries.
- Add a recent documents section containing the last five owned uploads.
- Add a link to the full documents view.

## Notifications

- Shared document notifications link to the document or Shared with Me view.
- New project document notifications go to eligible project members.
- Notification text never exposes a storage path or browser-private file location.
