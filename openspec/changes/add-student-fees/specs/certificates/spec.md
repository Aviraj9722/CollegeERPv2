# Spec Delta

## ADDED Requirements

### Requirement: Unpaid fees shown before leaving
The system SHALL show unpaid fees when staff start a leaving or transfer certificate, and SHALL ask for a reason to continue.

#### Scenario: Student with dues
- **WHEN** staff start a leaving certificate for a student who owes 2,000
- **THEN** the amount is shown
- **AND** staff can continue only after entering a reason, which is recorded

#### Scenario: Student without dues
- **WHEN** the student owes nothing
- **THEN** no warning is shown
