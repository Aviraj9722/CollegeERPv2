# Design

## Context

- Every page uses `_Layout.cshtml`, so one switcher and one `lang` attribute cover the application.
- `Program.cs` already lets Devanagari text through the HTML encoder.
- `Services` build finished English sentences with values inside, for example `The code AAA is already taken.` These cannot be looked up in a translation file as they are.
- Many validation attributes use the framework's built-in messages, and some fields have no `[Display]`. ASP.NET Core translates neither.
- TradingInvozy, by the same owner, already runs this approach in six languages. This design follows it so that both projects work alike.

## Goals / Non-Goals

**Goals:**

- One way to translate text, simple enough to follow in every later module.
- A test that fails when a translation is missing.

**Non-Goals:**

- Addresses per language, such as `/hi/login`.
- Editing translations from inside the application.

## Decisions

### One shared set of files, with the English text as the key

`Resources/SharedResource.resx` lists every text, with `.hi.resx` and `.mr.resx` beside it. A missing translation then falls back to readable English.

- *One file per page:* rejected, because common words such as "Save" would be translated many times and drift apart.
- *Short codes as keys:* rejected, because a missing entry would show a code.

### The choice is kept in a cookie

A `POST /language` action writes ASP.NET Core's standard culture cookie: one year, HTTP-only, SameSite Lax, and secure outside development. It works before sign-in and needs no database change. The browser's own language is ignored, so the default is always English.

- *Column on the user:* rejected for now. It cannot help on the sign-in page and needs a migration. It can be added later on top of the cookie.

The action allows anonymous use, checks the anti-forgery token, and accepts only local return addresses. The temporary password check in `Program.cs` must let `/language` through.

### Formatting stays `en-IN`

Only the UI culture changes. The formatting culture is always `en-IN`, so posted numbers and dates are read the same way in each language.

### Services return a template and its values

`ServiceResult<T>.Fail(template, args)` keeps the English template and its values apart, and controllers translate them. Services stay free of web and language concerns.

- *Translate inside services:* rejected, because every service would need a localizer and tests of business rules would depend on language.

Status messages with a choice inside, such as "was activated" or "was suspended", become separate full sentences, because word order and grammar differ.

### Explicit validation messages

Shared constants in `Models/ValidationMessages.cs` supply `ErrorMessage` for every attribute, and every field and institution type gets a `[Display]` name. Model binding and Identity password messages are translated by two small classes, as in TradingInvozy.

### Views encode translated text

Views use the localizer that HTML-encodes both text and values, so a translation can never inject markup.

### No switcher on the one-time page

After a language change the browser reloads the page it came from. `/credentials` shows a temporary password once, so a reload would lose it. The layout therefore hides the switcher there, and on error pages, which have no useful address to return to.

## Risks / Trade-offs

- [Translations are written by Claude and may read unnaturally] → Use everyday office words, and have a Hindi and a Marathi speaker review the two files. Corrections need no code change beyond those files.
- [A text is missed and stays in English] → A test compares the keys used in code with all three files, and page tests check Hindi and Marathi output.
- [Changing the language reloads the page, so unsaved form entries are lost] → The switcher sits in the header, away from forms, and acts only when its button is pressed.
- [Hindi and Marathi labels are longer] → Check the header, tables and forms at mobile and desktop widths.
- [On a shared computer the next person sees the last chosen language] → Accepted. The switcher is on the sign-in page.

## Migration Plan

Deploy as usual. There is no database step. To roll back, deploy the previous version; the leftover cookie is ignored.
