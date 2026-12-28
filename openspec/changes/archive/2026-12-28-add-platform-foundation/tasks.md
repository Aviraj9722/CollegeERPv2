# Tasks

## 1. Stack and project

- [x] 1.1 Agree the language, framework and database access, and verify that `CLAUDE.md` states each choice
- [x] 1.2 Choose the hosting with the owner, and verify that `README.md` states where the application, its settings and its uploaded files will live
- [x] 1.3 Create the application skeleton with build and test commands, and verify that both pass
- [x] 1.4 Write `README.md` with setup steps, and verify that the application runs by following them

## 2. Configuration and database

- [x] 2.1 Read the database connection from settings outside the repository, and stop startup with the name of a missing setting
- [x] 2.2 Create a database login limited to `CollegeERPv2` and use it instead of `sa`, and verify that it cannot read any other database on the server
- [x] 2.3 Set up versioned migrations, and verify that the first one is applied to `CollegeERPv2`
- [x] 2.4 Verify by test that a missing database setting stops startup and that the message names it without any secret value
- [x] 2.5 Add a script that applies and undoes all migrations on a separate SQL Server test database, and verify that both directions succeed and that it refuses to run on `CollegeERPv2`
- [x] 2.6 Add a secret scan to the merge checks, and verify that a commit with a dummy key is rejected

## 3. Institution isolation

- [x] 3.1 Create the `Institutions` table, and take the institution of the signed-in user from the session only
- [x] 3.2 Add the shared interface for institution-owned records with the central filter and save check in `AppDbContext`, and verify by test that list, open, update and delete all refuse another institution's record and that a record without an institution is rejected
- [x] 3.3 Add a reusable cross-institution test helper with a short usage note in `CLAUDE.md`, and verify that it fails when the filter is switched off
- [x] 3.4 Build private file storage with permission checks, and verify by test that signed-out and other-institution requests are refused

## 4. Audit and errors

- [x] 4.1 Create the audit trail with a masked-field list, record the existing institution, user and password actions, and verify by test that edits are recorded and secrets are not
- [x] 4.2 Build the read-only history page in English, Hindi and Marathi, newest first, and verify by test that another institution's history is not found
- [x] 4.3 Add plain error pages with reference numbers
- [x] 4.4 Verify by test, with development error details switched off, that an unexpected failure shows a reference number and no technical details, and that the log entry has the same reference

## 5. Integration check

- [x] 5.1 Run the application on `CollegeERPv2` with the limited login, and verify that it starts, that sign-in works and that an edit appears in the history

## Workflow follow-up

- Archive this change before starting `add-institutions-and-users`, so its specs become the baseline.
