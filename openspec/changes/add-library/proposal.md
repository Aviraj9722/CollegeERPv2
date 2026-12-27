# Proposal

## Why

The library needs to know which books it owns, who has them and what is overdue. Students will also see their issued books after signing in, so the library has to come before the student pages.

## What Changes

- Book catalogue with separate copies and accession numbers.
- Issue, return, renew and reserve for students and staff.
- Fines collected through the fee counter.
- Stock check, lost and withdrawn books, and reports.
- Warning about unreturned books before a leaving certificate.

## Capabilities

### New Capabilities

- `library-catalogue`: Keeps the list of titles and physical copies that a school or college library owns.
- `library-circulation`: Lends books to students and staff, follows due dates, and handles overdue, lost and reserved books.

### Modified Capabilities

- `certificates`: Adds a check for unreturned library books before a leaving certificate is issued.

## Impact

- New library tables.
- Uses extra charges from `add-student-fees` and leaving checks in certificates.
