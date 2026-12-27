# Spec Delta

## Purpose

Lends books to students and staff, follows due dates, and handles overdue, lost and reserved books.

## ADDED Requirements

### Requirement: Issue books
Staff SHALL be able to issue an available copy to an active student or staff member within the limits of the library rules.

#### Scenario: Book issued
- **WHEN** staff scan a student's card and a book
- **THEN** the loan is saved with a due date from the rules

#### Scenario: Limit reached
- **WHEN** the limit is 2 and the student holds 2 books
- **THEN** the system refuses and shows the books held

#### Scenario: Student has left
- **WHEN** staff try to issue to a student who has left
- **THEN** the system refuses

#### Scenario: Due date on a holiday
- **WHEN** the due date falls on a holiday
- **THEN** the next working day is used

### Requirement: Return and renew
Staff SHALL be able to return a book by scanning it, and renew a loan as many times as the rules allow unless someone has reserved the title.

#### Scenario: Returned on time
- **WHEN** staff scan a returned book
- **THEN** the loan is closed and the copy is available

#### Scenario: Reserved title
- **WHEN** staff renew a loan for a title reserved by another borrower
- **THEN** the system refuses and shows the reservation

### Requirement: Reservations
Staff SHALL be able to reserve a title for a borrower when all copies are on loan, and the system SHALL keep the order of requests.

#### Scenario: Reserved book returned
- **WHEN** a copy of a reserved title comes back
- **THEN** the system tells staff who is first in line

### Requirement: Fines
The system SHALL calculate a fine for overdue or lost books by the library rules, and SHALL add a student's fine to their fee account.

#### Scenario: Overdue book
- **WHEN** a book is 5 days late and the fine is 1 a day
- **THEN** a fine of 5 appears on the student's fee account

#### Scenario: Fine waived
- **WHEN** an administrator waives the fine with a reason
- **THEN** the charge is removed and the reason is recorded

### Requirement: Library reports
The system SHALL provide lists of books issued, overdue books, stock and borrower history, with export to Excel and PDF.

#### Scenario: Overdue list
- **WHEN** staff open the overdue list for Class 9
- **THEN** each overdue book is shown with the student, due date and days late
