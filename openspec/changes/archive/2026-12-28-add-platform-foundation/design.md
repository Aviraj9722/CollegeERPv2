# Design

## Context

Sign-in, institutions and user management already run on .NET 8, ASP.NET Core MVC, Entity Framework Core and SQL Server, the same stack as TradingInvozy. The first migration is applied to `CollegeERPv2`, on a server that holds other applications' databases.

Isolation today covers users only. `UserService` adds the institution condition to each query by hand, with `ICurrentInstitution` supplying the institution from the sign-in cookie. That is safe for one entity, but easy to forget once there are many.

There is no audit trail, no file storage and no secret scan yet.

## Goals / Non-Goals

**Goals:**

- One enforced path for institution-scoped data access.
- Protection that new entities get without extra work in each feature.

**Non-Goals:**

- Module access, staff profiles and image uploads, which come in `add-institutions-and-users`.
- Rewriting the sign-in and user management that already work.
- A separate database per institution.

## Decisions

### 1. One shared database with an institution ID on every row

All institution-owned tables carry a required `InstitutionId`. The one exception is `AspNetUsers`, where it is empty for platform admins. A database per institution isolates more strongly, but makes migrations, backups and small-school costs harder. Shared tables suit many small institutions.

### 2. Isolation is applied centrally

Each institution-owned entity implements one small interface. `AppDbContext` then adds the filter to every query on it, sets the institution when a record is added, and refuses to save a record of another institution. The institution always comes from `ICurrentInstitution`, never from a value sent by the browser. When no institution is signed in, the filter returns no records instead of failing.

Users stay outside this filter, because sign-in must find a user before the institution is known. `UserService` keeps its own conditions, which tests already cover.

- *Conditions in each service:* rejected for new entities, because one forgotten condition leaks another institution's data.
- *Row-level security in SQL Server:* a possible second barrier later. It needs the session's institution set on every connection, so it is not part of this change.

### 3. Records of another institution look missing

Requests for another institution's record return "not found", not "forbidden", so nobody can learn that the record exists.

### 4. Audit entries are append-only

The audit trail stores actor, institution, action, record, time and changed fields. Passwords and full identity numbers are never written to it.

Entries are written in the same save as the change itself, so neither can exist without the other. Actions that already exist (institutions, users, passwords and status changes) are recorded too.

### 5. Files are stored outside the web folder

Uploaded files get a random name in a private folder and are served only through a controller that checks access. Files placed in `wwwroot` would be open to anyone with the link. The folder is a setting, because its location depends on the hosting chosen in task 1.2.

### 6. Tests on SQL Server as well

The automated tests use an in-memory SQLite database, which is fast but does not run the migrations. A separate check applies and undoes the migrations on a SQL Server test database, never on `CollegeERPv2`.

### 7. Hosted on one local computer for now

The owner chose to run the application and SQL Server on the local computer, with the database `CollegeERPv2` only. Settings stay in .NET user secrets, and uploaded files in the folder of the `FileStorage:Folder` setting. Hosting on the internet is a later decision.

### 8. One limited database login

The login `CollegeERPv2App` may read, write and change tables in `CollegeERPv2`, because the setup command applies migrations with the same connection. It has no rights in any other database of an application.

## Data Model

| Table | Key columns |
| --- | --- |
| Institutions (exists) | Id, Code, Name, Type, IsActive, contact and affiliation details |
| AuditEntries (new) | Id, InstitutionId (null for platform actions), ActorId, Action, Entity, EntityId, Changes, CreatedUtc |
| StoredFiles (new) | Id, InstitutionId, FileName, ContentType, Size, CreatedUtc, CreatedBy |

## Risks / Trade-offs

- [A query bypasses the institution filter] → Central filter, plus an automated cross-institution test for every new entity.
- [A migration touches another application's database on the shared server] → Use a database login that has rights on `CollegeERPv2` only. Until then, `sa` can reach every database on the server.
- [The repository is public] → Secrets stay in server settings, and a secret scan runs before each merge.

## Migration Plan

The first migration is already applied. This change adds a migration with new tables only, so existing data is not touched. Rollback is undoing that migration, which removes the audit entries and file records.
