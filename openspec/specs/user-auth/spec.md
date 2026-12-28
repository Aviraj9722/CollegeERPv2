# user-auth Specification

## Purpose

Controls how people sign in, how passwords are kept safe, and when a session ends.

## Requirements

### Requirement: Sign in
The system SHALL sign in institution users by institution code, login name and password, and platform admins through a separate sign-in page.

#### Scenario: Correct details
- **WHEN** an active user enters the correct code, login name and password
- **THEN** the user reaches their home page

#### Scenario: Wrong details
- **WHEN** any of the three values is wrong
- **THEN** the system shows one general message that does not say which value was wrong

#### Scenario: Deactivated user
- **WHEN** a deactivated user enters correct details
- **THEN** sign-in is refused

### Requirement: Temporary passwords must be changed
The system SHALL make a user with a temporary password choose a new one before doing anything else.

#### Scenario: First sign-in
- **WHEN** a user signs in with a temporary password and opens another page
- **THEN** the system returns them to the change-password page

### Requirement: Password rules
The system SHALL require at least 8 characters, SHALL reject the login name as a password, and SHALL store passwords only as salted hashes.

#### Scenario: Short password
- **WHEN** a user enters a password of 6 characters
- **THEN** the system refuses and states the rule

### Requirement: Lockout after repeated failures
The system SHALL block sign-in for an account for 15 minutes after 5 failed attempts in a row.

#### Scenario: Account locked
- **WHEN** a sixth attempt is made within 15 minutes, with the correct password
- **THEN** sign-in is refused with the general message

#### Scenario: Lock expires
- **WHEN** 15 minutes pass and the correct password is entered
- **THEN** sign-in succeeds

### Requirement: Limit repeated sign-in requests
The system SHALL accept at most 30 sign-in attempts a minute from one network address, counted across both sign-in pages.

#### Scenario: Many accounts tried from one address
- **WHEN** a 31st attempt arrives from the same address within a minute, for any account
- **THEN** it is refused with a message to wait and try again
- **AND** the password is not checked

#### Scenario: Another address
- **WHEN** a person at a different address signs in at that moment
- **THEN** sign-in works as usual

### Requirement: Reset by an administrator
Institution administrators SHALL be able to give a user of their institution a temporary password, and platform admins SHALL be able to do so for institution administrators only.

#### Scenario: Staff password reset
- **WHEN** an administrator resets a staff user's password
- **THEN** the old password stops working and open sessions end

### Requirement: Session end
The system SHALL end a session on sign-out and after 30 minutes without activity.

#### Scenario: Idle session
- **WHEN** a user returns after 31 minutes without activity
- **THEN** the system asks them to sign in again
