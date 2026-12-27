# Spec Delta

## ADDED Requirements

### Requirement: Student sign-in
Staff with the Students module SHALL be able to switch on sign-in for one student or a class. Students SHALL sign in with the institution code, enrolment number and password.

#### Scenario: Class switched on
- **WHEN** staff switch on sign-in for a section
- **THEN** each student gets a random temporary password
- **AND** staff can print one slip for each student

#### Scenario: Temporary password too old
- **WHEN** a student first signs in 15 days after the slip was printed
- **THEN** sign-in is refused and staff can issue a new password

#### Scenario: Student has left
- **WHEN** a leaving certificate has been issued
- **THEN** the student can no longer sign in

#### Scenario: Forgotten password
- **WHEN** staff reset a student's password
- **THEN** a new temporary password is issued and the old one stops working
