using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace CollegeERP.Services;

public sealed class InstitutionSettings(AppDbContext db, IStringLocalizer<SharedResource> localizer) : IInstitutionSettings
{
    private IReadOnlyDictionary<Word, string>? _words;

    public async Task<IReadOnlyDictionary<Word, string>> GetWordsAsync()
    {
        if (_words is null)
        {
            var own = await GetOwnWordsAsync();
            _words = Enum.GetValues<Word>().ToDictionary(w => w, w => own.GetValueOrDefault(w) ?? localizer.NameOf(w));
        }

        return _words;
    }

    public async Task<IReadOnlyDictionary<Word, string>> GetOwnWordsAsync() =>
        await db.InstitutionLabels.ToDictionaryAsync(l => l.Word, l => l.Text);

    public async Task SetWordsAsync(IReadOnlyDictionary<Word, string?> words)
    {
        var labels = await db.InstitutionLabels.ToListAsync();
        foreach (var (word, value) in words)
        {
            var label = labels.FirstOrDefault(l => l.Word == word);
            var text = value?.Trim();
            if (string.IsNullOrEmpty(text))
            {
                if (label is not null)
                {
                    db.Remove(label);
                }
            }
            else if (label is null)
            {
                db.Add(new InstitutionLabel { Word = word, Text = text });
            }
            else
            {
                label.Text = text;
            }
        }

        await db.SaveChangesAsync();
        _words = null;
    }

    public async Task<IReadOnlyList<LookupValue>> GetValuesAsync(LookupList list) =>
        await db.LookupValues.Where(v => v.List == list).OrderBy(v => v.Order).ToListAsync();

    public async Task<ILookup<LookupList, string>> GetChoicesAsync() =>
        (await db.LookupValues.Where(v => v.IsActive).OrderBy(v => v.Order).ToListAsync()).ToLookup(v => v.List, v => v.Value);

    public async Task<ServiceResult<object>> AddValuesAsync(LookupList list, string lines)
    {
        var values = Lines(lines);
        if (values.FirstOrDefault(v => v.Length > 100) is { } tooLong)
        {
            return ServiceResult<object>.Fail("{0} is too long. Use at most 100 characters.", tooLong);
        }

        var existing = await GetValuesAsync(list);
        if (values.FirstOrDefault(v => existing.Any(e => Same(e.Value, v))) is { } same)
        {
            return ServiceResult<object>.Fail(ValidationMessages.AlreadyExists, same);
        }

        var order = existing.Select(e => e.Order).DefaultIfEmpty().Max();
        db.LookupValues.AddRange(values.Select(v => new LookupValue { List = list, Value = v, Order = ++order }));
        await db.SaveChangesAsync();
        return ServiceResult<object>.Ok(values);
    }

    public async Task<ServiceResult<LookupValue>> SetValueActiveAsync(Guid id, bool active)
    {
        if (await db.LookupValues.FirstOrDefaultAsync(v => v.Id == id) is not { } value)
        {
            return ServiceResult<LookupValue>.NotFound();
        }

        value.IsActive = active;
        await db.SaveChangesAsync();
        return ServiceResult<LookupValue>.Ok(value);
    }

    public async Task<ServiceResult<LookupValue>> MoveValueAsync(Guid id, bool up)
    {
        if (await db.LookupValues.FirstOrDefaultAsync(v => v.Id == id) is not { } value)
        {
            return ServiceResult<LookupValue>.NotFound();
        }

        var values = await GetValuesAsync(value.List);
        var neighbour = up ? values.LastOrDefault(v => v.Order < value.Order) : values.FirstOrDefault(v => v.Order > value.Order);
        if (neighbour is not null)
        {
            (value.Order, neighbour.Order) = (neighbour.Order, value.Order);
            await db.SaveChangesAsync();
        }

        return ServiceResult<LookupValue>.Ok(value);
    }

    public async Task<AdmissionForm> GetAdmissionFormAsync(bool activeOnly = true)
    {
        var rules = await db.AdmissionFieldSettings.ToDictionaryAsync(s => s.Field, s => s.Rule);
        return new AdmissionForm(
            Enum.GetValues<AdmissionField>().ToDictionary(f => f, f => rules.GetValueOrDefault(f, FieldRule.Optional)),
            await db.CustomFields.Where(f => f.IsActive || !activeOnly).OrderBy(f => f.Order).ToListAsync());
    }

