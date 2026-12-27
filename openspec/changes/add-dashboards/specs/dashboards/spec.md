# Spec Delta

## Purpose

Shows each kind of user the figures and pending work that matter to them, using the same numbers as the reports.

## ADDED Requirements

### Requirement: Institution dashboard
The system SHALL show institution administrators admission counts and fee collection by programme, level and academic year, with charts and a comparison with the previous year.

#### Scenario: Principal opens the dashboard
- **WHEN** an administrator opens it for 2026-27
- **THEN** admissions and fees collected by level are shown beside 2025-26

#### Scenario: Figure opened
- **WHEN** an administrator selects the fee figure for Class 10
- **THEN** the matching report opens with the same total

#### Scenario: New institution
- **WHEN** there is no data yet
- **THEN** the dashboard shows the setup checklist instead of empty charts

### Requirement: Attendance and result cards
The system SHALL show today's attendance, the number of students below the minimum, and the latest published pass percentage when those modules are on.

#### Scenario: Attendance module off
- **WHEN** the Attendance module is off
- **THEN** no attendance card is shown

#### Scenario: Marking not finished
- **WHEN** 3 of 12 sections have not marked attendance today
- **THEN** the card shows 9 of 12 marked

### Requirement: Home page by role
The system SHALL show accountants today's collection and overdue fees, and SHALL show staff the pending work of their own modules.

#### Scenario: Teacher signs in
- **WHEN** a teacher has one unmarked class today
- **THEN** the home page lists it with a link to mark it

#### Scenario: Staff and finance figures
- **WHEN** a staff user without the accountant role opens the home page
- **THEN** no finance figure is shown

### Requirement: Platform dashboard
The system SHALL show the platform admin the number of institutions by status, and each one's active students, users and last activity, as counts only.

#### Scenario: Platform admin opens the dashboard
- **WHEN** the platform admin opens it
- **THEN** counts for each institution are shown
- **AND** no student name or money amount appears
