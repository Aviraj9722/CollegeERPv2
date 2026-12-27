# student-admission Specification

## Purpose

Captures the complete details of a student joining any school or college, and helps the office find and correct them.

## Requirements

### Requirement: Admission form
Staff with the Students module SHALL be able to record a student's personal, address, reservation, guardian and past education details, with a photo and signature.

#### Scenario: Young school student
- **WHEN** a clerk admits a primary school student with mother and father as guardians and no past education
- **THEN** the admission is saved

#### Scenario: College student
- **WHEN** a clerk admits a college student with 10th and 12th results
- **THEN** percentages are calculated from marks and maximum marks

#### Scenario: Name in regional language
- **WHEN** a clerk enters the name in Marathi script
- **THEN** it is saved and displayed correctly

### Requirement: Drafts
The system SHALL let staff save an incomplete admission as a draft, and SHALL check all required fields only on submission.

#### Scenario: Draft saved
- **WHEN** a clerk saves a form with only a name
- **THEN** it is kept as a draft and marked incomplete

#### Scenario: Submission with missing field
- **WHEN** a clerk submits without a required field
- **THEN** the system keeps the entered data and marks the missing field

### Requirement: Duplicate warning
The system SHALL warn staff when a new student appears to match an existing student of the same institution.

#### Scenario: Likely duplicate
- **WHEN** a clerk enters the same name and date of birth as an existing student
- **THEN** the system shows the match with a link
- **AND** the clerk may continue after confirming

#### Scenario: Match in another institution
- **WHEN** the same person exists in another institution
- **THEN** no warning is shown and nothing is revealed

### Requirement: Copy earlier details
Staff SHALL be able to start an admission by copying personal, address and guardian details from an earlier student of the same institution.

#### Scenario: Former student returns
- **WHEN** a clerk copies from an earlier record by enrolment number or name
- **THEN** the details are filled in and can be edited
- **AND** the earlier record is unchanged

### Requirement: Masked identity numbers
The system SHALL store identity numbers encrypted and SHALL show only the last four digits unless an administrator asks to see the full number.

#### Scenario: Clerk views a student
- **WHEN** a staff user opens the student
- **THEN** the Aadhaar number shows only its last four digits

#### Scenario: Administrator reveals the number
- **WHEN** an administrator chooses to view it
- **THEN** the full number is shown
- **AND** the audit trail records the view

### Requirement: Search and filter
Users with access to student records SHALL be able to search by name, enrolment number or mobile, and filter by academic year, programme, level, section, category, gender and status.

#### Scenario: Search by part of a name
- **WHEN** a user searches for "pat"
- **THEN** students whose name contains "pat" are listed in pages

#### Scenario: Accountant search
- **WHEN** an accountant searches for a student
- **THEN** the result shows identification and contact details but not caste, religion or income

### Requirement: Cancel an admission
Staff SHALL be able to cancel an admission with a reason, and the system MUST NOT delete a submitted student record.

#### Scenario: Admission cancelled
- **WHEN** a clerk cancels an admission
- **THEN** the student's status is cancelled
- **AND** the record remains searchable by status
