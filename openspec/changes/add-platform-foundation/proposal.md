# Proposal

## Why

The ERP will hold records for many schools and colleges in one database. Data separation, audit history and safe configuration must exist before any feature stores real data, because adding them later means reworking every table.

## What Changes

Already built, and kept as it is:

- The technology stack, recorded in `CLAUDE.md`: .NET 8, ASP.NET Core MVC, Entity Framework Core and SQL Server.
- The application skeleton, database migrations, automated tests and setup guide.
- Secrets read from settings outside the repository, and plain error pages with a reference number.

Still to build:

- Choose the hosting.
- Keep each institution's data separate on every read and write.
- Store uploaded files privately.
- Record who changed what in an audit trail, with a page that shows the history of a record.
- Use a database login limited to this database, and scan for secrets before each merge.

## Capabilities

### New Capabilities

- `tenant-isolation`: Keeps the data of every school and college separate while all of them share one application and one database.
- `audit-trail`: Records who created, changed or removed important records, so that an institution can trace any correction or dispute.
- `app-configuration`: Defines how the application receives its connection details and secrets, and how it behaves when they are missing.

### Modified Capabilities

None.

## Impact

- Extends the running application. Adds an audit table and file storage to the `CollegeERPv2` database.
- That database is on a server shared with other applications, so access must be limited to this one database. The application uses the server administrator login `sa` until task 2.2 is done.
- Every later change builds on the rules set here.
