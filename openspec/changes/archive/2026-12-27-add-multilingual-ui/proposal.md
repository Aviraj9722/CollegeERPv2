# Proposal

## Why

Office staff in many schools and colleges work more comfortably in Hindi or Marathi than in English, but every page is English only. Adding languages now, while there are about 15 pages, is far cheaper than after the planned modules are built.

## What Changes

- Show the whole interface in English (default), Hindi or Marathi: pages, menus, buttons, help text, validation messages, status messages and errors.
- Add a language switcher to the shared page header, before and after sign-in, including both sign-in pages.
- Remember the choice in the browser for one year.
- Keep dates, numbers and currency in one Indian format, whatever the language.
- Add a `localization` skill, and list it in `CLAUDE.md`, so later modules are translated as they are built.

Out of scope:

- Translating what users type, such as names and addresses.
- Certificate and PDF text, which `add-certificates-and-id-cards` covers.
- A default language per institution, or a preference stored on the user account.
- Languages other than these three.

## Capabilities

### New Capabilities

- `interface-languages`: Lets each person use the application in a language they choose, and defines what is translated and what stays the same.

### Modified Capabilities

None.

## Impact

- All views and controllers, the form input classes, service messages, and startup in `Program.cs`.
- New translation files for the three languages, and a new address that saves the language.
- No database change and no new package.
- Later changes must supply Hindi and Marathi for any text they add.
