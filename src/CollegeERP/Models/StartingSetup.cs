using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CollegeERP.Models;

// One file in the folder StartingSetups. It fills a new institution once. Afterwards everything is ordinary data that can be edited.
public sealed record StartingSetup(
    int Order, string Name, InstitutionType? Type, IReadOnlyDictionary<Word, string> Words, IReadOnlyList<StartingTermPattern> TermPatterns,
    IReadOnlyList<StartingProgramme> Programmes, IReadOnlyDictionary<LookupList, IReadOnlyList<string>> Lists)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    // The name of the file, without .json.
    [JsonIgnore] public string Key { get; private init; } = "";

    public static readonly IReadOnlyList<StartingSetup> All = Read();

    private static List<StartingSetup> Read()
    {
        const string folder = "CollegeERP.StartingSetups.";
        var assembly = Assembly.GetExecutingAssembly();
        return assembly.GetManifestResourceNames().Where(n => n.StartsWith(folder, StringComparison.Ordinal)).Select(name =>
        {
            using var file = assembly.GetManifestResourceStream(name)!;
            return JsonSerializer.Deserialize<StartingSetup>(file, Json)! with { Key = name[folder.Length..^".json".Length] };
        }).OrderBy(s => s.Order).ToList();
    }
}

public sealed record StartingTermPattern(string Name, int TermCount);

// The last level is the final one.
public sealed record StartingProgramme(string Name, string Code, string TermPattern, IReadOnlyList<StartingLevel> Levels);

public sealed record StartingLevel(string Name, string Code);

// What must exist before a student can be admitted. Url is empty when only somebody else can do it.
public sealed record SetupStep(string Name, bool IsDone, string? Url);

// Suggested is the starting setup that fits the type of the institution. CanApply is false once there are students.
public sealed record SetupPage(IReadOnlyList<SetupStep> Steps, bool CanApply, string? Suggested)
{
    public bool IsReady => Steps.All(s => s.IsDone);
}
