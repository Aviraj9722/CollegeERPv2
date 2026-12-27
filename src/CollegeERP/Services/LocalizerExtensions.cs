using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Services;

public static class LocalizerExtensions
{
    // The translated [Display] name of an enum value.
    public static string NameOf(this IStringLocalizer localizer, Enum value) =>
        localizer[value.GetType().GetField(value.ToString())!.GetCustomAttribute<DisplayAttribute>()!.Name!];
}
