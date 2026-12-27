# Spec Delta

## Purpose

Lets each institution keep its own wording and layout for certificates and ID cards.

## ADDED Requirements

### Requirement: Edit templates
Institution administrators SHALL be able to create, copy, edit and deactivate templates using formatted text and merge fields, and preview them with a real student.

#### Scenario: Wording changed
- **WHEN** an administrator edits the bonafide template and previews it
- **THEN** the preview shows the new wording with the chosen student's details

#### Scenario: Unknown field
- **WHEN** an administrator saves a template with a field that does not exist
- **THEN** the system refuses and names the field

### Requirement: Template kinds
The system SHALL supply starting templates for bonafide, transference, leaving or transfer, and character certificates, and SHALL let administrators add their own kinds.

#### Scenario: New kind
- **WHEN** an administrator adds a "Fee certificate" kind with a template
- **THEN** staff can issue it like any other certificate

### Requirement: Templates in any language
The system SHALL support certificate text in any Unicode script, and more than one language version of the same certificate.

#### Scenario: Marathi bonafide
- **WHEN** staff issue the Marathi version
- **THEN** the printed text and student's regional name appear correctly
