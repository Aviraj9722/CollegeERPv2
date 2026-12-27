# Spec Delta

## Purpose

Keeps institutions in touch with former students, using details already in the ERP and respecting their wishes about contact.

## ADDED Requirements

### Requirement: Alumni from students
The system SHALL create an alumni record when a student completes a final level, and SHALL let staff create one for a student who left earlier.

#### Scenario: Final class completed
- **WHEN** a promotion marks 60 students as completed
- **THEN** 60 alumni records are created with programme and passing year

#### Scenario: Module switched on later
- **WHEN** the Alumni module is switched on after students have completed
- **THEN** staff can create records for them in one step without duplicates

### Requirement: Alumni from before the ERP
Staff with the Alumni module SHALL be able to add alumni who have no student record, and the system SHALL warn about likely duplicates.

#### Scenario: Older alumnus
- **WHEN** staff add a person who passed in 1998
- **THEN** the record is saved without a student link

#### Scenario: Likely duplicate
- **WHEN** staff enter a name and passing year that exist
- **THEN** the system shows the match before saving

### Requirement: Contact, study and work
Staff SHALL be able to keep contact details, further study and work history, and record whether the person agrees to be contacted.

#### Scenario: Work added
- **WHEN** staff add a new job
- **THEN** earlier entries remain in the history

#### Scenario: No permission
- **WHEN** a person has not agreed to be contacted
- **THEN** they are left out of contact lists and exports

### Requirement: Events
Staff SHALL be able to create events, invite alumni by year or programme, and record who attended.

#### Scenario: Batch reunion
- **WHEN** staff invite the 2015 batch
- **THEN** alumni of 2015 who agreed to contact are listed as invited

### Requirement: Donations
The system SHALL record an alumni donation as a receipt voucher that an accountant finalizes.

#### Scenario: Donation received
- **WHEN** staff record a donation of 10,000 and an accountant finalizes it
- **THEN** a receipt is issued
- **AND** the amount appears in the ledger and on the alumni record

#### Scenario: Not yet finalized
- **WHEN** the accountant has not finalized it
- **THEN** it does not appear in the books or in donation totals

### Requirement: Alumni reports
The system SHALL provide lists by passing year, programme, city and occupation, and donation totals, with export to Excel and PDF.

#### Scenario: Higher study report
- **WHEN** staff list the 2024 batch by further study
- **THEN** alumni with a study entry are listed with institution and course
