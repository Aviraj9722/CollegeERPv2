# Spec Delta

## Purpose

Lets students see their own attendance, books, fees, subjects, results and progress on any phone or computer.

## ADDED Requirements

### Requirement: Own record only
The system SHALL show a student only the records linked to their own sign-in, and SHALL NOT let a student change any record except their password.

#### Scenario: Address changed
- **WHEN** a student edits an address or request to name another student
- **THEN** the system shows only their own data or responds that the page was not found

#### Scenario: Office page opened
- **WHEN** a student opens an office page address
- **THEN** the system refuses access

### Requirement: Attendance page
The system SHALL show the student's attendance percentage overall, by month, and by subject where marked by subject, and SHALL warn when it is below the minimum.

#### Scenario: Below the minimum
- **WHEN** a student has 70 percent and the minimum is 75
- **THEN** the page shows a clear warning with both figures

#### Scenario: Daily attendance
- **WHEN** the student's level uses daily marking
- **THEN** the page shows days present and absent for each month

### Requirement: Books page
The system SHALL show books held, due dates, unpaid fines and past loans when the Library module is on.

#### Scenario: Overdue book
- **WHEN** a student holds an overdue book
- **THEN** it is listed first and marked as overdue with the fine so far

### Requirement: Fees page
The system SHALL show charges, concessions, payments, balance and next due date, and SHALL let the student download their receipts.

#### Scenario: Balance matches the office
- **WHEN** a student and an accountant open the same fee account
- **THEN** both see the same balance

#### Scenario: Receipt downloaded
- **WHEN** a student downloads a receipt
- **THEN** it matches the printed receipt and is marked as a duplicate

### Requirement: Subjects page
The system SHALL show the subjects allocated for the year, whether compulsory or optional, and the teacher's name when assigned.

#### Scenario: Current subjects
- **WHEN** a student opens Subjects
- **THEN** the subjects of the current enrolment are shown

### Requirement: Results page
The system SHALL show published results only, with marks or grades as the grading scheme defines, and SHALL let the student download the marksheet.

#### Scenario: Not yet published
- **WHEN** an exam is locked but not published
- **THEN** the student sees no marks and no hint of the result

#### Scenario: Corrected result
- **WHEN** a published result is corrected
- **THEN** the student sees the latest version

### Requirement: Progress graphs
The system SHALL show graphs of results by exam and by year, and of attendance by month, with the same figures as a table.

#### Scenario: Two exams published
- **WHEN** a student has results for two exams
- **THEN** the graph shows both in order, overall and by subject

#### Scenario: Descriptive grades
- **WHEN** the student's scheme has no marks
- **THEN** progress is shown as grades over time, not as percentages

#### Scenario: First exam
- **WHEN** only one result exists
- **THEN** the page shows the result with a note that a trend needs two exams

### Requirement: Choose what students see
Institution administrators SHALL be able to switch the student pages on or off by level, and hide any single page.

#### Scenario: Primary level switched off
- **WHEN** student sign-in is off for Class 1 to 4
- **THEN** students of those levels cannot sign in

#### Scenario: Fees page hidden
- **WHEN** an administrator hides the fees page
- **THEN** students do not see it and its address is refused
