# student-reports Specification

## Purpose

Gives the office ready-made student lists and counts that can be filtered, printed and exported.

## Requirements

### Requirement: Standard student reports
The system SHALL provide student lists by class and roll number, by subject, by category, caste and religion, by reservation, and by gender, each for a chosen academic year.

#### Scenario: Category report
- **WHEN** staff run the category report for one level
- **THEN** it lists students by category with a total for each and a grand total

#### Scenario: Subject report
- **WHEN** staff run the subject report for an optional subject
- **THEN** only students allocated that subject appear

### Requirement: Export and print
The system SHALL export every student report to Excel and PDF with the institution's name, chosen filters and date.

#### Scenario: Excel export
- **WHEN** staff export a filtered report
- **THEN** the file has the same rows and totals as the screen
- **AND** numbers with leading zeros keep them

#### Scenario: Regional names in PDF
- **WHEN** a report contains names in Marathi script
- **THEN** the PDF shows them correctly

### Requirement: Sensitive columns
The system SHALL show category, caste, religion and reservation reports only to administrators and staff with the Students module, and SHALL audit each export.

#### Scenario: Accountant opens the caste report
- **WHEN** an accountant without the Students module opens it
- **THEN** the system refuses
