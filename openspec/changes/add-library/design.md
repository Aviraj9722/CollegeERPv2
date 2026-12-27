# Design

## Context

This module is new and was not in v1.2. A librarian is a Staff user with the Library module.

## Goals / Non-Goals

**Goals:**

- Issue or return a book with two scans: the ID card and the book.
- Work equally for a school with 500 books and a college with 50,000.

**Non-Goals:**

- E-books, purchase orders and links to other libraries.

## Decisions

### 1. Titles and copies are separate

A title holds author and publisher details. Each physical copy has its own accession number and status, because copies are what people borrow and lose.

### 2. Rules by kind of borrower

Limits, loan days and fines are set for each level or for staff, since a primary class and postgraduate students need different rules.

### 3. The library does not take money

A student's fine becomes an extra charge on their fee account, and the accountant issues the receipt. Staff fines are recorded and marked as paid or waived.

### 4. Ordinary scanners work

USB barcode scanners type like a keyboard, so no special driver is needed.

## Data Model

| Table | Key columns |
| --- | --- |
| library_titles | title, author, publisher, isbn, subject, language, shelf |
| library_copies | title_id, accession_no, price, purchase_date, status |
| library_rules | borrower kind or level_id, max_books, loan_days, renewals, fine_per_day, max_fine |
| library_loans | copy_id, student_id or staff_profile_id, issued_at, due_at, returned_at, renewals |
| library_reservations | title_id, borrower, created_at, status |
| library_fines | loan_id, kind, amount, charge_id, status |

## Risks / Trade-offs

- [One copy issued to two people] → The database allows only one open loan for each copy.
- [Entering an existing catalogue takes long] → Import titles and copies from a spreadsheet with a check before saving.
