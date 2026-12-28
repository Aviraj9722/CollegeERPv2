# Design

## Context

v1.2 was built for one degree college with classes such as BA3 and BSc3. The new product must serve pre-primary to postgraduate institutions, including those that run several kinds under one name.

## Goals / Non-Goals

**Goals:**

- One structure that fits every type without separate code paths.
- A new institution can be ready to admit students in under an hour from a starting setup.

**Non-Goals:**

- Automatic timetable creation.
- Several campuses under one institution record. A trust with several schools creates one institution for each.

## Decisions

### 1. One neutral structure: programme, level, section, term

A school has a programme such as "Secondary" with levels Class 8 to 10 and sections A and B. A college has a programme such as "BA" with levels First to Third Year. Terms belong to the academic year, and a programme picks its term pattern. A separate model for schools and colleges was rejected because mixed institutions exist.

### 2. Type only selects a starting setup

Institution type fills in labels, levels, terms, grading and certificate choices once. After that everything is ordinary editable data, and no feature may check the type. This keeps the product open to types not yet thought of.

### 3. Labels for wording

A fixed set of label keys has default text for each type, and institutions can override them. Code and specs use the neutral names.

### 4. Number series

Each series has a pattern made of text, year, programme, level and a running number, with a chosen reset rule. Numbers are taken inside the same transaction as the record, so there are no duplicates. v1.2 appears to build enrolment numbers from year, class and roll number; that breaks when a roll number changes, so the running number is independent.

### 5. Close, do not delete

Setup records that are in use can be made inactive but not deleted.

## Data Model

| Table | Key columns |
| --- | --- |
| institution_labels | institution_id, key, text |
| academic_years | name, start_date, end_date, status |
| term_patterns, terms | pattern name; academic_year_id, name, order, dates |
| programmes | name, code, term_pattern_id, active |
| levels | programme_id, name, code, order, is_final |
| sections | academic_year_id, level_id, name, capacity |
| subjects | name, code, kind (theory, practical, both), active |
| subject_groups, subject_group_items | level_id, name, choose_min, choose_max; subject_id, compulsory |
| lookup_values | list, value, order, active |
| custom_fields | entity, label, kind, required, options, order |
| number_series | purpose, pattern, next_number, reset_rule |
| calendar_days | date, kind, description |

## Risks / Trade-offs

- [Too many settings confuse a small school] → Starting setups work without changes, and a checklist shows what is still needed.
- [Changing structure mid-year breaks records] → Records in use can be made inactive but not removed.
- [Two people save at once and get the same number] → Take numbers inside the transaction and enforce uniqueness in the database.
