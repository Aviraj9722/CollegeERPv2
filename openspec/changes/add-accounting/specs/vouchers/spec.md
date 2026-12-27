# Spec Delta

## Purpose

Records every movement of money as a balanced, numbered entry that can be corrected but never erased.

## ADDED Requirements

### Requirement: Receipts and payments
Accountants SHALL be able to record receipts from and payments to a person or supplier by cash, cheque, demand draft, bank transfer or UPI, against one or more accounts.

#### Scenario: Supplier payment
- **WHEN** an accountant pays a supplier 5,000 by cheque against Repairs
- **THEN** the bank account is credited and Repairs is debited 5,000
- **AND** a payment voucher can be printed with the amount in words

#### Scenario: Cheque without number
- **WHEN** an accountant chooses cheque and leaves the number empty
- **THEN** the system refuses

### Requirement: General vouchers
Accountants SHALL be able to record transfers between accounts with several debit and credit lines.

#### Scenario: Unbalanced voucher
- **WHEN** debits total 1,000 and credits total 900
- **THEN** the system refuses to finalize and shows the difference

### Requirement: Draft and finalize
The system SHALL allow edits to a draft voucher, and SHALL issue the voucher number and stop edits when it is finalized.

#### Scenario: Edit after finalizing
- **WHEN** an accountant tries to change a finalized voucher
- **THEN** the system refuses and offers a reversal

### Requirement: Reverse a voucher
Accountants SHALL be able to reverse a finalized voucher with a reason, which creates a linked opposite entry.

#### Scenario: Voucher reversed
- **WHEN** an accountant reverses a voucher
- **THEN** both entries appear in the books and link to each other
- **AND** the net effect is zero

#### Scenario: Reversed twice
- **WHEN** an accountant tries to reverse it again
- **THEN** the system refuses
