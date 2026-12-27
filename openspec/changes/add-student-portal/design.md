# Design

## Context

The owner asked for students to see attendance, books issued, fee details, subject allocations, results and progress graphs. All six sources exist by this point in the build order. A trial with one institution follows this change.

## Goals / Non-Goals

**Goals:**

- A student finds any of these on a phone within two taps of signing in.
- A student can never reach another student's data.

**Non-Goals:**

- Separate parent accounts, online fee payment, messages and assignment submission.
- Changes to records by students, except their own password.

## Decisions

### 1. Staff switch on student sign-in

Self-registration would need identity checks by email or SMS. Staff already know the students, and can print sign-in slips for a class.

### 2. Enrolment number as login name

It is permanent, unique in the institution, and printed on the ID card. Because it is easily known, the temporary password is random and never based on the date of birth.

### 3. The student comes from the session

Student pages take no student ID from the address or form. The record is found from the signed-in user, which removes a common way to reach other people's data.

### 4. Optional for each level

A primary school may not want young children to sign in, so access can be switched on by level.

### 5. Only published results

Pages read stored published results, never working marks.

## Data Model

| Table | Key columns |
| --- | --- |
| users | student_id (added, unique) |
| portal_settings | institution_id, level_id, enabled, visible_pages |

## Risks / Trade-offs

- [Printed sign-in slips are seen by others] → The temporary password works once, must be changed, and expires after 14 days.
- [Many students open results at the same time] → Load test publishing day with 1,000 students at once.
- [Young children's data is shown on shared phones] → Short sessions, no identity numbers on any page, and access by level.
