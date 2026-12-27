# Design

## Context

v1.2 calculates percentage and grade automatically and has a merit report. It does not show how marks are entered by subject.

## Goals / Non-Goals

**Goals:**

- Rules are data that an administrator can change, not code.
- No unpublished result can be seen outside the staff who work on it.

**Non-Goals:**

- Question papers, online exams, seating plans and direct links to board or university systems.
- Automatic grace marks. Staff can adjust a mark with a reason.

## Decisions

### 1. A grading scheme for each programme and year

The scheme defines the method, bands, rounding and pass rules. Fixing it for the year stops a later change from altering old results.

### 2. Exam, subject, component

Each exam has subjects, and each subject has components with maximum and minimum marks. The final result combines exams by weight, such as 20 percent for the first term and 80 percent for the final.

### 3. Stages: draft, submitted, locked, published

Teachers enter and submit, an administrator locks, and then publishes. Publishing stores a copy of the calculated result, so later rule changes cannot alter it.

### 4. Absent and exempt are not zero

They are separate states. Absent fails the component, and exempt leaves it out of the total.

### 5. External results are recorded, not recalculated

Board and university results are entered as totals and grades, as printed by the issuing body.

## Data Model

| Table | Key columns |
| --- | --- |
| grading_schemes, grade_bands | method, rounding, pass rules; from, to, grade, point |
| exams | academic_year_id, term_id, level_id, name, weight, stage |
| exam_components | exam_id, subject_id, name, max_marks, min_marks, credits |
| marks | component_id, enrolment_id, marks, grade, state (scored, absent, exempt), remark |
| results | exam_id or final, enrolment_id, totals, percentage, grade, grade_point, outcome, version, published_at |
| external_results | enrolment_id, body, exam, seat_no, total, out_of, grade, outcome |

## Risks / Trade-offs

- [Rounding differs from the institution's own sheets] → Rounding is a scheme setting, and each scheme has a worked example that is tested.
- [Marks change after publishing] → Correction needs a reason and makes a new version; the old one is kept.

## Open Questions

- Report card layouts required by particular boards. The standard layout works until an institution asks for its own.
