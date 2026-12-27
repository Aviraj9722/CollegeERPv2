# Tasks

## 1. Language selection

- [x] 1.1 Add `Services/SupportedLanguages.cs`, the `SharedResource` marker and three resource files, and request localization in `Program.cs` with formatting fixed to `en-IN`; verify by test that a saved, missing, damaged or unsupported choice gives the right language and the same number format
- [x] 1.2 Add `LanguageController` with `POST /language`, and let it through the temporary password check; verify by test the cookie, an unsupported language, an outside return address, a missing form token, and a user with a temporary password
- [x] 1.3 Add the switcher and the `lang` attribute to `_Layout.cshtml`, hidden on `/credentials` and error pages; verify by test on both sign-in pages, a signed-in page, `/credentials` and a not found page

## 2. Messages from code

- [x] 2.1 Let `ServiceResult<T>.Fail` carry a template and values, and translate it in the controllers; verify by test that a taken institution code gives a Hindi message containing the code, and that existing tests still pass
- [x] 2.2 Translate controller messages, status messages and error pages, with one full sentence per outcome; verify by test a Marathi status message and a Hindi not found page
- [x] 2.3 Add `ValidationMessages`, and give every input field a display name and every validation attribute an explicit message; verify by a test that inspects all input classes, and by a Marathi required-field message that includes the Marathi field name
- [x] 2.4 Translate model binding and Identity password messages, including the login name rule; verify by test that a wrong current password gives a Hindi message

## 3. Pages

- [x] 3.1 Translate the layout, sign-in, change password, profile, home, sign-in details and message views; verify by test that each shows its Hindi and Marathi heading
- [x] 3.2 Translate the institution and user views, including institution types, role names and `aria-label` text; verify by test that headings and options are translated while names and stored role values are unchanged
- [x] 3.3 Add a test that every key used in code exists in all three files, with a value, matching placeholders and Devanagari text in Hindi and Marathi; verify that it fails when one entry is removed

## 4. Guidance for later work

- [x] 4.1 Add `.claude/skills/localization/SKILL.md`, adapted from TradingInvozy to these files and three languages, and list it in `CLAUDE.md`; verify that every path and command it names exists and runs
- [x] 4.2 Describe the languages and how to correct a translation in `README.md`; verify that the described test command runs as written

## 5. Integration check

- [x] 5.1 Run `dotnet build` and the full `dotnet test`, and verify that both pass
- [x] 5.2 Walk through adding an institution, first sign-in and adding a user in Hindi and Marathi at desktop and mobile widths, and verify that no English text or broken layout remains

## Workflow follow-up

- Ask a Hindi and a Marathi speaker to review the two translation files.
- Archive the change after the owner confirms it.
