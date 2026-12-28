# institution-management Specification

## Purpose

Lets the platform admin create and control the schools and colleges that use the ERP, and lets each institution keep its own profile.

## Requirements

### Requirement: Create an institution
The platform admin SHALL be able to create an institution with a unique code, name, type and first administrator login in one step.

#### Scenario: Institution created
- **WHEN** the platform admin submits a valid code, name, type and administrator login
- **THEN** the institution is active
- **AND** the administrator can sign in with the temporary password

#### Scenario: Code already used
- **WHEN** the platform admin enters a code that another institution has
- **THEN** the system refuses and names the code as taken
- **AND** nothing is created

### Requirement: Activate and suspend an institution
The platform admin SHALL be able to suspend and reactivate an institution without losing its data.

#### Scenario: Institution suspended
- **WHEN** the platform admin suspends an institution while its users are signed in
- **THEN** their next request is refused with a message that the institution is suspended

#### Scenario: Institution reactivated
- **WHEN** the platform admin reactivates it
- **THEN** its users can sign in and find all their data unchanged

### Requirement: Choose institution modules
The platform admin SHALL be able to switch each optional module on or off for each institution.

#### Scenario: Module off
- **WHEN** the Labs module is off for a primary school
- **THEN** no user of that school sees or can open Labs

#### Scenario: New institution
- **WHEN** an institution has just been created
- **THEN** all its optional modules are off

#### Scenario: Module not built yet
- **WHEN** a module in the list is not available in the application yet
- **THEN** it cannot be switched on

#### Scenario: Module switched off after use
- **WHEN** a module holding data is switched off and later on again
- **THEN** its earlier data is still there

### Requirement: Edit the institution profile
The institution administrator SHALL be able to edit the institution's name, address, contact details, affiliation details, logo, stamp and signature image.

#### Scenario: Profile used on printouts
- **WHEN** the administrator uploads a new logo
- **THEN** documents printed after that show the new logo

#### Scenario: Unsupported image
- **WHEN** the administrator uploads a file that is not an allowed image type
- **THEN** the system refuses it and lists the allowed types

### Requirement: Platform admin sees no personal records
The system SHALL limit the platform admin to institution details and counts, and MUST NOT show student or finance records of an institution.

#### Scenario: Platform admin opens a student address
- **WHEN** the platform admin requests a student record
- **THEN** the system refuses access
