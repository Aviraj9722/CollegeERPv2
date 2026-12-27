# Design

## Context

v1.2 has no attendance. Staff users with the Attendance module act as teachers, and must see only their own classes.

## Goals / Non-Goals

**Goals:**

- A teacher can mark a class of 60 on a phone in under a minute.
- The same data gives a daily register for schools and a subject percentage for colleges.

**Non-Goals:**

- Biometric devices, SMS alerts, staff attendance and automatic timetables.

## Decisions

### 1. Mode is set for each level

Each level uses daily, two sessions a day, or by-period marking. One institution can therefore run daily marking for Class 5 and by-period marking for Class 11.

### 2. Sessions and exceptions

A session is one marking event for a class, subject or batch. All students start as present and the teacher marks the exceptions, which is fastest for large classes.

### 3. Batches belong here

Practical batches are named groups of students within a section and subject. The labs module reuses them.

### 4. Percentages are calculated, not stored

Percentage is present sessions divided by sessions held while the student was enrolled. Late counts as present by default, and approved leave is counted as the institution chooses.

## Data Model

| Table | Key columns |
| --- | --- |
| teaching_assignments | staff_profile_id, academic_year_id, level_id, section_id, subject_id, batch_id, is_class_teacher |
| student_batches, student_batch_members | section_id, subject_id, name; enrolment_id |
| attendance_sessions | date, period or half, level_id, section_id, subject_id, batch_id, marked_by, locked_at |
| attendance_entries | session_id, enrolment_id, status, remark |
| student_leaves | enrolment_id, from_date, to_date, reason, approved_by |
| attendance_rules | level_id, mode, minimum_percent, edit_days, leave_counts_as |

## Risks / Trade-offs

- [The entries table grows quickly] → Index by enrolment and session, and test reports with a full year of data.
- [Poor connection in class] → A failed save keeps the marks on screen and can be repeated without making a second session.
