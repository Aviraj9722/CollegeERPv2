# Spec Delta

## Purpose

Provides the books and statements that accountants, principals and auditors ask for.

## ADDED Requirements

### Requirement: Cash book and bank book
The system SHALL show the cash book and a bank book for each bank account for a date range, with opening balance, entries and closing balance.

#### Scenario: Cash book for a day
- **WHEN** an accountant opens the cash book for one day
- **THEN** the opening balance plus receipts less payments equals the closing balance

### Requirement: Ledger statement and trial balance
The system SHALL show a statement for any ledger account and a trial balance for any date.

#### Scenario: Trial balance
- **WHEN** an accountant opens the trial balance on any date
- **THEN** total debits equal total credits

### Requirement: Finance access and export
The system SHALL limit finance reports to accountants and institution administrators, with export to Excel and PDF.

#### Scenario: Staff opens the cash book
- **WHEN** a staff user without the accountant role opens it
- **THEN** the system refuses

#### Scenario: Export
- **WHEN** an accountant exports a bank book
- **THEN** the file has the same rows and balances as the screen
