using System.ComponentModel.DataAnnotations;
using System.Reflection;
using CollegeERP.Models;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Services;

public static class OwnWords
{
    // The usual English word, for example "Level", which the code uses as the name of a field.
    private static readonly Dictionary<string, Word> ByName =
        Enum.GetValues<Word>().ToDictionary(w => typeof(Word).GetField(w.ToString())!.GetCustomAttribute<DisplayAttribute>()!.Name!);

    // The institution's word when the name is one of those it can choose, or else null.
    public static string? Find(this IReadOnlyDictionary<Word, string> words, string name) =>
        ByName.TryGetValue(name, out var word) ? words[word] : null;

    // The words of a starting setup in the language of the page. Null for a usual word, so that it stays translated.
    public static Dictionary<Word, string?> In(this StartingSetup setup, IStringLocalizer localizer) =>
        setup.Words.ToDictionary(w => w.Key, w => ByName.TryGetValue(w.Value, out var usual) && usual == w.Key ? null : localizer[w.Value].Value);
}

// Reads the institution's words before a form is checked, because the checks themselves cannot wait for the database.
public sealed class OwnWordsFilter(ICurrentInstitution institution, IInstitutionSettings settings) : IAsyncResourceFilter
{
    public static readonly object Key = new();

    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        if (HttpMethods.IsPost(context.HttpContext.Request.Method) && institution.IdOrNull is not null)
        {
            context.HttpContext.Items[Key] = await settings.GetWordsAsync();
        }

        await next();
    }
}

// For the messages of forms, such as "The Level field is required."
public sealed class OwnWordsLocalizer(IStringLocalizer inner, IHttpContextAccessor accessor) : IStringLocalizer
{
    public LocalizedString this[string name] =>
        accessor.HttpContext?.Items[OwnWordsFilter.Key] is IReadOnlyDictionary<Word, string> words && words.Find(name) is { } own
            ? new LocalizedString(name, own) : inner[name];

    public LocalizedString this[string name, params object[] arguments] => inner[name, arguments];

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => inner.GetAllStrings(includeParentCultures);
}
