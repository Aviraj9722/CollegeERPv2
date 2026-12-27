# Spec Delta

## ADDED Requirements

### Requirement: Unreturned books shown before leaving
The system SHALL show unreturned library books when staff start a leaving or transfer certificate, and SHALL ask for a reason to continue.

#### Scenario: Books not returned
- **WHEN** staff start a leaving certificate for a student who holds 2 books
- **THEN** both are listed
- **AND** staff can continue only after entering a reason

#### Scenario: Library module off
- **WHEN** the institution does not use the Library module
- **THEN** no library check is made
