# Design

## Context

The repository is empty. The owner has created a database named `CollegeERPv2` on an existing server, understood to be the one TradingInvozy uses. The stack is not decided; the recommendation is to match TradingInvozy once its code has been reviewed.

## Goals / Non-Goals

**Goals:**

- One enforced path for institution-scoped data access.
- A project that builds, tests and runs locally from documented commands.

**Non-Goals:**

- Login screens and institution management, which come in `add-institutions-and-users`.
- A separate database per institution.

## Decisions

### 1. One shared database with an institution ID on every row

All institution-owned tables carry a required `institution_id`. A database per institution isolates more strongly, but makes migrations, backups and small-school costs harder. Shared tables suit many small institutions.

### 2. Isolation is applied centrally

The data layer adds the institution filter from the signed-in session, so feature code cannot forget it. The filter never comes from a value sent by the browser. Where the chosen database supports row-level security, add it as a second barrier.

### 3. Records of another institution look missing

Requests for another institution's record return "not found", not "forbidden", so nobody can learn that the record exists.

### 4. Audit entries are append-only

The audit trail stores actor, institution, action, record, time and changed fields. Passwords and full identity numbers are never written to it.

### 5. Stack-neutral design

Tasks marked **[stack]** depend on the technology chosen in task 1.1. All other tasks describe behaviour that holds for any stack.

## Data Model

| Table | Key columns |
| --- | --- |
| institutions | id, code, name, status (extended in the next change) |
| audit_entries | id, institution_id (null for platform actions), actor_id, action, entity, entity_id, changes, created_at |

## Risks / Trade-offs

- [A query bypasses the institution filter] → Central filter, plus an automated cross-institution test for every new entity.
- [A migration touches another application's database on the shared server] → Use a database login that has rights on `CollegeERPv2` only.
- [The repository is public] → Secrets stay in server settings, and a secret scan runs before each merge.

## Migration Plan

Apply the first migration to an empty database. Rollback is dropping the new tables, since no data exists yet.