    public async Task SetRulesAsync(IReadOnlyDictionary<AdmissionField, FieldRule> rules)
    {
        var settings = await db.AdmissionFieldSettings.ToListAsync();
        foreach (var (field, rule) in rules)
        {
            if (settings.FirstOrDefault(s => s.Field == field) is { } setting)
            {
                setting.Rule = rule;
            }
            else if (rule != FieldRule.Optional)
            {
                db.Add(new AdmissionFieldSetting { Field = field, Rule = rule });
            }
        }

        await db.SaveChangesAsync();
    }

    public async Task<ServiceResult<CustomField>> AddFieldAsync(CustomFieldInput input)
    {
        var label = input.Label.Trim();
        var fields = await db.CustomFields.ToListAsync();
        if (fields.Any(f => Same(f.Label, label)))
        {
            return ServiceResult<CustomField>.Fail(ValidationMessages.AlreadyExists, label);
        }

        var choices = input.Kind == CustomFieldKind.List ? Lines(input.Options) : [];
        if (input.Kind == CustomFieldKind.List && choices.Count == 0)
        {
            return ServiceResult<CustomField>.Fail("Write the choices of the list, one on each line.");
        }

        var field = new CustomField
        {
            Label = label, Kind = input.Kind, IsRequired = input.IsRequired, Order = fields.Select(f => f.Order).DefaultIfEmpty().Max() + 1,
            Options = choices.Count == 0 ? null : string.Join('\n', choices)
        };
        db.CustomFields.Add(field);
        await db.SaveChangesAsync();
        return ServiceResult<CustomField>.Ok(field);
    }

    public async Task<ServiceResult<CustomField>> SetFieldAsync(Guid id, bool active, bool required)
    {
        if (await db.CustomFields.FirstOrDefaultAsync(f => f.Id == id) is not { } field)
        {
            return ServiceResult<CustomField>.NotFound();
        }

        (field.IsActive, field.IsRequired) = (active, required);
        await db.SaveChangesAsync();
        return ServiceResult<CustomField>.Ok(field);
    }

    public async Task<IReadOnlyList<RequiredDocument>> GetRequiredDocumentsAsync() =>
        await db.RequiredDocuments.Include(d => d.Programme).OrderBy(d => d.DocumentType).ToListAsync();

    public async Task<ServiceResult<RequiredDocument>> AddRequiredDocumentAsync(RequiredDocumentInput input)
    {
        var category = string.IsNullOrWhiteSpace(input.Category) ? null : input.Category;
        var choices = await GetChoicesAsync();
        if (!choices[LookupList.DocumentType].Contains(input.DocumentType) ||
            (category is not null && !choices[LookupList.Category].Contains(category)) ||
            (input.ProgrammeId is not null && !await db.Programmes.AnyAsync(p => p.Id == input.ProgrammeId)))
        {
            return ServiceResult<RequiredDocument>.Fail("Choose values from the lists.");
        }

        if (await db.RequiredDocuments.AnyAsync(d => d.DocumentType == input.DocumentType && d.ProgrammeId == input.ProgrammeId && d.Category == category))
        {
            return ServiceResult<RequiredDocument>.Fail(ValidationMessages.AlreadyExists, input.DocumentType);
        }

        var document = new RequiredDocument { DocumentType = input.DocumentType, ProgrammeId = input.ProgrammeId, Category = category };
        db.RequiredDocuments.Add(document);
        await db.SaveChangesAsync();
        return ServiceResult<RequiredDocument>.Ok(document);
    }

    public async Task<ServiceResult<RequiredDocument>> DeleteRequiredDocumentAsync(Guid id)
    {
        if (await db.RequiredDocuments.FirstOrDefaultAsync(d => d.Id == id) is not { } document)
        {
            return ServiceResult<RequiredDocument>.NotFound();
        }

        db.Remove(document);
        await db.SaveChangesAsync();
        return ServiceResult<RequiredDocument>.Ok(document);
    }

    private static List<string> Lines(string? text) =>
        (text ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
