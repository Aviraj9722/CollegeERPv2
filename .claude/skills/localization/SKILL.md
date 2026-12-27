---
name: localization
description: Keep College ERP multilingual (English, Hindi, Marathi). Use whenever you add or change any user-facing text - Razor views, page titles, buttons, labels, help text, validation attributes or messages, TempData/ModelState messages, service error messages, option lists - and whenever you add a page, add a language, or touch date/number/currency formatting.
---

# Localization in College ERP

The application is shown in English (default), Hindi `hi` and Marathi `mr`. All of its own text goes through one shared localizer. Data that people enter (names, codes, addresses) is never translated. The product name "College ERP" stays as it is.

## How it works

Paths are inside `src/CollegeERP/`.

- `Resources/SharedResource.resx` is the English master list, where **each value equals its key**. `SharedResource.hi.resx` and `SharedResource.mr.resx` hold the translations.
- **The key is the English text.** A missing translation falls back to it.
- `Services/SupportedLanguages.cs` is the only list of languages.
- `Controllers/LanguageController.cs` saves the choice in a cookie. The browser's own language is ignored.
- Dates, numbers and currency always use `en-IN`, whatever the language.
- `Views/Shared/_Layout.cshtml` shows the switcher. A language change reloads the page, so set `ViewData["HideLanguage"] = true` on any page that can be shown only once.

## Rules when writing code

**Views** have `Localizer`, which HTML-encodes both text and values:

- Text: `@Localizer["Save"]`
- Title: `ViewData["Title"] = Localizer["Users"].Value;`
- Value inside a sentence: `@Localizer["Welcome, {0}.", name]`. Never join pieces of a sentence.
- Attribute: `aria-label="@Localizer["Edit {0}", item.Name]"`
- Field help: `new { help = Localizer["..."].Value }`
- Options and roles: keep the stored value and translate only the label.

**Controllers** inject `IStringLocalizer<SharedResource> localizer`:

- `ModelState.AddModelError(key, localizer["..."]);`
- `TempData["Status"] = localizer["{0} was saved.", name].Value;` (TempData needs the string)
- Write one full sentence per outcome, because grammar differs between languages.

**Services** stay in English and keep values apart: `ServiceResult<T>.Fail("The code {0} is already taken.", code)`. The controller shows `localizer[result.Error!, result.ErrorValues]`.

**Input classes** need `[Display(Name = "...")]` on every field and an `ErrorMessage` on every validation attribute: use `Models/ValidationMessages.cs` or a specific English sentence. In `Validate`, get the localizer from `validationContext`. Name these classes `...Input`, so that the tests check them. Give every value of an enum that is shown a `[Display]` name.

**Always write the key as a literal** inside `Localizer["..."]`, `localizer["..."]` or `.Fail("...")`, without double quotes in it. The tests find keys by reading the source. Add other sources of keys, such as a new list of options, to `Every_text_in_the_code_is_in_the_English_file_and_nothing_else_is`.

Keys that differ only in upper and lower case are not allowed in a resource file.

## Adding or changing text

1. Write the English sentence in the code.
2. Add it to all three files. Keep the same `{0}` placeholders, and write `&` as `&amp;`.
3. Use everyday office words, in Devanagari, and reuse the terms already in the files. In Marathi, type ॲ as one letter (ॲडमिन), because अ followed by a separate ॅ shows a dotted circle.
4. To change English wording, change the code and the key in all three files. Remove keys that are no longer used.
5. Tell the user which translations are new, so a speaker can review them.

## Adding a language

1. Add it to `SupportedLanguages.All`.
2. Add `Resources/SharedResource.<code>.resx` with every key.
3. `Every_language_has_every_text_with_the_same_placeholders` expects Devanagari. For another script, make it choose the script by language.

## Verify

```
dotnet test --filter "FullyQualifiedName~Translation|FullyQualifiedName~LanguageTests"
```

For a new page, add its Hindi and Marathi heading to `Pages_show_translated_headings_and_unchanged_data`.
