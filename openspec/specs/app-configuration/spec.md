# app-configuration Specification

## Purpose

Defines how the application receives its connection details and secrets, and how it behaves when they are missing.

## Requirements

### Requirement: Secrets come from server settings
The system SHALL read database credentials and signing keys from server settings, and MUST NOT contain them in source files.

#### Scenario: Missing database setting
- **WHEN** the application starts without its database setting
- **THEN** it stops with a message naming the missing setting
- **AND** the message contains no secret value

### Requirement: Safe error messages
The system SHALL show users a plain error message with a reference number, and SHALL keep technical details in server logs only.

#### Scenario: Unexpected failure
- **WHEN** an unexpected error occurs while saving
- **THEN** the user sees a plain message and a reference number
- **AND** the log entry with that reference holds the technical details
