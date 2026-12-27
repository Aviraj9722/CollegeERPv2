# Tasks

## 1. Accounts and sign-in

- [x] 1.1 Create the user and role tables, and verify that a login name may repeat across institutions but not within one
- [x] 1.2 Add a command that creates the first platform admin without a default password in code
- [x] 1.3 Build both sign-in pages, sign-out and session expiry, and verify the `user-auth` sign-in and session scenarios by test
- [x] 1.4 Build forced change, password rules, reset and lockout, and verify each scenario by test
- [ ] 1.5 Verify by test that the platform admin command refuses to create a second one
- [ ] 1.6 Limit sign-in attempts from one address, with a message in all three languages, and verify both scenarios by test

## 2. Institutions

- [x] 2.1 Build create and edit institution with its first administrator
- [x] 2.2 Build suspend and reactivate, and verify that a signed-in user is refused on the next request
- [x] 2.3 Build the institution profile with name, address, contact and affiliation details
- [ ] 2.4 Verify by test that a failure part-way through creating an institution leaves neither the institution nor the user
- [ ] 2.5 Add logo, stamp and signature uploads to the profile, and verify allowed file types and size limits by test

## 3. Modules and access

- [x] 3.1 Check the role on the server, and verify by test that a direct address is refused for each role
- [x] 3.2 Build add, edit, deactivate and reactivate users, and verify the last-administrator rule by test
- [x] 3.3 Build own-profile editing, and verify that role changes in the request are refused
- [ ] 3.4 Add the module list and tables, and the module switches on the platform admin's institution page, and verify by test that a new institution has every module off, that a module that is not built cannot be switched on, and that switching off and on keeps the settings
- [ ] 3.5 Add module ticks to the user form, limited to the institution's modules, and verify by test that a tampered request cannot tick another module
- [ ] 3.6 Build the server-side module check, and verify by test a staff user with and without the tick, an administrator without a tick, and a module that is off for the institution
- [ ] 3.7 Build the menu from role and modules, and verify that each user sees only what they can open

## 4. Staff

- [ ] 4.1 Build staff profiles, with or without a login, and verify by test that another institution's profile is not found
- [ ] 4.2 Add private staff documents, and verify by test that only administrators can open them
- [ ] 4.3 Write a short administrator guide for users, modules and staff, and verify each step against the running application

## 5. Integration check

- [ ] 5.1 Create two institutions with one user of each role, and verify that no user can open anything of the other institution
- [ ] 5.2 Check the new pages in English, Hindi and Marathi at mobile and desktop widths, and verify that no untranslated text or broken layout remains

## Workflow follow-up

- Start this change after `add-platform-foundation` is archived.
- Archive this change before starting the next one, so its specs become the baseline.
