using CollegeERP.Models;

namespace CollegeERP.Services;

public interface IInstitutionSettings
{
    // The institution's own word, or else the usual one in the language of the page.
    Task<IReadOnlyDictionary<Word, string>> GetWordsAsync();
    // An empty text brings back the usual word.
    Task SetWordsAsync(IReadOnlyDictionary<Word, string?> words);
    // The words the institution chose itself.
    Task<IReadOnlyDictionary<Word, string>> GetOwnWordsAsync();

    Task<IReadOnlyList<LookupValue>> GetValuesAsync(LookupList list);
    // Every list with its active values, for choosing.
    Task<ILookup<LookupList, string>> GetChoicesAsync();
    Task<ServiceResult<object>> AddValuesAsync(LookupList list, string lines);
    Task<ServiceResult<LookupValue>> SetValueActiveAsync(Guid id, bool active);
    Task<ServiceResult<LookupValue>> MoveValueAsync(Guid id, bool up);

    // activeOnly leaves out extra fields that are no longer asked for.
    Task<AdmissionForm> GetAdmissionFormAsync(bool activeOnly = true);
    Task SetRulesAsync(IReadOnlyDictionary<AdmissionField, FieldRule> rules);
    Task<ServiceResult<CustomField>> AddFieldAsync(CustomFieldInput input);
    Task<ServiceResult<CustomField>> SetFieldAsync(Guid id, bool active, bool required);

    Task<IReadOnlyList<RequiredDocument>> GetRequiredDocumentsAsync();
    Task<ServiceResult<RequiredDocument>> AddRequiredDocumentAsync(RequiredDocumentInput input);
    Task<ServiceResult<RequiredDocument>> DeleteRequiredDocumentAsync(Guid id);
}
