# student-enrolment Specification

## Purpose

Places students in a class for each academic year, allocates subjects, and moves them forward until they complete or leave.

## Requirements

### Requirement: Enrol a student
Staff SHALL be able to enrol an admitted student in a programme, level and optional section for an academic year.

#### Scenario: First enrolment
- **WHEN** a clerk enrols a new student
- **THEN** a permanent enrolment number is issued from the institution's series

#### Scenario: Same programme twice
- **WHEN** a clerk enrols a student again in the same programme and year
- **THEN** the system refuses it

#### Scenario: Section full
- **WHEN** a clerk chooses a section that has reached its capacity
- **THEN** the system warns and asks for confirmation

### Requirement: Roll numbers
The system SHALL assign roll numbers for a level and section by name, admission order or enrolment number, and SHALL let staff change them.

#### Scenario: Automatic roll numbers
- **WHEN** staff assign roll numbers by name for Class 9 A
- **THEN** numbers run from 1 in name order without duplicates

#### Scenario: Duplicate roll number
- **WHEN** staff enter a roll number already used in that section
- **THEN** the system refuses it

### Requirement: Allocate subjects
The system SHALL allocate compulsory subjects automatically and SHALL let staff choose optional subjects within the subject group's limits.

#### Scenario: Class allocation
- **WHEN** staff apply a subject group to a whole section
- **THEN** every student gets its compulsory subjects

#### Scenario: Too many optional subjects
- **WHEN** staff choose more optional subjects than the group allows
- **THEN** the system refuses and states the limit

### Requirement: Promote a class
Staff SHALL be able to promote a whole level or section to the next year after reviewing a preview, with a different outcome for individual students.

#### Scenario: Promotion with exceptions
- **WHEN** staff promote 40 students and mark 2 as repeating
- **THEN** 38 are enrolled in the next level and 2 in the same level
- **AND** last year's records are unchanged

#### Scenario: Final level
- **WHEN** staff promote students of a final level
- **THEN** they are marked as completed

#### Scenario: Promotion undone
- **WHEN** staff undo a batch before any attendance, result or fee exists for the new enrolments
- **THEN** the new enrolments are removed

### Requirement: Transfer and leaving
Staff SHALL be able to move a student to another section or level during the year, and record leaving with a date and reason.

#### Scenario: Section change
- **WHEN** staff move a student from A to B
- **THEN** the student appears in B from that date
- **AND** the history shows the change

#### Scenario: Student leaves
- **WHEN** staff record leaving
- **THEN** the student is no longer listed as active
- **AND** all earlier records remain

### Requirement: Academic history
The system SHALL show a student's enrolments for all years with level, section, roll number, subjects and outcome.

#### Scenario: Three-year history
- **WHEN** a user opens a third-year student
- **THEN** three yearly records are shown, newest first
