# student-documents Specification

## Purpose

Keeps scanned certificates and other papers with the student record, private and easy to check.

## Requirements

### Requirement: Upload documents
Staff SHALL be able to upload PDF, JPG and PNG documents of up to 5 MB each under a document type.

#### Scenario: Allowed file
- **WHEN** a clerk uploads a 2 MB PDF as "Income certificate"
- **THEN** it is listed with type, date and uploader

#### Scenario: Disguised file
- **WHEN** a clerk uploads a program file renamed to .pdf
- **THEN** the system refuses it because its content is not a PDF

### Requirement: Required document checklist
Institution administrators SHALL be able to choose the required document types for each programme and category, and the system SHALL show what is missing.

#### Scenario: Missing caste certificate
- **WHEN** a student in a reserved category has no caste certificate, which is marked as required
- **THEN** the checklist shows it as missing
- **AND** the admission can still be submitted

### Requirement: Verify and replace documents
Staff SHALL be able to mark a document as verified, and replace it while keeping the earlier version in the history.

#### Scenario: Document replaced
- **WHEN** a clerk replaces a verified document
- **THEN** the new file is unverified
- **AND** the earlier file stays in the history
