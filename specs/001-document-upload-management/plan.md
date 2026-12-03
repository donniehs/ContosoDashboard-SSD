# Implementation Plan: Document Upload and Management

**Branch**: `001-document-upload-management` | **Date**: 2026-12-03 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/001-document-upload-management/spec.md`

**Note**: This template is filled in by the `/speckit.plan` command. See `.specify/templates/commands/plan.md` for the execution workflow.

## Summary

Add document upload, organization, search, preview/download, metadata management, sharing, task integration, dashboard integration, notifications, and audit reporting to the existing Blazor Server application.

The implementation uses EF Core with the existing SQLite provider, integer document entities, a local filesystem storage abstraction outside `wwwroot`, authorized download/preview endpoints, service-level authorization, and an injectable mock malware screening gate for training scenarios.

## Technical Context

<!--
  ACTION REQUIRED: Replace the content in this section with the technical details
  for the project. The structure here is presented in advisory capacity to guide
  the iteration process.
-->

**Language/Version**: C# 12 / ASP.NET Core .NET 10  
**Primary Dependencies**: EF Core 8.0.0, SQLite provider 8.0.0, Blazor Server, cookie authentication  
**Storage**: SQLite metadata database and local filesystem under `ContosoDashboard/AppData/uploads`  
**Testing**: Focused unit and integration tests in a new test project; browser checks for critical upload/download flows  
**Target Platform**: macOS, Windows, and Linux local development  
**Project Type**: Single Blazor Server web application  
**Performance Goals**: 25 MB upload in 30 seconds, list in 2 seconds, search in 2 seconds, preview in 3 seconds  
**Constraints**: Offline operation, no cloud SDK, files outside `wwwroot`, 25 MB per file, mock malware gate, service-level authorization  
**Scale/Scope**: Training application with lists and search for up to 500 documents

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Gate | Status | Evidence |
|---|---|---|
| Training-first scope | Pass | Local SQLite, local filesystem, cookie auth, and mock scanner. |
| Offline and cross-platform | Pass | No external service or cloud SDK is planned. |
| Security boundaries | Pass | Authorized endpoints plus service-level owner/project/share checks. |
| Test-first behavior | Pass | Focused storage, authorization, database, and HTTP/UI validation is planned. |
| Small maintainable changes | Pass | Existing Models/Services/Pages conventions remain unchanged. |
| Data and configuration | Pass | SQLite and configuration-backed storage root remain portable. |

## Project Structure

### Documentation (this feature)

```text
specs/001-document-upload-management/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── spec.md
├── contracts/
│   ├── document-api.md
│   └── document-ui.md
└── checklists/
    └── requirements.md
```

### Source Code (repository root)

```text
ContosoDashboard/
├── Data/
│   └── ApplicationDbContext.cs
├── Models/
│   ├── Document.cs
│   ├── DocumentShare.cs
│   └── DocumentActivity.cs
├── Services/
│   ├── DocumentService.cs
│   ├── IFileStorageService.cs
│   ├── LocalFileStorageService.cs
│   ├── IDocumentScanner.cs
│   └── MockDocumentScanner.cs
├── Pages/
│   ├── Documents.razor
│   ├── ProjectDetails.razor
│   ├── Tasks.razor
│   └── Index.razor
└── AppData/
    └── uploads/

tests/
├── unit/
├── integration/
└── contract/
```

**Structure Decision**: Keep the existing single Blazor Server project. Add document entities and services to existing `Models`, `Data`, and `Services` folders; add Blazor pages in `Pages`; add authorized file endpoints in the existing web project; and keep uploaded files under `AppData/uploads` outside `wwwroot`.

## Complexity Tracking

No constitution violations require exemption. The storage abstraction and mock scanner are required migration and test boundaries; they avoid external dependencies and keep the implementation aligned with existing service patterns.
