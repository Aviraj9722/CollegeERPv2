using System.Globalization;

namespace CollegeERP.Services;

public sealed record SupportedLanguage(string Code, string NativeName);

// The only list of languages. Each one except English needs Resources/SharedResource.<code>.resx.
public static class SupportedLanguages
{
    public const string Default = "en";

    // Dates, numbers and currency use this in every language.
    public const string FormattingCulture = "en-IN";

    public static readonly IReadOnlyList<SupportedLanguage> All =
        [new(Default, "English"), new("hi", "हिन्दी"), new("mr", "मराठी")];

    public static IList<CultureInfo> UiCultures() => All.Select(l => new CultureInfo(l.Code)).ToList();
}
