# institution-configuration Specification

## Purpose

Lets each school or college adapt wording, lists, extra fields and calendar to its own practice without any change to the software.

## Requirements

### Requirement: Starting setup by type
The system SHALL offer starting setups for pre-primary and primary school, secondary school, junior college, degree college, and training institute, and an empty setup.

#### Scenario: Secondary school chosen
- **WHEN** an administrator applies the secondary school setup to a new institution
- **THEN** class levels, an annual term pattern, labels and common lists are created
- **AND** every item can be edited

#### Scenario: Setup already in use
- **WHEN** an administrator tries to apply a starting setup after students are admitted
- **THEN** the system refuses so existing records are not changed

### Requirement: Own wording
Institution administrators SHALL be able to change the displayed wording for programme, level, section, term, enrolment number, roll number and guardian.

#### Scenario: Label changed
- **WHEN** an administrator changes "Class" to "Standard"
- **THEN** menus, forms, reports and printouts of that institution say "Standard"
- **AND** other institutions are not affected

### Requirement: Editable lists
Institution administrators SHALL be able to add, reorder and deactivate values in lists such as category, religion, caste, blood group, payment mode and document type.

#### Scenario: Value in use
- **WHEN** an administrator deactivates a category used by existing students
- **THEN** it is not offered for new students
- **AND** existing students keep it

### Requirement: Extra admission fields
Institution administrators SHALL be able to add extra fields to the admission form as text, number, date, yes or no, or list, and mark built-in optional fields as required or hidden.

#### Scenario: Extra field added
- **WHEN** an administrator adds a required list field "School bus route"
- **THEN** the admission form shows it and will not submit without it

#### Scenario: Field hidden
- **WHEN** an administrator hides "Husband's name"
- **THEN** it no longer appears on the form
- **AND** values already saved are kept

### Requirement: Working days and holidays
Institution administrators SHALL be able to set weekly working days and a list of holidays for each academic year.

#### Scenario: Holiday added
- **WHEN** an administrator adds a holiday
- **THEN** that date is treated as a non-working day by attendance

### Requirement: Setup checklist
The system SHALL show the institution administrator which setup steps remain before students can be admitted.

#### Scenario: Missing academic year
- **WHEN** no academic year exists
- **THEN** the checklist names it with a link to the page
