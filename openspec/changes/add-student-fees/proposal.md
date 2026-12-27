# Proposal

## Why

Students and offices need to know what is owed as well as what was paid. v1.2 records receipts, but its feature document shows no way to set what each class must pay.

## What Changes

- Fee structures by programme, level, category and term, with instalments.
- Automatic charges, concessions, scholarships and late fees.
- Fee receipts posted to the ledger, with refunds and reversals.
- Daily fee register, class-wise summary and outstanding dues.
- Warning about dues before a leaving certificate.

## Capabilities

### New Capabilities

- `fee-structures`: Defines what students of each class and category must pay, and when, for any billing pattern.
- `fee-collection`: Receives student fees at the counter, issues receipts, and keeps each student's dues and the ledger in agreement.

### Modified Capabilities

- `certificates`: Adds a check for unpaid fees before a leaving certificate is issued.

## Impact

- New fee tables, linked to enrolments and vouchers.
- Library fines and lab charges will use the extra charge feature.
