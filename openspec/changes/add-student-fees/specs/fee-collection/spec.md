# Spec Delta

## Purpose

Receives student fees at the counter, issues receipts, and keeps each student's dues and the ledger in agreement.

## ADDED Requirements

### Requirement: Fee receipt
Accountants SHALL be able to receive full or part payment from a student in any payment mode and print a numbered receipt.

#### Scenario: Part payment
- **WHEN** a student owes 10,000 and pays 6,000
- **THEN** the receipt shows 6,000 and the balance of 4,000
- **AND** the ledger shows 6,000 received

#### Scenario: Payment split
- **WHEN** an accountant changes how the payment is divided between heads
- **THEN** the receipt and ledger follow that split

#### Scenario: Pressed twice
- **WHEN** the accountant presses save twice
- **THEN** only one receipt is created

### Requirement: Advance payments
The system SHALL hold any payment above the dues as an advance and SHALL let the accountant use it for later charges.

#### Scenario: Extra money
- **WHEN** a student owes 1,000 and pays 1,500
- **THEN** 500 is held as an advance and shown on the student's account

### Requirement: Reversal and refund
Accountants SHALL be able to reverse a receipt with a reason, and refund money through a payment voucher.

#### Scenario: Cheque bounced
- **WHEN** an accountant reverses the receipt of a bounced cheque
- **THEN** the student's dues return
- **AND** the ledger entry is reversed

#### Scenario: Refund above the amount paid
- **WHEN** an accountant enters a refund larger than the student paid
- **THEN** the system refuses

### Requirement: Student fee account
The system SHALL show each student's charges, concessions, receipts, refunds, advances and balance in date order.

#### Scenario: Statement
- **WHEN** an accountant opens a student's fee account
- **THEN** the balance equals charges less concessions and receipts, plus refunds
- **AND** a negative balance is shown as an advance

### Requirement: Fee reports
The system SHALL provide a daily fee register, a class-wise fee summary and an outstanding dues list, with export to Excel and PDF.

#### Scenario: Daily register agrees with the books
- **WHEN** an accountant compares one day's register with the day's fee vouchers
- **THEN** both totals are equal

#### Scenario: Outstanding dues
- **WHEN** an accountant lists dues for Class 10 on a date
- **THEN** each student with an unpaid due charge is listed with the amount
