# Tasks

## 1. Accounts and sign-in

- [ ] 1.1 Create the users, roles and module tables, and verify that a login name may repeat across institutions but not within one
- [ ] 1.2 Add a command that creates the first platform admin without a default password in code, and verify that it runs once and refuses a duplicate
- [ ] 1.3 Build both sign-in pages, sign-out and session expiry, and verify every `user-auth` sign-in and session scenario by test
- [ ] 1.4 Build forced change, password rules, reset and lockout, and verify each scenario by test

## 2. Institutions

- [ ] 2.1 Build create and edit institution with its first administrator, and verify that a failure part-way creates nothing
- [ ] 2.2 Build suspend, reactivate and module switches, and verify that a signed-in user is refused on the next request
- [ ] 2.3 Build the institution profile with logo, stamp and signature uploads, and verify file type and size limits by test

## 3. Users and access

- [ ] 3.1 Build the server-side access check for role and module, and verify by test that a direct address is refused for each role
- [ ] 3.2 Build add, edit, deactivate and reactivate users, and verify the last-administrator rule by test
- [ ] 3.3 Build the menu from allowed modules, and verify that each role sees only its own entries
- [ ] 3.4 Build own-profile editing, and verify that role changes in the request are refused

## 4. Staff

- [ ] 4.1 Build staff profiles and private documents, and verify that only administrators can open them
- [ ] 4.2 Write a short administrator guide for users and modules, and verify each step against the running application

## 5. Integration check

- [ ] 5.1 Create two institutions with one user of each role, and verify that no user can open anything of the other institution

## Workflow follow-up

- Archive this change before starting the next one, so its specs become the baseline.
