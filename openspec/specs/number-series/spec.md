# number-series Specification

## Purpose

Issues enrolment, receipt, certificate and other numbers in each institution's own format, without duplicates.

## Requirements

### Requirement: Own number formats
Institution administrators SHALL be able to set a pattern, starting number and reset rule for each kind of number, and see a sample before saving.

#### Scenario: Pattern sample
- **WHEN** an administrator enters year, programme code and a 4-digit running number
- **THEN** the page shows a sample such as 2026BA0001

#### Scenario: Pattern without running number
- **WHEN** an administrator saves a pattern that has no running number
- **THEN** the system refuses it

### Requirement: Unique and permanent numbers
The system SHALL issue each number only once within its institution and kind, and MUST NOT change or reuse an issued number.

#### Scenario: Two saves at the same moment
- **WHEN** two users save new receipts at the same moment
- **THEN** each receipt gets a different number

#### Scenario: Format changed later
- **WHEN** an administrator changes the pattern
- **THEN** earlier numbers stay as issued
- **AND** only new records use the new pattern

### Requirement: Reset rule
The system SHALL restart the running number each academic year, each financial year or never, as chosen.

#### Scenario: Yearly reset
- **WHEN** the receipt series resets each financial year and a new financial year starts
- **THEN** the next receipt is number 1 in the new year's pattern
