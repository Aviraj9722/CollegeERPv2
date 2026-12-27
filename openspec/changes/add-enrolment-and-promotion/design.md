# Design

## Context

Admission holds the person. This change adds the yearly record. v1.2 shows a similar academic history with year, form number, class, subjects, roll number and result.

## Goals / Non-Goals

**Goals:**

- One enrolment record that every later module refers to.
- Year-end promotion for a class in a few minutes.

**Non-Goals:**

- Calculating results, which comes in `add-exams-and-results`.
- Seat allotment by category quota.

## Decisions

### 1. Two numbers with different lives

The enrolment number is issued once from the number series and never changes. The roll number belongs to one enrolment and can be reassigned.

### 2. One active enrolment for each programme and year

A student may take a second programme at the same time, such as a certificate course, but cannot be enrolled twice in the same programme and year.

### 3. Promotion shows a preview first

The office sees the proposed outcome for each student, changes exceptions, and then confirms. The whole batch is saved or nothing is.

### 4. Outcome is separate from results

The office chooses promote, repeat, promote with pending subjects, complete or leave. Results can suggest the outcome later, but the decision stays with the office.

### 5. Shared report engine

Reports use one definition of columns and filters, which produces the screen, Excel and PDF versions. Later modules reuse it.

## Data Model

| Table | Key columns |
| --- | --- |
| students | enrolment_no (added), leaving_date, leaving_reason |
| enrolments | student_id, academic_year_id, programme_id, level_id, section_id, roll_no, form_no, university_no, admission_date, status, outcome |
| enrolment_subjects | enrolment_id, subject_id, is_optional |
| promotion_batches | from and to year, level, made_by, made_at |

## Risks / Trade-offs

- [A wrong promotion affects a whole class] → Preview, and undo while no later records depend on the batch.
- [Reports expose caste and religion] → These reports need the Students module and each export is audited.
