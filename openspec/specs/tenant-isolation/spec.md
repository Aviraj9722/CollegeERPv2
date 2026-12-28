# tenant-isolation Specification

## Purpose

Keeps the data of every school and college separate while all of them share one application and one database.

## Requirements

### Requirement: Institution-scoped records
The system SHALL store the owning institution on every institution-owned record, and SHALL limit every read and write to the institution of the signed-in user.

#### Scenario: List shows own records only
- **WHEN** a user of institution A opens any list
- **THEN** only records of institution A appear

#### Scenario: Direct link to another institution's record
- **WHEN** a user of institution A opens the address of a record owned by institution B
- **THEN** the system responds that the record was not found
- **AND** the response reveals nothing about the record

#### Scenario: Tampered institution value
- **WHEN** a request from a user of institution A carries the ID of institution B
- **THEN** the system ignores that value and uses institution A

### Requirement: Isolated files
The system SHALL serve uploaded files only to signed-in users who may view the record that the file belongs to.

#### Scenario: Shared file link
- **WHEN** a person who is not signed in opens a link to a student photo
- **THEN** the system refuses to serve the file

#### Scenario: File from another institution
- **WHEN** a user of institution A opens a file link belonging to institution B
- **THEN** the system responds that the file was not found

### Requirement: Institution-specific uniqueness
The system SHALL apply uniqueness rules for codes and numbers within one institution, not across all institutions.

#### Scenario: Same class name in two institutions
- **WHEN** institutions A and B each create a class named "Class 10"
- **THEN** both are saved
