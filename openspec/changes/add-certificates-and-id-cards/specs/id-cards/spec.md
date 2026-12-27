# Spec Delta

## Purpose

Prints identity cards for students, singly or for a whole class, in the institution's own design.

## ADDED Requirements

### Requirement: Print ID cards
Staff SHALL be able to print ID cards for one student, a section or a level, with photo, signature, institution details, stamp and principal's signature.

#### Scenario: Whole section
- **WHEN** staff print cards for Class 9 A
- **THEN** one PDF contains a card for every active student in roll number order

#### Scenario: Photo missing
- **WHEN** two students have no photo
- **THEN** the system lists them before printing
- **AND** staff may print the rest

### Requirement: Scannable code
Each ID card SHALL carry a barcode or QR code that identifies the student by enrolment number.

#### Scenario: Card scanned
- **WHEN** a card is scanned with a standard scanner
- **THEN** it returns the enrolment number and no other personal details

### Requirement: Card design
Institution administrators SHALL be able to choose portrait or landscape, colours and which fields appear on the card.

#### Scenario: Blood group hidden
- **WHEN** an administrator removes blood group from the design
- **THEN** new cards do not show it
