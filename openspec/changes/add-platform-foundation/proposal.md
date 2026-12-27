# Proposal

## Why

The ERP will hold records for many schools and colleges in one database. Data separation, audit history and safe configuration must exist before any feature stores real data, because adding them later means reworking every table.

## What Changes

- Settle the technology stack and record it in `openspec/config.yaml`.
- Create the application skeleton, database migrations and automated test setup.
- Keep each institution's data separate on every read and write.
- Record who changed what in an audit trail.
- Read all secrets from server settings, never from the repository.

## Capabilities

### New Capabilities

- `tenant-isolation`: Keeps the data of every school and college separate while all of them share one application and one database.
- `audit-trail`: Records who created, changed or removed important records, so that an institution can trace any correction or dispute.
- `app-configuration`: Defines how the application receives its connection details and secrets, and how it behaves when they are missing.

### Modified Capabilities

None.

## Impact

- New application, connected to the empty `CollegeERPv2` database.
- That database is on a server shared with other applications, so access is limited to this one database.
- Every later change builds on the rules set here.
