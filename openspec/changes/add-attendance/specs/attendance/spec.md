# Spec Delta

## Purpose

Records student attendance by day, session or lecture, and shows who is falling short.

## ADDED Requirements

### Requirement: Attendance mode
Institution administrators SHALL be able to choose daily, two sessions a day, or by-period attendance for each level.

#### Scenario: Mixed institution
- **WHEN** Class 5 uses daily and Class 11 uses by-period marking
- **THEN** each teacher sees the right form for the class

### Requirement: Mark attendance
Assigned teachers SHALL be able to mark each student present, absent, late or on leave, with all students first shown as present.

#### Scenario: Class marked
- **WHEN** a teacher marks 3 students absent and saves
- **THEN** the session shows the rest as present

#### Scenario: Class not assigned
- **WHEN** a teacher opens a class not assigned to them
- **THEN** the system refuses access

#### Scenario: Same session twice
- **WHEN** two users save the same class, subject, date and period
- **THEN** only one session exists
- **AND** the second user is shown the saved one

#### Scenario: Holiday
- **WHEN** a teacher opens a date marked as a holiday
- **THEN** the system says so and does not accept marking

### Requirement: Correct attendance
The system SHALL let teachers correct attendance for a set number of days, and administrators after that, always with a reason.

#### Scenario: Late correction by a teacher
- **WHEN** the limit is 3 days and a teacher edits a 5-day-old session
- **THEN** the system refuses and refers them to an administrator

#### Scenario: Correction by an administrator
- **WHEN** an administrator changes absent to present with a reason
- **THEN** the change and reason are in the audit trail

### Requirement: Leave
Staff SHALL be able to record approved leave for a date range, and the system SHALL show it when attendance is marked.

#### Scenario: Student on leave
- **WHEN** leave is approved for Monday and Tuesday
- **THEN** the student is shown as on leave in sessions on both days

### Requirement: Percentage and shortage
The system SHALL calculate attendance percentage overall, and by subject where marked by subject, and SHALL list students below the minimum set for the level.

#### Scenario: Joined mid-year
- **WHEN** a student joined in August
- **THEN** sessions before the joining date are not counted

#### Scenario: Below the minimum
- **WHEN** the minimum is 75 percent and a student has 70 percent
- **THEN** the student appears in the shortage list

### Requirement: Attendance reports
The system SHALL provide a monthly register, a subject-wise percentage report and a shortage list, with export to Excel and PDF.

#### Scenario: Monthly register
- **WHEN** staff open June for Class 8 A
- **THEN** each student has a row with a mark for each working day and a total
- **AND** holidays are marked
