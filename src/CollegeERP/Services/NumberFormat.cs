using System.Text.RegularExpressions;
using CollegeERP.Models;

namespace CollegeERP.Services;

// A pattern is ordinary text with parts in braces, for example {year}{programme}{number} for 2026BA0001.
public static partial class NumberFormat
{
    public const string Year = "{year}";
    public const string ShortYear = "{yy}";
    public const string Programme = "{programme}";
    public const string Level = "{level}";
    public const string Number = "{number}";
    private static readonly string[] Parts = [Year, ShortYear, Programme, Level, Number];

    public static string Write(NumberSeries series, int year, string programme, string level, int number) => series.Pattern
        .Replace(Year, year.ToString("0000")).Replace(ShortYear, (year % 100).ToString("00"))
        .Replace(Programme, programme).Replace(Level, level)
        .Replace(Number, number.ToString("D" + series.Digits));

    // Null when the format can be used.
    public static ServiceResult<NumberSeries>? FindProblem(string pattern, ResetRule rule)
    {
        var parts = PartInBraces().Matches(pattern).Select(m => m.Value).ToList();
        if (parts.FirstOrDefault(p => !Parts.Contains(p)) is { } unknown)
        {
            return ServiceResult<NumberSeries>.Fail("{0} is not one of the parts you can use.", unknown);
        }

        if (PartInBraces().Replace(pattern, "").IndexOfAny(['{', '}']) >= 0)
        {
            return ServiceResult<NumberSeries>.Fail("Every part must start with an opening brace and end with a closing brace.");
        }

        if (parts.Count != parts.Distinct().Count())
        {
            return ServiceResult<NumberSeries>.Fail("Use each part only once.");
        }

        if (!parts.Contains(Number))
        {
            return ServiceResult<NumberSeries>.Fail("The format must contain the running number.");
        }

        // Otherwise the second year would give the numbers of the first year again.
        return rule != ResetRule.Never && !parts.Contains(Year) && !parts.Contains(ShortYear)
            ? ServiceResult<NumberSeries>.Fail("A number that starts again every year must contain the year.")
            : null;
    }

    [GeneratedRegex(@"\{[^{}]*\}")]
    private static partial Regex PartInBraces();
}
