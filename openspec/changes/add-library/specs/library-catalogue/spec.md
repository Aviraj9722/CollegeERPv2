# Spec Delta

## Purpose

Keeps the list of titles and physical copies that a school or college library owns.

## ADDED Requirements

### Requirement: Titles and copies
Staff with the Library module SHALL be able to add titles, and one or more copies with unique accession numbers.

#### Scenario: Five copies
- **WHEN** staff add a title with 5 copies
- **THEN** five accession numbers are created and all copies are available

#### Scenario: Accession number used
- **WHEN** staff enter an accession number that exists
- **THEN** the system refuses it

### Requirement: Search the catalogue
The system SHALL search by title, author, subject, ISBN or accession number, and show how many copies are available.

#### Scenario: All copies on loan
- **WHEN** a title has 2 copies and both are issued
- **THEN** the result shows 0 of 2 available and the earliest due date

### Requirement: Import a catalogue
Staff SHALL be able to import titles and copies from a spreadsheet after a check that lists every problem row.

#### Scenario: Problem rows
- **WHEN** 3 of 200 rows have no title
- **THEN** the system lists those rows and saves nothing until they are corrected or skipped

### Requirement: Stock check
Staff SHALL be able to mark copies as found during a stock check, and mark copies as lost, damaged or withdrawn with a reason.

#### Scenario: Stock check finished
- **WHEN** staff scan the shelves and finish
- **THEN** copies that were neither scanned nor on loan are listed as missing

#### Scenario: Withdrawn copy
- **WHEN** a copy is withdrawn
- **THEN** it cannot be issued
- **AND** its loan history remains
