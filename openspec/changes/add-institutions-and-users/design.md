# Design

## Context

The flow follows TradingInvozy: an admin creates organizations with a login password, and organization users manage their own profile and users. Here an organization is an institution. Confirmed office roles are platform admin, institution administrator, accountant and staff.

Sign-in, institutions, users and roles are built with ASP.NET Core Identity and covered by tests. Every request already checks that the user and the institution are active. Access is decided by role alone: there are no modules, images or staff profiles yet.

## Goals / Non-Goals

**Goals:**

- An institution can run its own user accounts from day one.
- Access is decided on the server from role and ticked modules.

**Non-Goals:**

- Student sign-in, which comes in `add-student-portal`.
- Self-registration of institutions, billing, and sign-in by SMS, email or social account.

## Decisions

### 1. Sign in with institution code, login name and password

Login names are unique within one institution, so two schools can both have a user called `office`. The institution code tells them apart and also suits student enrolment numbers later. This is built. Globally unique email logins were not chosen because many staff and students have no email.

### 2. Few roles, plus ticked modules

A teacher, librarian or lab assistant is a Staff user with only their modules ticked. Separate roles for each job would grow without end and differ between institutions.

Administrators can open every module their institution has, without ticking. Otherwise an administrator could lock the institution out of a module by mistake. Fees and accounting are not modules: they follow the accountant role.

### 3. Deactivate, never delete

Removing a user blocks sign-in and keeps the record, because receipts and certificates must still show who made them.

### 4. Password reset by an administrator

Administrators set a temporary password that must be changed. Email or SMS reset would need a paid service, so it is left for later.

### 5. Module switches at two levels

The platform admin decides which modules an institution has. The institution administrator decides which of those each user has.

The module list lives in code: Students, Attendance, Results, Certificates, Library, Labs and Alumni. Each has a mark that says whether it is built. Pages offer only built modules, so nobody can switch on something that does not exist. The change that builds a module sets its mark.

Every module starts switched off for an institution, and access is read from the database on each request, so a change applies at once.

### 6. A request limit next to the lockout

The lockout protects one account, but not against trying one common password on many accounts. ASP.NET Core's built-in rate limiter therefore allows 30 sign-in attempts a minute from one network address, on both sign-in pages. The number is this high because a whole school often shares one address.

## Data Model

| Table | Key columns |
| --- | --- |
| Institutions (exists) | Code, Name, Type, contact and affiliation details, IsActive; new: LogoFileId, StampFileId, SignatureFileId |
| AspNetUsers (exists) | InstitutionId (null for platform admin), LoginName, FullName, PasswordHash, MustChangePassword, IsActive |
| AspNetUserRoles (exists) | UserId, RoleId |
| InstitutionModules (new) | InstitutionId, Module, IsEnabled |
| UserModules (new) | InstitutionId, UserId, Module |
| StaffProfiles (new) | InstitutionId, UserId (optional), EmployeeNo, Name, Designation, contact details |
| StaffDocuments (new) | InstitutionId, StaffProfileId, Type, FileId |

The file columns point to `StoredFiles` from `add-platform-foundation`.

## Risks / Trade-offs

- [The only administrator is locked out] → The platform admin can reset that login, and the last active administrator cannot be deactivated.
- [Password guessing with a known institution code] → Lockout and generic error messages are built. The request limit is added here.
- [Old sessions stay open after access is removed] → User and institution status are already checked on every request. Module access will be too.
- [No module is built when this change is done, so the switches have nothing to show] → Tests use a module marked as built. The first module change makes the switches visible.
