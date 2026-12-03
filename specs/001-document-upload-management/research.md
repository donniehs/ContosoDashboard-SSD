# Research: Document Upload and Management

## Decision: Local Filesystem Storage

**Decision**: Store files under `ContosoDashboard/AppData/uploads/{userId}/{projectId-or-personal}/{guid}.{extension}` and expose access through authorization-checked endpoints.

**Rationale**: This keeps training data offline and prevents browser access to uploaded files. GUID-based names preserve portable paths and prevent path traversal.

**Alternatives considered**:
- Store files in `wwwroot`: rejected because it exposes documents without application authorization.
- Store bytes in SQLite: rejected because binary payloads complicate 25 MB files, backups, and migration.
- Azure Blob Storage: reserved for future implementation; no external SDK or cloud dependency is allowed now.

## Decision: Storage Abstraction

**Decision**: Define `IFileStorageService` with upload, download, delete, and optional preview URL operations. Implement `LocalFileStorageService` for development.

**Rationale**: The existing service pattern can preserve business logic while replacing only infrastructure for future cloud migration.

**Alternatives considered**:
- Direct `System.IO` calls in pages and `DocumentService`: rejected because it mixes infrastructure and authorization concerns.
- Repository abstraction around EF Core: rejected as unnecessary for the existing one-project architecture.

## Decision: Mock Malware Scanner

**Decision**: Define an injectable `IDocumentScanner` and a local mock implementation configurable for clean, infected, and scanner-failure outcomes.

**Rationale**: The specification requires every upload to pass a screening gate while preserving an offline, testable training environment.

**Alternatives considered**:
- External antivirus daemon: rejected because it makes the local training app platform-dependent.
- Quarantine workflow: deferred because it adds administration complexity not required by the clarified behavior.
- Fake scanner that always approves: rejected because it cannot demonstrate security failure paths.

## Decision: EF Core Data Model

**Decision**: Use integer `DocumentId`, `DocumentShareId`, and `DocumentActivityId`; store category and MIME type as text/strings; use integer foreign keys to existing `User`, `Project`, and `TaskItem` entities.

**Rationale**: This matches existing key conventions and the stakeholder constraint for text categories.

**Alternatives considered**:
- GUID document keys: rejected by the specification.
- Integer category enum: rejected because the specification requires text categories.

## Decision: Authorization Model

**Decision**: Enforce access in `DocumentService` and again in download/preview endpoints. Owners and permitted project members have access; project managers have deletion authority; administrators have audit access.

**Rationale**: Existing services already enforce role/ownership checks, and direct file endpoints must independently prevent IDOR.

**Alternatives considered**:
- Page-only authorization: rejected because direct URLs would bypass UI controls.
- Database row-level security: unsupported by the existing SQLite training setup.

## Decision: Upload Transaction Sequence

**Decision**: Validate metadata and file, screen the file, generate a unique relative path, save the file, then create the EF metadata row. Delete the file when metadata persistence fails; remove metadata or report failure when storage replacement/delete fails.

**Rationale**: This prevents duplicate metadata paths and both database-only and file-only orphan states described by the specification.

**Alternatives considered**:
- Save metadata before file: rejected because it creates incomplete records if file storage fails.
- Store file before validation: rejected because unsupported or oversized files must not be retained.

## Decision: Sharing Scope

**Decision**: Support explicit named-user shares and project-team shares. Project-team membership is derived from `ProjectMember`; direct shares remain valid independently of later project membership changes.

**Rationale**: This implements the clarification while reusing existing project membership data.

**Alternatives considered**:
- Named-user shares only: rejected after clarification.
- Role-group sharing: deferred because no separate role recipient workflow was specified.
