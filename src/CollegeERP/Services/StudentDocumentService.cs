using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Services;

public sealed class StudentDocumentService(
    AppDbContext db, IFileStorage files, IInstitutionSettings settings, ICurrentInstitution institution, ICurrentUser user) : IStudentDocumentService
{
    public async Task<IReadOnlyList<DocumentVersion>> GetAllAsync(Guid studentId)
    {
        var documents = await db.StudentDocuments.AsNoTracking().Include(d => d.File).Where(d => d.StudentId == studentId)
            .OrderByDescending(d => d.File!.CreatedUtc).ToListAsync();
        var ids = documents.SelectMany(d => new[] { d.File!.CreatedBy, d.VerifiedBy }).Distinct().ToList();
        var names = await db.Users.Where(u => u.InstitutionId == institution.Id && ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.FullName);
        return documents.Select(d => new DocumentVersion(
            d, names.GetValueOrDefault(d.File!.CreatedBy ?? ""), names.GetValueOrDefault(d.VerifiedBy ?? ""))).ToList();
    }

    public async Task<IReadOnlyList<ChecklistItem>> GetChecklistAsync(Student student)
    {
        var programmeId = student.Level?.ProgrammeId;
        var required = (await settings.GetRequiredDocumentsAsync())
            .Where(d => (d.ProgrammeId is null || d.ProgrammeId == programmeId) && (d.Category is null || d.Category == student.Category))
            .Select(d => d.DocumentType).Distinct().ToList();
        var uploaded = await db.StudentDocuments.AsNoTracking().Where(d => d.StudentId == student.Id && d.ReplacedUtc == null).ToListAsync();
        return required.Select(type => new ChecklistItem(
            type, uploaded.Any(d => d.DocumentType == type), uploaded.Any(d => d.DocumentType == type && d.VerifiedUtc != null))).ToList();
    }

    public async Task<ServiceResult<StudentDocument>> UploadAsync(Guid studentId, string? documentType, IFormFile? file)
    {
        if (!await IsOpenAsync(studentId))
        {
            return ServiceResult<StudentDocument>.NotFound();
        }

        return !(await settings.GetChoicesAsync())[LookupList.DocumentType].Contains(documentType ?? "")
            ? ServiceResult<StudentDocument>.Fail("Choose the type of the document.")
            : await SaveAsync(studentId, documentType!, file, null);
    }

    public async Task<ServiceResult<StudentDocument>> ReplaceAsync(Guid studentId, Guid documentId, IFormFile? file) =>
        await FindAsync(studentId, documentId) is { } earlier
            ? await SaveAsync(studentId, earlier.DocumentType, file, earlier)
            : ServiceResult<StudentDocument>.NotFound();

    public async Task<ServiceResult<StudentDocument>> VerifyAsync(Guid studentId, Guid documentId)
    {
        if (await FindAsync(studentId, documentId) is not { } document)
        {
            return ServiceResult<StudentDocument>.NotFound();
        }

        if (document.VerifiedUtc is null)
        {
            (document.VerifiedBy, document.VerifiedUtc) = (user.Id, DateTime.UtcNow);
            await db.SaveChangesAsync();
        }

        return ServiceResult<StudentDocument>.Ok(document);
    }

    // Also earlier versions, which stay in the history.
    public async Task<OpenedFile?> OpenAsync(Guid studentId, Guid documentId) =>
        await db.StudentDocuments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == documentId && d.StudentId == studentId) is { } document
            ? await files.OpenAsync(document.FileId)
            : null;

    private Task<bool> IsOpenAsync(Guid studentId) => db.Students.AnyAsync(s => s.Id == studentId && s.Status != StudentStatus.Cancelled);

    private async Task<StudentDocument?> FindAsync(Guid studentId, Guid documentId) =>
        await IsOpenAsync(studentId)
            ? await db.StudentDocuments.FirstOrDefaultAsync(d => d.Id == documentId && d.StudentId == studentId && d.ReplacedUtc == null)
            : null;

    private async Task<ServiceResult<StudentDocument>> SaveAsync(Guid studentId, string type, IFormFile? file, StudentDocument? earlier)
    {
        if (file is null || file.Length == 0)
        {
            return ServiceResult<StudentDocument>.Fail("Choose a file.");
        }

        var saved = await files.SaveDocumentAsync(file);
        if (!saved.Succeeded)
        {
            return ServiceResult<StudentDocument>.Fail(saved.Error!, saved.ErrorValues);
        }

        if (earlier is not null)
        {
            earlier.ReplacedUtc = DateTime.UtcNow;
        }

        var document = new StudentDocument { StudentId = studentId, DocumentType = type, FileId = saved.Value!.Id };
        db.StudentDocuments.Add(document);
        await db.SaveChangesAsync();
        return ServiceResult<StudentDocument>.Ok(document);
    }
}
