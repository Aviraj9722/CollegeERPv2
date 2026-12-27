# Spec Delta

## Purpose

Defines what students of each class and category must pay, and when, for any billing pattern.

## ADDED Requirements

### Requirement: Define fee structures
Accountants SHALL be able to define fee items and amounts by academic year, programme, level and optional category or term, with one or more instalments and due dates.

#### Scenario: School with monthly fees
- **WHEN** an accountant defines 12 monthly instalments
- **THEN** each student has 12 charges with their own due dates

#### Scenario: College with semester fees
- **WHEN** an accountant defines separate fees for two terms
- **THEN** each term's charges are due in that term

#### Scenario: Category amount
- **WHEN** the reserved category has a lower tuition fee
- **THEN** students of that category are charged the lower amount

### Requirement: Apply fees to students
The system SHALL create charges for enrolled students from the matching fee structure after a preview, and SHALL NOT charge the same item twice.

#### Scenario: Applied twice
- **WHEN** an accountant applies the structure again after new admissions
- **THEN** only students without charges are charged

#### Scenario: No matching structure
- **WHEN** a student has no matching structure
- **THEN** the student is listed so that the accountant can act

### Requirement: Concessions
Accountants SHALL be able to give a concession as an amount or percentage with a reason, and administrators SHALL approve those above a limit set by the institution.

#### Scenario: Large concession
- **WHEN** the limit is 25 percent and an accountant enters 50 percent
- **THEN** it takes effect only after an administrator approves it

### Requirement: Extra charges and late fees
The system SHALL allow single charges to a student, and SHALL add late fees by the institution's rule when a due date and grace period have passed.

#### Scenario: Late fee
- **WHEN** the rule is 50 after 10 grace days and an instalment is 11 days late
- **THEN** a late fee of 50 is added once

#### Scenario: No rule
- **WHEN** the institution has no late fee rule
- **THEN** no late fee is added
