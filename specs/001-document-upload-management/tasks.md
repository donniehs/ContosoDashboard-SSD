# Tasks: Document Upload and Management

**Input**: Design documents from `/specs/001-document-upload-management/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/

**Tests**: Tests are not explicitly requested in the specification, so no dedicated test tasks are generated.

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Prepare feature-specific project structure and configuration.

- [x] T001 Create the document storage directory configuration and `AppData/uploads` root in `ContosoDashboard/appsettings.json`, `ContosoDashboard/Program.cs`, and `ContosoDashboard/AppData/uploads/.gitkeep`
- [x] T002 [P] Add document feature navigation entry and route imports in `ContosoDashboard/Shared/NavMenu.razor` and `ContosoDashboard/Pages/_Imports.razor`
- [x] T003 [P] Add a document category allowlist configuration in `ContosoDashboard/appsettings.json` for Project Documents, Team Resources, Personal Files, Reports, Presentations, and Other

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core entities and infrastructure that block every user story.

**CRITICAL**: No user story work can begin until this phase is complete.

- [x] T004 Create `Document` integer entity in `ContosoDashboard/Models/Document.cs`, implementing required `Document.Title`, `Document.Category`, `Document.OriginalFileName`, `Document.FilePath`, `Document.FileType`, `Document.FileSize`, `Document.UploadedByUserId`, and optional `Document.Description`, `Document.ProjectId`, `Document.CreatedTaskId`, `Document.Tags`, `Document.UploadedDate`, and `Document.UpdatedDate` constraints from `data-model.md`
- [x] T005 [P] Create `DocumentShare` integer entity in `ContosoDashboard/Models/DocumentShare.cs`, implementing required `DocumentShare.DocumentId`, `DocumentShare.SharedByUserId`, `DocumentShare.SharedDate`, `DocumentShare.IsActive`, and optional `DocumentShare.RecipientUserId` or `DocumentShare.ProjectId` constraints from `data-model.md`
- [x] T006 [P] Create `DocumentActivity` integer entity in `ContosoDashboard/Models/DocumentActivity.cs`, implementing `DocumentActivity.ActorUserId`, `DocumentActivity.Action`, `DocumentActivity.ActivityDate`, optional `DocumentActivity.DocumentId`, and `DocumentActivity.Details` constraints from `data-model.md`
- [x] T007 Register `DbSet` properties and entity relationships for `Document`, `DocumentShare`, and `DocumentActivity` in `ContosoDashboard/Data/ApplicationDbContext.cs`
- [x] T008 [P] Define `IFileStorageService` and `LocalFileStorageService` in `ContosoDashboard/Services/IFileStorageService.cs` and `ContosoDashboard/Services/LocalFileStorageService.cs`, including root confinement and GUID-based relative paths
- [x] T009 [P] Define `IDocumentScanner` and mock clean/reject/failure scanner behavior in `ContosoDashboard/Services/IDocumentScanner.cs` and `ContosoDashboard/Services/MockDocumentScanner.cs`
- [x] T010 Implement `IDocumentService` and `DocumentService` foundations in `ContosoDashboard/Services/DocumentService.cs`, including role, owner, project membership, direct-share, and project-manager authorization helpers
- [x] T011 Register document storage, scanner, and document service dependencies in `ContosoDashboard/Program.cs`
- [x] T012 Add authorized download and preview Razor Page handlers in `ContosoDashboard/Pages/DocumentFile.cshtml` and `ContosoDashboard/Pages/DocumentFile.cshtml.cs`
- [x] T013 Apply the EF model to the existing SQLite database and ensure the application creates document tables without producing orphan seed state in `ContosoDashboard/Program.cs`

**Checkpoint**: Foundation ready; all user stories can begin implementation.

---

## Phase 3: User Story 1 - Upload and Organize Documents (Priority: P1) 🎯 MVP

**Goal**: Permit authenticated users to upload, validate, scan, store, and organize supported documents.

**Independent Test**: An employee uploads a valid PDF with required metadata and finds it in My Documents; oversized, unsupported, and scan-failed files are rejected without metadata or orphan files.

### Implementation for User Story 1

- [x] T014 [P] [US1] Implement file allowlist, 25 MB limit, required title/category validation, and MIME/extension checks in `ContosoDashboard/Services/DocumentService.cs`; use `Document.Category`, `Document.FileSize`, and `Document.FileType` from `data-model.md`
- [x] T015 [P] [US1] Implement generate-path-before-save, file-save-before-metadata, and orphan cleanup behavior in `ContosoDashboard/Services/DocumentService.cs` using `Document.FilePath` and `Document.UploadedByUserId` constraints from `data-model.md`
- [x] T016 [US1] Implement project and task association authorization in `ContosoDashboard/Services/DocumentService.cs` for `Document.ProjectId` and `Document.CreatedTaskId` from `data-model.md`
- [x] T017 [P] [US1] Add document upload request and result models in `ContosoDashboard/Models/DocumentUploadRequest.cs` and `ContosoDashboard/Models/DocumentOperationResult.cs`
- [x] T018 [US1] Implement upload and My Documents service operations in `ContosoDashboard/Services/DocumentService.cs`
- [x] T019 [US1] Create `/documents` upload and My Documents Blazor page in `ContosoDashboard/Pages/Documents.razor` with title/category metadata fields, project/task selectors, progress, and success/error states
- [x] T020 [US1] Add upload navigation and document count initialization to `ContosoDashboard/Shared/NavMenu.razor` and `ContosoDashboard/Pages/Index.razor`
- [x] T021 [US1] Record upload activity in `ContosoDashboard/Services/DocumentService.cs` using `DocumentActivity.Action = "Upload"` and sanitized `DocumentActivity.Details` rules from `data-model.md`

**Checkpoint**: User Story 1 is independently functional and deliverable as the MVP.

---

## Phase 4: User Story 2 - Find, Preview, Download, and Manage Documents (Priority: P2)

**Goal**: Permit authorized users to browse, search, filter, preview, download, edit, replace, and delete documents.

**Independent Test**: A permitted user searches and finds an owned/project document, previews or downloads it, updates metadata, replaces the file, and deletes it after confirmation.

### Implementation for User Story 2

- [x] T022 [P] [US2] Implement permitted search, category/project/date filtering, and title/upload-date/category/file-size sorting in `ContosoDashboard/Services/DocumentService.cs` for `Document.Title`, `Document.Description`, `Document.Category`, `Document.FileSize`, `Document.UploadedDate`, `Document.ProjectId`, and `Document.UploadedByUserId` from `data-model.md`
- [x] T023 [P] [US2] Implement owner, project-member, direct-share, project-manager, and administrator access checks in `ContosoDashboard/Services/DocumentService.cs`
- [x] T024 [US2] Implement metadata edit and file replacement operations in `ContosoDashboard/Services/DocumentService.cs`, preserving `Document.FilePath` and `Document.UpdatedDate` constraints from `data-model.md`
- [x] T025 [US2] Implement confirmed permanent deletion of metadata and file in `ContosoDashboard/Services/DocumentService.cs` and `ContosoDashboard/Services/LocalFileStorageService.cs`
- [x] T026 [US2] Complete authorized PDF/image preview and download behavior in `ContosoDashboard/Pages/DocumentFile.cshtml.cs`, including missing-file handling
- [x] T027 [US2] Add document table filtering, sorting, preview/download/edit/replace/delete controls to `ContosoDashboard/Pages/Documents.razor`
- [x] T028 [US2] Record download, preview, edit, replace, and delete activity in `ContosoDashboard/Services/DocumentService.cs` using `DocumentActivity.Action` and `DocumentActivity.ActivityDate` constraints from `data-model.md`
- [x] T029 [US2] Add project document display to `ContosoDashboard/Pages/ProjectDetails.razor` with project-team-only actions

**Checkpoint**: User Story 1 and User Story 2 work independently and together.

---

## Phase 5: User Story 3 - Share Documents and Receive Notifications (Priority: P3)

**Goal**: Permit owners to share documents with named users or project teams and notify recipients.

**Independent Test**: An owner directly or project-team shares a document; recipients see it in Shared with Me and receive one in-app notification.

### Implementation for User Story 3

- [x] T030 [P] [US3] Implement direct named-user and project-team share creation and revoke operations in `ContosoDashboard/Services/DocumentService.cs` using `DocumentShare.RecipientUserId` or `DocumentShare.ProjectId`, `DocumentShare.IsActive`, `DocumentShare.SharedByUserId`, and `DocumentShare.SharedDate` constraints from `data-model.md`
- [x] T031 [US3] Implement Shared with Me retrieval and project-team membership evaluation in `ContosoDashboard/Services/DocumentService.cs`
- [x] T032 [US3] Extend `NotificationType` in `ContosoDashboard/Models/Notification.cs` for document sharing and project-document events
- [x] T033 [US3] Create direct-share and project-team notifications in `ContosoDashboard/Services/DocumentService.cs` using `INotificationService`
- [x] T034 [US3] Add share, revoke, and Shared with Me controls to `ContosoDashboard/Pages/Documents.razor`
- [x] T035 [US3] Record share and revoke activity in `ContosoDashboard/Services/DocumentService.cs` using `DocumentActivity.Action`, `DocumentActivity.ActorUserId`, and `DocumentActivity.ActivityDate` from `data-model.md`

**Checkpoint**: User Stories 1, 2, and 3 are independently testable and integrated without compromising access control.

---

## Phase 6: User Story 4 - Integrate Documents with Tasks and Dashboard (Priority: P4)

**Goal**: Surface documents in task workflows and dashboard summaries.

**Independent Test**: A permitted task user uploads or attaches a document, task/project association is correct, and the dashboard shows document count and five recent uploads.

### Implementation for User Story 4

- [x] T036 [P] [US4] Implement task document retrieval and task-upload association in `ContosoDashboard/Services/DocumentService.cs` using `Document.CreatedTaskId` and `Document.ProjectId` constraints from `data-model.md`
- [x] T037 [P] [US4] Implement recent owned documents and document count in `ContosoDashboard/Services/DashboardService.cs` and `ContosoDashboard/Models/DashboardSummary.cs` if a summary model exists
- [x] T038 [US4] Add task document list and upload/attach controls to `ContosoDashboard/Pages/Tasks.razor` or `ContosoDashboard/Pages/TaskDetails.razor` based on existing task UI structure
- [x] T039 [US4] Add recent document and document count dashboard components to `ContosoDashboard/Pages/Index.razor`
- [x] T040 [US4] Notify eligible project members when a project document is added in `ContosoDashboard/Services/DocumentService.cs` using `INotificationService`

**Checkpoint**: All four user stories are implemented and independently observable.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Audit reporting, hardening, documentation, performance, and final validation.

- [x] T041 Implement administrator document reporting queries for uploaders, types, access patterns, and ownership in `ContosoDashboard/Services/DocumentService.cs`
- [x] T042 Add administrator reporting UI in `ContosoDashboard/Pages/DocumentReports.razor` and navigation in `ContosoDashboard/Shared/NavMenu.razor`
- [x] T043 [P] Add missing-file and partial-operation handling across `ContosoDashboard/Services/DocumentService.cs` and `ContosoDashboard/Services/LocalFileStorageService.cs`
- [x] T044 [P] Enforce cleanup of partial storage and database writes across document upload, replace, delete, and revoke operations in `ContosoDashboard/Services/DocumentService.cs`
- [x] T045 [P] Update `ContosoDashboard/appsettings.json` and `ContosoDashboard/README.md` or root `README.md` with the storage root, upload limits, mock scanner behavior, and offline setup
- [ ] T046 [P] Review security-sensitive document routes and services for unauthorized preview/download, path traversal, and IDOR risks across `ContosoDashboard/Pages/DocumentFile.cshtml.cs` and `ContosoDashboard/Services/DocumentService.cs`
- [ ] T047 Run restore, build, application startup, and `specs/001-document-upload-management/quickstart.md` validation from the repository root

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; can start immediately.
- **Foundational (Phase 2)**: Depends on Setup completion and blocks all user stories.
- **User Stories (Phase 3+)**: All depend on Foundational completion and can then proceed in priority or parallel order.
- **Polish (Final Phase)**: Depends on all desired user stories being complete.

### User Story Dependencies

- **User Story 1 (P1)**: Independent after the foundational entities and storage services exist.
- **User Story 2 (P2)**: Uses US1 documents and storage but remains independently testable.
- **User Story 3 (P3)**: Uses Document and existing Project/User entities but remains independently testable.
- **User Story 4 (P4)**: Uses US1 documents and existing Task/Project/Dashboard services but remains independently testable.

### Within Each User Story

- Models and foundational contracts precede services.
- Services precede endpoints and UI.
- Core implementation precedes integration.
- Story completion precedes its checkpoint validation.

## Parallel Execution Examples

### User Story 1

- T014 validation and allowlist implementation
- T015 storage transaction implementation
- T017 upload request/result models
- T019 Blazor upload page

### User Story 2

- T022 search/filter/sort implementation
- T023 access checks
- T027 Documents page controls
- T029 project details integration

### User Story 3

- T030 share service operations
- T032 notification type extension
- T034 sharing UI
- T035 share activity recording

### User Story 4

- T036 task document service operations
- T037 dashboard summary operations
- T038 task UI integration
- T039 dashboard UI integration

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup.
2. Complete Phase 2: Foundational.
3. Complete Phase 3: User Story 1.
4. Stop and validate an employee can upload and find valid documents while invalid uploads are rejected.
5. Deploy or demonstrate the upload MVP if ready.

### Incremental Delivery

1. Complete Setup and Foundation.
2. Add User Story 1 for the MVP.
3. Add User Story 2 for management and secure access.
4. Add User Story 3 for controlled sharing and notifications.
5. Add User Story 4 for task and dashboard integration.

### Parallel Team Strategy

1. Complete Setup and Foundation together.
2. Assign US1, US2, US3, and US4 to separate developers after Foundation completes.
3. Integrate only after each story passes its checkpoint.

## Format Validation

- Every task starts with `- [ ]`.
- Every task has a sequential ID in execution order.
- [P] appears only for tasks that modify independent files or have independent implementation scope.
- Every user-story phase task carries `[US1]`, `[US2]`, `[US3]`, or `[US4]`.
- Every task description identifies an exact file path or explicit artifact path.
