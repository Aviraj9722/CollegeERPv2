# Design

## Context

v1.2 has bonafide, transference and leaving certificates, and a portrait ID card with barcode, photo, blood group, stamp and signatures. Schools need other wording and more kinds, such as a character certificate.

## Goals / Non-Goals

**Goals:**

- An administrator can change certificate wording without a developer.
- An issued certificate can always be reproduced exactly.

**Non-Goals:**

- Digital signatures and sending certificates to DigiLocker.
- A free-form drag-and-drop page designer.

## Decisions

### 1. Templates with merge fields

A template is formatted text with fields such as student name, class and date of birth in words. Fields come from a fixed safe list, and templates cannot run code.

### 2. Store what was issued

Each issue saves the filled-in content, not only a link to the student, so a reprint years later matches the original.

### 3. Page output through one PDF service

Certificates, ID cards, receipts and reports share the PDF output from the report engine, including regional scripts.

### 4. Clearance is a warning

Later modules add checks for dues and library books to the leaving certificate. Staff can continue with a reason, because institutions differ in what they may withhold.

## Data Model

| Table | Key columns |
| --- | --- |
| document_templates | kind, name, language, page_size, body, version, active |
| certificates_issued | student_id, enrolment_id, template_id, version, serial_no, content, issued_by, issued_at, status, cancel_reason |
| certificate_prints | certificate_id, printed_by, printed_at, is_duplicate |

## Risks / Trade-offs

- [A template contains harmful content] → Allow only safe formatting and the fixed field list.
- [Wording differs from what a board or state requires] → Starting templates are examples, and each institution must check its own before use.

## Open Questions

- Exact starting wording for school leaving certificates in each state. This affects sample text only.
