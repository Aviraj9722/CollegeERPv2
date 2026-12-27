# Design

## Context

Schools often charge monthly or quarterly, and colleges once a year or by semester. Government scholarships may pay part of a student's fee later.

## Goals / Non-Goals

**Goals:**

- Dues are correct for each student without manual calculation.
- A receipt takes under a minute at the counter.

**Non-Goals:**

- Online payment, automatic reminders by SMS, and hostel or transport fees as separate modules. These can still be charged as fee heads.

## Decisions

### 1. Structure creates charges

A fee structure is a template. Applying it to an enrolment creates that student's charges, so a later change to the structure does not silently alter existing dues.

### 2. A receipt is a voucher

Each fee receipt makes one balanced voucher in the same transaction: cash or bank is debited, and fee heads are credited. The fee module never writes to the books in any other way.

### 3. Oldest dues first

Payment is applied to the oldest charges first, and the accountant can change the split. Extra money is held in the student advances account.

### 4. Concessions reduce the charge

A concession is recorded against the charge with a reason and approver, and is not shown as a payment. A scholarship expected from outside stays due until it is received.

## Data Model

| Table | Key columns |
| --- | --- |
| fee_structures, fee_structure_items | academic_year_id, programme_id, level_id, category, term_id; ledger_account_id, amount |
| fee_instalments | fee_structure_id, name, due_date, share |
| student_fee_charges | enrolment_id, item, instalment, amount, due_date, source |
| fee_concessions | charge_id, amount, reason, approved_by |
| fee_receipts, fee_receipt_items | enrolment_id, voucher_id, number; charge_id, amount |
| late_fee_rules | grace_days, kind, amount, maximum |

## Risks / Trade-offs

- [Fee structure applied wrongly to a class] → Preview before applying, and undo while no payment exists.
- [A cheque bounces after a receipt] → Reversal restores the dues and can add a bank charge.
