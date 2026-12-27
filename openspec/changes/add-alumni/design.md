# Design

## Context

This module is new and was not in v1.2. Staff with the Alumni module keep the records. Older alumni who were never in the ERP must also be added.

## Goals / Non-Goals

**Goals:**

- No retyping for students who are already in the ERP.
- Respect for people who do not want to be contacted.

**Non-Goals:**

- Alumni sign-in, bulk email or SMS, and online donations.

## Decisions

### 1. A linked record, not a copy of everything

The alumni record links to the student and holds only what changes later, such as contact details and work. Academic facts are read from the student record.

### 2. Records without a link

Alumni from before the ERP can be added with year and programme as text.

### 3. Donations are vouchers

A donation is saved as a receipt voucher, so the books stay complete. Only accountants can finalize it.

### 4. Contact permission

Each record says whether the person agreed to be contacted. Contact lists leave out everyone who has not agreed.

## Data Model

| Table | Key columns |
| --- | --- |
| alumni | student_id (optional), name, programme, passing_year, mobile, email, city, may_contact |
| alumni_careers | alumni_id, kind (study, work), organisation, role, from_year, to_year |
| alumni_events, alumni_event_guests | name, date, place; alumni_id, status |
| alumni_donations | alumni_id, purpose, voucher_id |

## Risks / Trade-offs

- [Contact details become old] → Show the date of the last update, and list records older than two years.
- [The same person is added twice] → Warn on a match by name with passing year, or by mobile.
