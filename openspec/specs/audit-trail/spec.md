# audit-trail Specification

## Purpose

Records who created, changed or removed important records, so that an institution can trace any correction or dispute.

## Requirements

### Requirement: Changes are recorded
The system SHALL record the user, time, action, record and changed fields for every create, update, deactivate, reverse and publish action.

#### Scenario: Record edited
- **WHEN** a staff user changes a student's date of birth
- **THEN** an audit entry shows the user, the time, and the old and new values

#### Scenario: Secret fields
- **WHEN** a user changes their password
- **THEN** an audit entry records the action without any password value

### Requirement: Audit entries cannot be altered
The system SHALL NOT offer any way to edit or delete audit entries.

#### Scenario: Administrator views history
- **WHEN** an institution administrator opens the history of a record
- **THEN** entries are shown read-only, newest first

#### Scenario: Another institution's history
- **WHEN** an administrator of institution A requests history belonging to institution B
- **THEN** the system responds that it was not found
