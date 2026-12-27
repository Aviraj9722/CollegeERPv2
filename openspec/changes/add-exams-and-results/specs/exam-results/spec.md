# Spec Delta

## Purpose

Manages exams, marks and results from entry by teachers to publishing, correction and printing.

## ADDED Requirements

### Requirement: Set up exams
Staff with the Results module SHALL be able to create an exam for a level and term with subjects, components, maximum marks and weight.

#### Scenario: Exam with components
- **WHEN** staff create a final exam with Physics theory of 70 and practical of 30
- **THEN** the subject total is 100

#### Scenario: Weights not complete
- **WHEN** the weights of the exams used for a final result add up to 90 percent
- **THEN** the system refuses to calculate the final result and shows the total

### Requirement: Enter marks
Assigned teachers SHALL be able to enter marks, absent or exempt for their own subjects and batches until the exam is locked.

#### Scenario: Marks above the maximum
- **WHEN** a teacher enters 75 where the maximum is 70
- **THEN** the system refuses that entry and keeps the others

#### Scenario: Unassigned subject
- **WHEN** a teacher opens a subject not assigned to them
- **THEN** the system refuses access

### Requirement: Calculate results
The system SHALL calculate totals, percentage, grade or grade point, and pass or fail by the programme's grading scheme.

#### Scenario: Absent student
- **WHEN** a student is absent in one component
- **THEN** it counts as failed and is shown as absent, not as zero marks

#### Scenario: Exempt student
- **WHEN** a student is exempt from one subject
- **THEN** that subject is left out of the total and the maximum

### Requirement: Lock and publish
Institution administrators SHALL be able to lock an exam when marks are complete, and then publish it. Unpublished results SHALL be visible only to staff working on them.

#### Scenario: Marks missing
- **WHEN** an administrator locks an exam with 4 marks missing
- **THEN** the system lists the missing entries and refuses

#### Scenario: Entry after locking
- **WHEN** a teacher tries to change a mark after locking
- **THEN** the system refuses

#### Scenario: Published result
- **WHEN** an administrator publishes an exam
- **THEN** the results appear in each student's academic record

### Requirement: Correct a published result
Institution administrators SHALL be able to correct a published result with a reason, and the system SHALL keep the earlier version.

#### Scenario: Re-evaluation
- **WHEN** an administrator raises a mark after re-evaluation
- **THEN** a new version is published
- **AND** the earlier version and reason remain in the history

### Requirement: Board and university results
Staff SHALL be able to record a result given by an outside body with total, maximum, grade and outcome.

#### Scenario: University result
- **WHEN** staff enter a university result
- **THEN** it appears in the academic record marked with the name of the university

### Requirement: Result reports
The system SHALL provide marksheets, a class result sheet, and subject-wise pass percentages, for printing and export.

#### Scenario: Marksheets for a class
- **WHEN** staff print marksheets for a section
- **THEN** one PDF has a marksheet for each student in roll number order
