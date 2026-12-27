# Spec Delta

## Purpose

Plans which practical batch uses which lab and when, without clashes.

## ADDED Requirements

### Requirement: Plan lab sessions
Staff with the Labs module SHALL be able to plan weekly or single sessions for a batch with a lab, subject, teacher and time.

#### Scenario: Lab already taken
- **WHEN** staff plan a session in a lab that is taken at that time
- **THEN** the system refuses and shows the clash

#### Scenario: Teacher or batch already taken
- **WHEN** the teacher or batch has another lab session at that time
- **THEN** the system refuses and shows the clash

#### Scenario: Batch larger than the lab
- **WHEN** a batch of 45 is planned in a lab for 40
- **THEN** the system warns and asks for confirmation

### Requirement: Record what was done
Assigned teachers SHALL be able to mark a session as held or cancelled, with a short note on the practical.

#### Scenario: Session held
- **WHEN** a teacher marks a session as held
- **THEN** it counts in the lab usage report

#### Scenario: Holiday
- **WHEN** a weekly session falls on a holiday
- **THEN** it is not listed as pending
