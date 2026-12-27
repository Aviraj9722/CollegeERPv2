# Spec Delta

## Purpose

Issues official student certificates with serial numbers and a permanent record of exactly what was issued.

## ADDED Requirements

### Requirement: Issue a certificate
Staff with the Certificates module SHALL be able to issue a certificate to a student, after previewing and completing its editable fields.

#### Scenario: Bonafide issued
- **WHEN** staff issue a bonafide certificate
- **THEN** it gets the next serial number for its kind
- **AND** the filled-in content is stored and a PDF opens for printing

#### Scenario: Required details missing
- **WHEN** the student has no date of birth and the template needs it
- **THEN** the system refuses and names the missing detail

### Requirement: Permanent record
The system SHALL reproduce an issued certificate exactly as first issued, even after the student record or template changes.

#### Scenario: Reprint after a change
- **WHEN** the student's address and the template are changed, and staff reprint
- **THEN** the original content is printed

### Requirement: Duplicates and cancellation
The system SHALL mark every print after the first as "Duplicate", and SHALL let staff cancel a certificate with a reason without reusing its number.

#### Scenario: Second print
- **WHEN** staff print a certificate again
- **THEN** it carries the word "Duplicate"
- **AND** the print is recorded

#### Scenario: Cancelled certificate
- **WHEN** staff cancel a certificate
- **THEN** it stays in the register as cancelled
- **AND** its serial number is never used again

### Requirement: Leaving certificate
The system SHALL record the student as left when a leaving or transfer certificate is issued, using the leaving date and reason on it.

#### Scenario: Leaving certificate issued
- **WHEN** staff issue a leaving certificate
- **THEN** the student's active enrolment ends on the leaving date

#### Scenario: Issued twice
- **WHEN** staff try to issue a second leaving certificate for the same enrolment
- **THEN** the system refuses and offers a duplicate print

### Requirement: Certificate register
The system SHALL list issued certificates by kind, date range, student and status, with export to Excel and PDF.

#### Scenario: Register for a month
- **WHEN** staff choose leaving certificates for June
- **THEN** all issued and cancelled ones are listed in serial order
