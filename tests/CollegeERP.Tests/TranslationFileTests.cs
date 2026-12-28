using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using CollegeERP.Data;
using CollegeERP.Models;
using CollegeERP.Services;

namespace CollegeERP.Tests;

// Reads the source code, so a text without a translation fails here and not in front of a user.
public sealed partial class TranslationFileTests
{
    internal static readonly string Project = FindProject();

    [Fact]
    public void Every_text_in_the_code_is_in_the_English_file_and_nothing_else_is()
    {
        var used = Directory.EnumerateFiles(Project, "*.cs*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".cs") || f.EndsWith(".cshtml"))
            .Where(f => !Path.GetRelativePath(Project, f).StartsWith("obj") && !Path.GetRelativePath(Project, f).StartsWith("bin"))
            .SelectMany(f => TextInCode().Matches(File.ReadAllText(f)).Select(m => m.Groups[1].Value))
            .Concat(RoleNames.Institution)
            .Concat(AuditTrail.Labels.Values)
            .Concat(AuditTrail.Parts.Values)
            .Concat(StartingSetup.All.SelectMany(s => s.Words.Values.Append(s.Name)))
            .Concat(typeof(ValidationMessages).GetFields().Select(f => (string)f.GetValue(null)!))
            .Concat(ModelTexts())
            .ToHashSet();
        var listed = Read("").Keys.ToHashSet();
        Assert.Empty(used.Except(listed));
        Assert.Empty(listed.Except(used));
    }

    [Fact]
    public void Every_language_has_every_text_with_the_same_placeholders()
    {
        var english = Read("");
        Assert.All(english, text => Assert.Equal(text.Key, text.Value));
        foreach (var language in SupportedLanguages.All.Where(l => l.Code != SupportedLanguages.Default))
        {
            var translated = Read("." + language.Code);
            Assert.Empty(english.Keys.Except(translated.Keys));
            Assert.Empty(translated.Keys.Except(english.Keys));
            Assert.All(translated, text =>
            {
                Assert.Matches(@"\p{IsDevanagari}", text.Value);
                Assert.Equal(Placeholders(text.Key), Placeholders(text.Value));
            });
        }
    }

    [Fact]
    public void Every_input_field_has_a_name_and_every_rule_has_a_message()
    {
        var properties = InputProperties().ToList();
        Assert.NotEmpty(properties);
        foreach (var property in properties)
        {
            var rules = Rules(property).ToList();
            Assert.All(rules, rule => Assert.False(string.IsNullOrEmpty(rule.ErrorMessage), $"{property.DeclaringType!.Name}.{property.Name}: {rule}"));
            Assert.True(rules.Count == 0 || property.GetCustomAttribute<DisplayAttribute>()?.Name is not null, $"{property.DeclaringType!.Name}.{property.Name}");
        }
    }

    private static IEnumerable<string> ModelTexts() =>
        InputProperties().SelectMany(p => Rules(p).Select(r => r.ErrorMessage).Append(p.GetCustomAttribute<DisplayAttribute>()?.Name))
            .Concat(typeof(InstitutionType).Assembly.GetTypes().Where(t => t.IsEnum && t.Namespace == "CollegeERP.Models").SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static))
                .Select(f => f.GetCustomAttribute<DisplayAttribute>()?.Name ?? f.Name))
            .OfType<string>();

    private static IEnumerable<PropertyInfo> InputProperties() =>
        typeof(LoginInput).Assembly.GetTypes().Where(t => t.Name.EndsWith("Input")).SelectMany(t => t.GetProperties());

    // [DataType] only picks the kind of input box and never fails.
    private static IEnumerable<ValidationAttribute> Rules(PropertyInfo property) =>
        property.GetCustomAttributes<ValidationAttribute>().Where(a => a.GetType() != typeof(DataTypeAttribute));

    private static Dictionary<string, string> Read(string suffix) =>
        XDocument.Load(Path.Combine(Project, "Resources", $"SharedResource{suffix}.resx")).Root!.Elements("data")
            .ToDictionary(d => d.Attribute("name")!.Value, d => d.Element("value")!.Value);

    private static string Placeholders(string text) =>
        string.Join(",", Placeholder().Matches(text).Select(m => m.Value).Distinct().Order());

    private static string FindProject()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder!.FullName, "CollegeERP.sln")))
        {
            folder = folder.Parent;
        }

        return Path.Combine(folder.FullName, "src", "CollegeERP");
    }

    // Localizer["..."], localizer["..."] and ServiceResult<...>.Fail("...").
    [GeneratedRegex("""(?:[Ll]ocalizer\[|\.Fail\(\s*)"([^"]+)"(?=[\],)])""")]
    private static partial Regex TextInCode();

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex Placeholder();
}
