# Tasks

## 1. Settle the stack

- [ ] 1.1 **[stack]** Review TradingInvozy, agree the language, framework, database access and hosting with the owner, and verify that `openspec/config.yaml` states each choice
- [ ] 1.2 **[stack]** Create the application skeleton with lint, build and test commands, and verify that all three pass on a clean checkout
- [ ] 1.3 Write `README.md` with setup steps, and verify that a clean checkout runs by following them

## 2. Configuration and database

- [ ] 2.1 Load secrets from server settings, add a `.env.example` with names only, and verify by test that a missing setting stops startup with its name
- [ ] 2.2 **[stack]** Create a database login limited to `CollegeERPv2`, and verify that it cannot read any other database on the server
- [ ] 2.3 **[stack]** Set up versioned migrations and a separate test database, and verify that migrate and rollback both succeed on the test database
- [ ] 2.4 Add a secret scan to the merge checks, and verify that a commit with a dummy key is rejected

## 3. Institution isolation

- [ ] 3.1 Create the `institutions` table and the shared base for institution-owned records, and verify that a record without an institution is rejected
- [ ] 3.2 Apply the institution filter centrally from the session, and verify by test that list, open, update and delete all refuse another institution's record
- [ ] 3.3 Add a reusable cross-institution test helper with a short usage note, and verify that it fails when the filter is switched off
- [ ] 3.4 Build private file storage with permission checks, and verify by test that signed-out and other-institution requests are refused

## 4. Audit and errors

- [ ] 4.1 Create the audit trail with a masked-field list, and verify by test that edits are recorded and secrets are not
- [ ] 4.2 Add plain error pages with reference numbers, and verify by test that no technical details reach the browser

## 5. Integration check

- [ ] 5.1 Run the application against the empty `CollegeERPv2` database, and verify that it starts and shows a health page

## Workflow follow-up

- Archive this change before starting the next one, so its specs become the baseline.
