using CollegeERP.Models;

namespace CollegeERP.Services;

// Keeps uploaded files in a private folder. Callers must first check that the user may see the record the file belongs to.
public interface IFileStorage
{
    // PDF, JPG or PNG, kept as it is.
    Task<ServiceResult<StoredFile>> SaveDocumentAsync(IFormFile file);

    // JPG or PNG, made smaller and saved without the details a camera adds, such as the place.
    Task<ServiceResult<StoredFile>> SaveImageAsync(IFormFile file);

    // Null for a missing file and for another institution's file.
    Task<OpenedFile?> OpenAsync(Guid id);
}

public sealed record OpenedFile(StoredFile File, Stream Content);
