# academic-structure Specification

## Purpose

Describes the years, terms, programmes, class levels, sections and subjects of any type of school or college in one common form.

## Requirements

### Requirement: Academic years and terms
Institution administrators SHALL be able to create academic years with start and end dates, and divide them into terms by an annual, semester, trimester or custom pattern.

#### Scenario: Different patterns together
- **WHEN** the BA programme uses semesters and the Class 11 programme uses an annual pattern
- **THEN** both run in the same academic year

#### Scenario: Overlapping years
- **WHEN** an administrator creates a year whose dates overlap an existing one
- **THEN** the system refuses and shows the overlap

### Requirement: Current academic year
The system SHALL mark one academic year as current, and SHALL let users switch to another year for viewing.

#### Scenario: Viewing a past year
- **WHEN** a user switches to last year
- **THEN** lists and reports show last year's data and the chosen year is clearly displayed

### Requirement: Closed academic year
The system SHALL refuse changes to records of a closed academic year until an administrator reopens it with a reason.

#### Scenario: Edit in a closed year
- **WHEN** a staff user edits a record of a closed year
- **THEN** the system refuses and says that the year is closed

### Requirement: Programmes, levels and sections
Institution administrators SHALL be able to define programmes, ordered levels within them, and sections for each level and academic year.

#### Scenario: School structure
- **WHEN** an administrator creates "Secondary" with Class 8, 9 and 10, each with sections A and B
- **THEN** students can be placed in any of the six sections

#### Scenario: College structure
- **WHEN** an administrator creates "BSc" with three year levels and no sections
- **THEN** students can be placed directly in a level

#### Scenario: Level in use
- **WHEN** an administrator tries to delete a level that has students
- **THEN** the system refuses and offers to make it inactive

### Requirement: Subjects and subject groups
Institution administrators SHALL be able to define subjects as theory, practical or both, and group them for a level with compulsory subjects and a minimum and maximum number of optional ones.

#### Scenario: Optional subjects
- **WHEN** a group has 3 compulsory subjects and requires 1 optional subject from 4
- **THEN** a student cannot be saved with none or two of the optional ones

### Requirement: Copy structure to a new year
Institution administrators SHALL be able to copy sections and subject groups from one academic year to the next.

#### Scenario: New year prepared
- **WHEN** an administrator copies 2026-27 to 2027-28
- **THEN** the new year has the same sections and groups
- **AND** changes there do not affect 2026-27
