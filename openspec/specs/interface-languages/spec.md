# interface-languages Specification

## Purpose

Lets each person use the application in English, Hindi or Marathi, and defines which text is translated and which values stay the same in every language.

## Requirements

### Requirement: Supported languages
The system SHALL offer its interface in English, Hindi and Marathi, and SHALL use English until the person chooses another language.

#### Scenario: First visit
- **WHEN** a person opens the sign-in page without having chosen a language
- **THEN** the page is in English, whatever language the browser prefers

#### Scenario: Saved language is not supported
- **WHEN** the saved choice is damaged or names a language that is not offered
- **THEN** the page is in English and works normally

### Requirement: Language switcher
The system SHALL show a language switcher in the page header to signed-in and signed-out people, with each language written in its own script.

#### Scenario: Before sign-in
- **WHEN** a person chooses मराठी on the sign-in page
- **THEN** the sign-in page is shown again in Marathi

#### Scenario: Temporary password
- **WHEN** a user who must still replace a temporary password changes the language
- **THEN** the change password page is shown in the chosen language, and the password must still be changed

#### Scenario: Keyboard and screen reader
- **WHEN** a person uses the switcher with only a keyboard or a screen reader
- **THEN** it has a label, can be operated, and does not change the page until the person confirms

### Requirement: Switcher is hidden where switching would lose the page
The system SHALL NOT show the language switcher on the page that shows a temporary password once, or on error pages.

#### Scenario: Temporary password is on screen
- **WHEN** an administrator sees the sign-in details of a new user
- **THEN** the page is in the chosen language and has no language switcher

### Requirement: Choice is remembered
The system SHALL remember the chosen language in that browser for one year, across sign-in and sign-out.

#### Scenario: Signing in after choosing
- **WHEN** a person chooses Hindi on the sign-in page and then signs in
- **THEN** the pages after sign-in are in Hindi

#### Scenario: Signing out
- **WHEN** that person signs out
- **THEN** the sign-in page is still in Hindi

### Requirement: Safe language change
The system SHALL accept a language change only from its own pages and only for a supported language, and SHALL return the person only to an address inside the application.

#### Scenario: Unsupported language
- **WHEN** a request asks for a language that is not offered
- **THEN** the current language stays as it was

#### Scenario: Outside return address
- **WHEN** a request asks to return to another website
- **THEN** the person is sent to the home page instead

#### Scenario: Request from another site
- **WHEN** a language change arrives without the application's form token
- **THEN** it is refused and nothing is saved

### Requirement: All interface text is translated
The system SHALL show all of its own text in the chosen language, including titles, menus, buttons, help, role names, institution types, validation messages, status messages, password rules and error pages. The product name College ERP stays the same.

#### Scenario: Form mistake
- **WHEN** a person using Marathi submits a form with a required field left empty
- **THEN** the message and the field name in it are in Marathi

#### Scenario: Message that contains a value
- **WHEN** a platform admin using Hindi enters an institution code that is already taken
- **THEN** the message is in Hindi and contains the code exactly as stored

#### Scenario: Page not found
- **WHEN** a person using Hindi opens an address that does not exist
- **THEN** the error page is in Hindi

#### Scenario: Missing translation
- **WHEN** a text has no translation
- **THEN** its English text is shown, never a blank or a code

### Requirement: Entered data is never translated
The system SHALL show and store names, codes, addresses and other entered values exactly as entered, in every language.

#### Scenario: Names in two scripts
- **WHEN** a person switches from English to Marathi on the user list
- **THEN** the names and login names stay the same

#### Scenario: Roles stay the same
- **WHEN** an administrator using Marathi gives a user the Accountant role
- **THEN** the user has the same access as if it had been given in English

### Requirement: One format for dates and numbers
The system SHALL format and read dates, numbers and currency the same way in every language, using the Indian English format with the digits 0 to 9.

#### Scenario: Same number in each language
- **WHEN** the same amount is formatted while using English, Hindi and Marathi
- **THEN** it reads the same in all three, for example 1,00,000.00

### Requirement: Page declares its language
The system SHALL declare the chosen language on every page, so that browsers and screen readers handle the text correctly.

#### Scenario: Marathi page
- **WHEN** a page is shown in Marathi
- **THEN** its declared language is Marathi
