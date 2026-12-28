# user-access Specification

## Purpose

Decides which people in an institution may open which modules, and lets the institution manage those people itself.

## Requirements

### Requirement: Manage users
Institution administrators SHALL be able to add, edit, deactivate and reactivate users of their own institution.

#### Scenario: User added
- **WHEN** an administrator adds a staff user with a login name and modules
- **THEN** the user can sign in and sees only those modules

#### Scenario: Login name in use
- **WHEN** an administrator enters a login name already used in the institution
- **THEN** the system refuses it

#### Scenario: User deactivated
- **WHEN** an administrator deactivates a user
- **THEN** the user's next request is refused
- **AND** records made by that user still show the user's name

### Requirement: Office roles
The system SHALL provide the roles institution administrator, accountant and staff, and SHALL let one user hold more than one role.

#### Scenario: Combined role
- **WHEN** a user holds both accountant and staff roles
- **THEN** the user can open finance and the staff modules ticked for them

#### Scenario: Accountant edits a student
- **WHEN** a user with only the accountant role tries to edit a student record
- **THEN** the system refuses

### Requirement: Optional modules
The system SHALL treat Students, Attendance, Results, Certificates, Library, Labs and Alumni as optional modules. Fees and accounting SHALL depend on the accountant or administrator role instead.

#### Scenario: Choosing modules for a user
- **WHEN** an administrator edits a staff user
- **THEN** only modules that are on for the institution can be ticked

#### Scenario: Staff user opens fees
- **WHEN** a user with only the staff role opens a fees address
- **THEN** the system refuses access

### Requirement: Administrators open all institution modules
The system SHALL let institution administrators open every module that is on for their institution, without ticking it for them.

#### Scenario: Module switched on
- **WHEN** the platform admin switches the Library module on for an institution
- **THEN** its administrators can open Library at once
- **AND** its other users cannot until it is ticked for them

### Requirement: Module access on the server
The system SHALL check role, ticked modules and institution modules on the server for every request.

#### Scenario: Hidden page opened by address
- **WHEN** a staff user without the Library module opens a library address directly
- **THEN** the system refuses access

### Requirement: Keep one administrator
The system SHALL refuse to deactivate or demote the last active administrator of an institution.

#### Scenario: Last administrator
- **WHEN** the only active administrator tries to deactivate their own account
- **THEN** the system refuses and explains why

### Requirement: Staff profiles and documents
Institution administrators SHALL be able to keep a profile and documents for each staff member, with or without a login.

#### Scenario: Resume uploaded
- **WHEN** an administrator uploads a resume to a staff profile
- **THEN** administrators can view it
- **AND** other staff users cannot

#### Scenario: Staff member without login
- **WHEN** an administrator saves a profile without creating a login
- **THEN** the staff member can still be chosen as a teacher

### Requirement: Own profile
Users SHALL be able to edit their own contact details and password, but not their own role or modules.

#### Scenario: User edits own contact number
- **WHEN** a staff user saves a new contact number
- **THEN** it is updated

#### Scenario: User tries to add a role
- **WHEN** a staff user sends a request that adds the accountant role to themselves
- **THEN** the system refuses
