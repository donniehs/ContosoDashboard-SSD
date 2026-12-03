<!--
Sync Impact Report:
- Version change: placeholder → 1.0.0
- Modified principles: all placeholder principles replaced with project principles
- Added sections: Core Principles, Technical Constraints, Development Workflow
- Removed sections: no named sections existed in the prior scaffold
- Follow-up TODOs: establish and record the original ratification date
-->

# ContosoDashboard Constitution

## Core Principles

### I. Training-First Scope

ContosoDashboard MUST remain an educational application that favors clear, local
implementation over production assumptions. Authentication, authorization, data,
and infrastructure MUST remain recognizable as training examples. Production-only
controls MUST be documented instead of presented as fully implemented.

The repository MUST NOT imply production readiness, active maintenance, or cloud
deployment support when those capabilities are absent.

### II. Offline-First and Cross-Platform

Features MUST run locally without mandatory external services. Database and infrastructure
choices MUST support the available development platform and MUST be explicit in
configuration. Infrastructure dependencies SHOULD use interfaces and dependency
injection so implementations can change without rewriting application behavior.

Local seed data and automatically created development databases are permitted for
training exercises. Migrations and repeatable setup MUST be used before applying
schema changes to shared or production-like environments.

### III. Security Boundaries

All non-public pages and data operations MUST enforce authentication and authorization.
Data access MUST preserve role boundaries and user isolation, including ownership and
IDOR checks in the service layer. Security middleware and page-level directives MUST
work together as defense in depth.

Mock authentication MUST remain clearly identified as training-only. Real passwords,
credential storage, MFA, and external identity integration MUST be excluded from
mock login flows. Security-sensitive behavior MUST be covered by tests that demonstrate
allowed and denied access.

### IV. Test-First for Behavior Changes

Behavior changes MUST begin with a focused test or executable validation that captures
the intended result. Tests SHOULD cover models, authorization, service boundaries,
database behavior, and HTTP or component workflows as applicable.

A change MUST not be merged while a targeted test or build is failing. Each pull request
MUST document validation performed and any known limitations or warnings.

### V. Small, Explicit, Maintainable Changes

Implementation MUST preserve clear separation among models, data access, services,
and Razor pages or components. Changes MUST remain narrowly scoped to the requested
behavior and MUST follow existing repository conventions.

Public APIs and configuration MUST be named explicitly. New dependencies require a
local need, and complexity MUST be justified where a simpler implementation is available.
The project MUST avoid introducing speculative abstractions or production infrastructure.

## Technical Constraints

The application MUST use ASP.NET Core and Blazor Server conventions consistent with
its target framework. The application MUST compile with nullable reference analysis
enabled and MUST resolve build errors before submission. Existing package and framework
vulnerability warnings MUST be reviewed and documented.

Database configuration MUST remain independent of platform-specific features. Cross-platform
development databases such as SQLite are preferred for local exercises. SQL Server or
Azure SQL may be used through provider configuration only when explicitly required.

Documentation MUST include setup prerequisites, run commands, database behavior,
authenticated training users, and known limitations.

## Development Workflow

Every feature MUST follow the repository's Spec Kit workflow: specify the behavior,
plan the implementation, generate actionable tasks, implement those tasks, and validate
the result. Constitution conflicts MUST be resolved before implementation work proceeds.

Pull requests MUST include the feature purpose, changed behavior, validation commands,
and any migration or configuration impact. Generated files MUST be reproducible from
source changes rather than checked in as unexplained artifacts.

## Governance

This constitution supersedes informal development preferences for project contributions.
Amendments MUST update this document, increment the semantic version, and include a
Sync Impact Report. Amendments require a documented migration or compatibility plan
when they change principles, technology constraints, or workflow gates.

Versioning follows semantic versioning: MAJOR for incompatible governance or principle
changes, MINOR for new or materially expanded principles and sections, and PATCH for
clarifications or wording corrections. The governance review MUST verify compliance for
features, pull requests, and architectural changes before completion.

**Version**: 1.0.0 | **Ratified**: TODO(RATIFICATION_DATE): Record the original adoption date | **Last Amended**: 2026-12-03

