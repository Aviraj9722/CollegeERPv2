# Spec Delta

## Purpose

Holds each institution's own rules for turning marks into percentages, grades, grade points and pass or fail.

## ADDED Requirements

### Requirement: Choose a grading method
Institution administrators SHALL be able to define schemes by percentage, grade bands, credit-based grade points, or descriptive grades without marks.

#### Scenario: Primary school
- **WHEN** a primary school uses descriptive grades
- **THEN** teachers choose a grade for each subject and no marks are asked for

#### Scenario: Credit-based college
- **WHEN** a programme uses credits and grade points
- **THEN** the system calculates the term average weighted by credits and the average over all terms

#### Scenario: Overlapping bands
- **WHEN** an administrator saves bands 60 to 75 and 70 to 80
- **THEN** the system refuses and shows the overlap

### Requirement: Pass rules
Institution administrators SHALL be able to set minimum marks for each component, subject and total, and the number of failed subjects allowed for promotion.

#### Scenario: Practical failed
- **WHEN** a student passes theory but is below the practical minimum
- **THEN** the subject is marked as failed

#### Scenario: Pending subjects allowed
- **WHEN** the rule allows 2 failed subjects and a student has 2
- **THEN** the suggested outcome is promotion with pending subjects

### Requirement: Scheme fixed after use
The system SHALL refuse changes to a grading scheme that has published results, and SHALL offer a copy for later years.

#### Scenario: Change after publishing
- **WHEN** an administrator edits a band used in published results
- **THEN** the system refuses and offers a copy
