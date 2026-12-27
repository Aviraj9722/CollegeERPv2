# Spec Delta

## Purpose

Records who teaches which class, subject and batch, so that teachers see only their own work.

## ADDED Requirements

### Requirement: Assign teachers
Institution administrators SHALL be able to assign staff to a level, section, subject and optional batch for an academic year, and name a class teacher.

#### Scenario: Subject teacher
- **WHEN** an administrator assigns a teacher to Physics for Class 11 A
- **THEN** the teacher sees that class and subject only

#### Scenario: Class teacher
- **WHEN** a teacher is the class teacher of Class 5 B
- **THEN** the teacher can mark daily attendance for that section

### Requirement: Practical batches
Staff SHALL be able to divide the students of a section and subject into named batches.

#### Scenario: Batches created
- **WHEN** staff divide 60 students into three batches
- **THEN** each student is in one batch for that subject

#### Scenario: Student in two batches
- **WHEN** staff add a student to a second batch of the same subject
- **THEN** the system refuses it
