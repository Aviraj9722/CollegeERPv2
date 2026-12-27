# Spec Delta

## Purpose

Organises an institution's money under balance sheet heads and ledger accounts that it can shape itself.

## ADDED Requirements

### Requirement: Heads and accounts
Accountants SHALL be able to create and edit account heads under assets, liabilities, income or expenses, and ledger accounts under those heads.

#### Scenario: Account created
- **WHEN** an accountant adds "Laboratory Fee" under an income head
- **THEN** it can be chosen in receipts

#### Scenario: Account in use
- **WHEN** an accountant tries to delete an account that has entries
- **THEN** the system refuses and offers to make it inactive

### Requirement: Starting accounts
The system SHALL give each new institution an editable starting set of heads and accounts that includes cash, bank, student advances and common fee income.

#### Scenario: New institution
- **WHEN** an accountant opens accounts for the first time
- **THEN** the starting set is there and can be edited

### Requirement: Financial years and opening balances
The system SHALL keep accounts by financial year, and SHALL accept opening balances that total equal debits and credits.

#### Scenario: Opening balances do not match
- **WHEN** debits exceed credits by 500
- **THEN** the system refuses to finalize and shows the difference

#### Scenario: New financial year
- **WHEN** the next year is opened
- **THEN** closing balances of assets and liabilities become its opening balances

#### Scenario: Closed year
- **WHEN** an accountant posts to a closed financial year
- **THEN** the system refuses
