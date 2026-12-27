# Design

## Context

The form follows the v1.2 screens: personal details, address, legal and social reservation, guardian details, past education, photo and signature. Fields that do not fit an institution can be hidden, and extra ones can be added.

## Goals / Non-Goals

**Goals:**

- A clerk can complete an admission without leaving the form.
- Sensitive details are seen only by people who need them.

**Non-Goals:**

- Online applications by the public, entrance tests and merit-based seat allotment.
- Placing the student in a class, which comes in `add-enrolment-and-promotion`.

## Decisions

### 1. Person details are separate from yearly class details

The student record holds facts about the person. The class, roll number and subjects belong to a yearly enrolment. v1.2 also keeps an academic history by year.

### 2. Several guardians

Schools often need mother, father and another guardian, while colleges may need one. Each guardian has a relation, and one is the main contact.

### 3. Social reservation as a list

The v1.2 tick boxes, such as ex-serviceman's ward, become an editable list. Institutions in other states can use their own.

### 4. Identity numbers are encrypted

Aadhaar and similar numbers are optional, stored encrypted, and shown with only the last four digits. A keyed hash allows duplicate checks without revealing the number.

### 5. Warn about duplicates, do not block

Twins and shared names are real, so a match on name and date of birth, identity number or mobile is a warning the clerk can accept.

## Data Model

| Table | Key columns |
| --- | --- |
| students | name parts, regional_name, date_of_birth, gender, photo, signature, category, religion, caste, identity_no (encrypted), status |
| student_addresses | student_id, kind, lines, village_city, taluka, district, state, pin_code |
| student_guardians | student_id, name, relation, occupation, income, mobile, is_primary |
| student_reservations | student_id, reservation_value |
| past_education | student_id, exam, board_university, institution, passing_month_year, seat_no, marks, out_of, percentage, grade |
| student_documents | student_id, type, file, uploaded_by, verified_by |
| student_custom_values | student_id, custom_field_id, value |

## Risks / Trade-offs

- [The form is long] → Sections save separately as a draft, and unused fields can be hidden.
- [Sensitive data is exposed] → Encryption, masking, private files and audit of full-number views.
- [Large uploads fill storage] → Size limits, and photos are resized on upload.
