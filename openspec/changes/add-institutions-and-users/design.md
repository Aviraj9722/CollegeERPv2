# Design

## Context

The flow follows TradingInvozy: an admin creates organizations with a login password, and organization users manage their own profile and users. Here an organization is an institution. Confirmed office roles are platform admin, institution administrator, accountant and staff.

## Goals / Non-Goals

**Goals:**

- An institution can run its own user accounts from day one.
- Access is decided on the server from role and ticked modules.

**Non-Goals:**

- Student sign-in, which comes in `add-student-portal`.
- Self-registration of institutions, billing, and sign-in by SMS, email or social account.

## Decisions

### 1. Sign in with institution code, login name and password

Login names are unique within one institution, so two schools can both have a user called `office`. The institution code tells them apart and also suits student enrolment numbers later. The code can be remembered on the device. Compare this with TradingInvozy's login during implementation; globally unique email logins were not chosen because many staff and students have no email.

### 2. Few roles, plus ticked modules

A teacher, librarian or lab assistant is a Staff user with only their modules ticked. Separate roles for each job would grow without end and differ between institutions.

### 3. Deactivate, never delete

Removing a user blocks sign-in and keeps the record, because receipts and certificates must still show who made them.

### 4. Password reset by an administrator

Administrators set a temporary password that must be changed. Email or SMS reset would need a paid service, so it is left for later.

### 5. Module switches at two levels

The platform admin decides which modules an institution has. The institution administrator decides which of those each user has.

## Data Model

| Table | Key columns |
| --- | --- |
| institutions | code, name, type, address, logo, stamp, signature, status |
| institution_modules | institution_id, module, enabled |
| users | institution_id (null for platform admin), login_name, password_hash, must_change_password, status |
| user_roles | user_id, role |
| user_modules | user_id, module |
| staff_profiles | institution_id, user_id (optional), employee_no, name, designation, contact |
| staff_documents | staff_profile_id, type, file |

## Risks / Trade-offs

- [The only administrator is locked out] → The platform admin can reset that login, and the last active administrator cannot be deactivated.
- [Password guessing with a known institution code] → Lockout, generic error messages and request limits.
- [Old sessions stay open after access is removed] → Check user and institution status on every request.
