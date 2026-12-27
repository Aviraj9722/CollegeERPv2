# Spec Delta

## ADDED Requirements

### Requirement: Merit list
The system SHALL provide a merit list for an exam or final result by level or section, using published results only.

#### Scenario: Equal marks
- **WHEN** two students have the same percentage
- **THEN** both get the same rank
- **AND** the next rank is skipped

#### Scenario: Failed student
- **WHEN** a student failed the exam
- **THEN** the student is not ranked
