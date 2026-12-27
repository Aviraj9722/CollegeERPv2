# Design

## Context

v1.2 has balance sheet heads, ledger accounts, receipt, payment, general voucher and opening balance entries, and delete buttons on heads and accounts. Its receipt screen shows a single "Debit" type for the whole entry.

## Goals / Non-Goals

**Goals:**

- Books that always balance.
- Screens that an accountant used to v1.2 will recognise.

**Non-Goals:**

- Payroll, tax returns, purchase orders and automatic bank reconciliation.

## Decisions

### 1. Every voucher has balanced lines

A voucher has two or more lines whose debits equal credits. The receipt and payment screens create the lines, so accountants do not need to think about sides.

### 2. Income is recorded when money is received

This matches v1.2, where a receipt credits the fee head. Fees due are tracked for each student outside the ledger. Accrual accounting can be added later without changing vouchers.

### 3. Reverse, never delete

A finalized voucher is corrected with a linked opposite entry, which keeps the audit history complete.

### 4. The financial year is separate from the academic year

In India it runs from April to March, while academic years often start in June. The start month is an institution setting.

### 5. Exact amounts

Amounts are stored as exact decimals with two places, never as floating-point numbers.

## Data Model

| Table | Key columns |
| --- | --- |
| financial_years | name, start_date, end_date, status |
| account_heads | name, side (asset, liability, income, expense), parent_id |
| ledger_accounts | head_id, name, short_name, kind (cash, bank, other), active |
| vouchers | financial_year_id, type, number, date, party, narration, status, reverses_id, source |
| voucher_lines | voucher_id, ledger_account_id, debit, credit |
| voucher_payment_details | voucher_id, mode, reference_no, bank, instrument_date |

## Risks / Trade-offs

- [Accountants expect to edit saved entries] → Drafts can be edited, and "reverse and copy" makes a correction in two steps.
- [Fee and ledger totals drift apart] → Both are saved in one transaction, and a daily check compares them.
