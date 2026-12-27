# College ERP v2 Claude Guide

Always follow this guide. If a request conflicts with it, say so and ask before going against it.

## Project overview

College ERP v2 is an office system for schools and colleges. Many institutions share one application, and each sees only its own data. Built so far: sign-in, institutions and user management, in English, Hindi and Marathi. See `README.md` for setup, roles and what is not built yet.

## Required workflow: OpenSpec first

When the user gives a requirement directly (a new feature, a change to existing behavior, or a fix), always start with OpenSpec, even if the request does not mention it and even if it looks small:

1. Run the `openspec-propose` skill to create a new change. If the requirement belongs to a change already in `openspec/changes/`, use `openspec-update-change` on that change instead of creating a duplicate.
2. Stop and show the user the plan. Do not edit application code until the user approves it.
3. After approval, implement it with `openspec-apply-change`.
4. Check the result with `openspec-verify-change` and the verification checklist below.
5. When the user confirms the work is finished, archive it with `openspec-archive-change`.

Questions, explanations, git operations, and edits to documentation or Claude configuration are not requirements and do not need a proposal. Skip OpenSpec for a requirement only when the user says so.

## Required skills

Skills live in `.claude/skills/`. Invoke each one with the Skill tool whenever its situation applies, without waiting to be asked:

- `karpathy-guidelines`: whenever writing, reviewing, or refactoring code.
- `localization`: whenever adding or changing user-facing text, pages, languages, or date/number/currency formatting.
- `openspec-propose`: every new requirement (see the workflow above).
- `openspec-explore`: when the user wants to think an idea through before proposing it.
- `openspec-new-change` and `openspec-continue-change`: when the user wants to create a change one artifact at a time.
- `openspec-ff-change`: when the user wants the remaining artifacts of a change created in one go.
- `openspec-update-change`: when the plan of an existing change must be revised.
- `openspec-apply-change`: when implementing an approved change.
- `openspec-verify-change`: when implementation is complete, before archiving.
- `openspec-sync-specs`: when main specs must be updated without archiving the change.
- `openspec-archive-change` and `openspec-bulk-archive-change`: when one or several finished changes are to be archived.
- `openspec-onboard`: when the user wants a guided walkthrough of OpenSpec.
- `openspec`: any other OpenSpec work, including edits to `openspec/config.yaml`.

When a new skill is added to `.claude/skills/`, add it to this list.

## Technology standards

- Target framework: .NET 8.
- UI: ASP.NET Core MVC with Razor views and Bootstrap-compatible CSS.
- Sign-in: ASP.NET Core Identity with cookies.
- Data access: Entity Framework Core with SQL Server.
- Database server for local development: `localhost`.
- Database name: `CollegeERPv2`.
- Use asynchronous EF Core APIs for database operations (`ToListAsync`, `FirstOrDefaultAsync`, `SaveChangesAsync`, etc.).
- Keep nullable reference types enabled.

## Architecture and dependency injection

- Controllers should coordinate requests and responses; business rules belong in services.
- Put new service contracts in `Services/Interfaces` and implementations in `Services`. The existing contracts (`IUserService`, `IInstitutionService`, `ICurrentInstitution`) sit beside their implementations; do not move them as a side effect of other work.
- Return `ServiceResult<T>` from service operations that can fail for a reason the user should see.
- Register every service explicitly in `Program.cs` with the narrowest suitable lifetime:
  - `Scoped` for request/business/data services.
  - `Singleton` only for stateless, thread-safe services with no scoped dependencies.
  - `Transient` for lightweight, stateless services when appropriate.
- Inject abstractions through constructors. Do not instantiate services directly inside controllers.
- Keep `AppDbContext` behind services when a feature has non-trivial business logic.

## Multi-institution SaaS rules

The institution is the tenant.

- Every institution-owned entity must include an `InstitutionId`.
- Every institution-owned query, insert, update, and delete must be scoped to the current institution.
- Take the institution from `ICurrentInstitution`, never from a form or URL. Do not duplicate this logic in controllers.
- Only platform admin features under `/admin` may take an institution ID from the URL, and they must require the `PlatformAdmin` role.
- Answer "not found" for another institution's record, exactly as for a missing one.
- Do not allow data from one institution to appear in another institution's views, reports, exports, or APIs.
- Design new tables and indexes with institution boundaries in mind. Prefer composite indexes such as `(InstitutionId, LoginName)` where appropriate.
- `InstitutionType` is a label only. No feature may behave differently because of it.

## Database and migrations

- Add schema changes through EF Core migrations; do not edit the database manually as the normal workflow.
- Use descriptive migration names. Keep migrations in `Data/Migrations`:
  `dotnet ef migrations add DescribeTheChange --project src/CollegeERP -o Data/Migrations`
- Do not run destructive migrations or drop data without explicit user approval.
- Keep connection strings and passwords in .NET user secrets for local development, never in `appsettings.json` or anywhere else in this repository. Never commit credentials.
- Use `TrustServerCertificate=True` only for local development; use proper certificate validation in production.

## MVC and UI conventions

- Keep shared navigation and application chrome in `Views/Shared/_Layout.cshtml`.
- Use view models instead of passing complex data through `ViewBag` or `ViewData`.
- The UI should work for both schools and colleges, and for office staff who are not technical.
- Preserve the responsive top navigation bar when adding features, and show each menu item only to the roles that can use it.
- Use accessible labels, semantic HTML, keyboard-friendly controls, and clear validation messages.
- Keep feature-specific styles organized and avoid breaking the shared layout on mobile widths.

## Security and validation

- Validate all user input on the server, even when client-side validation is present.
- Every page requires a signed-in user by default. Restrict each controller to its roles with `[Authorize(Roles = ...)]` and the constants in `RoleNames`; use `[AllowAnonymous]` only for pages that must be public.
- Put `[ValidateAntiForgeryToken]` on every POST action.
- Deactivate users instead of deleting them, so later records can still show who made them.
- Do not log passwords, connection strings, tokens, or sensitive student, staff, or institution information.
- Use parameterized EF Core queries; never concatenate user input into SQL.
- Add audit fields to important business records where practical (`CreatedUtc`, `UpdatedUtc`, `CreatedBy`, `UpdatedBy`).

## Verification checklist

Before considering a change complete:

1. Run `dotnet build`. A running copy of the application locks its files, so stop it first, or ask the user to if they started it.
2. Run relevant tests with `dotnet test`. Add tests for new behavior in `tests/CollegeERP.Tests`.
3. Check the changed files for compile/lint problems.
4. For database changes, create and review an EF migration before applying it.
5. Verify institution isolation for institution-owned data, with a test that tries to reach another institution's record.
6. Check the affected Razor views at desktop and mobile widths.

## Current application structure

In `src/CollegeERP/`:

- `Controllers/`: MVC controllers.
- `Models/`: entities, form inputs, and view models.
- `Data/`: `AppDbContext` and `Migrations/`.
- `Services/`: service contracts and implementations, sign-in, and the `setup` command.
- `Services/Interfaces/`: contracts for new services (created with the first one).
- `Views/`: Razor views and shared layout.
- `Resources/`: the English, Hindi and Marathi texts.
- `wwwroot/`: CSS, JavaScript, and static assets.

Elsewhere:

- `tests/CollegeERP.Tests/`: tests that run the real application on an in-memory SQLite database.
- `openspec/`: specs and changes.
