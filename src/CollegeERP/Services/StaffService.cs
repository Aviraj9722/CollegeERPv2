using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Services;

public sealed class StaffService(AppDbContext db, IFileStorage files, ICurrentInstitution institution) : IStaffService
{
    public async Task<IReadOnlyList<StaffListItem>> GetAllAsync() =>
        await db.StaffProfiles.OrderBy(s => s.Name)
            .Select(s => new StaffListItem(
                s.Id, s.EmployeeNo, s.Name, s.Designation, s.Phone,
                db.Users.Where(u => u.Id == s.UserId && u.InstitutionId == institution.Id).Select(u => u.LoginName).FirstOrDefault()))
            .ToListAsync();

    public async Task<StaffPage?> GetAsync(Guid id)
    {
        if (await db.StaffProfiles.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id) is not { } staff)
        {
            return null;
        }

        var documents = await db.StaffDocuments.AsNoTracking().Include(d => d.File).Where(d => d.StaffProfileId == id)
            .OrderByDescending(d => d.File!.CreatedUtc).ToListAsync();
        var ids = documents.Select(d => d.File!.CreatedBy).Append(staff.UserId).Distinct().ToList();
        var users = await db.Users.Where(u => u.InstitutionId == institution.Id && ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id);
        return new StaffPage(staff, users.GetValueOrDefault(staff.UserId ?? "")?.LoginName,
            documents.Select(d => new StaffDocumentItem(d, users.GetValueOrDefault(d.File!.CreatedBy ?? "")?.FullName)).ToList());
    }

    public async Task<IReadOnlyList<UserChoice>> GetAvailableUsersAsync(Guid? id) =>
        await db.Users.Where(u => u.InstitutionId == institution.Id && !db.StaffProfiles.Any(s => s.UserId == u.Id && s.Id != id))
            .OrderBy(u => u.FullName).Select(u => new UserChoice(u.Id, u.FullName, u.LoginName!)).ToListAsync();

    public async Task<ServiceResult<StaffProfile>> SaveAsync(Guid? id, StaffInput input)
    {
        var staff = id is null ? null : await db.StaffProfiles.FirstOrDefaultAsync(s => s.Id == id);
        if (id is not null && staff is null)
        {
            return ServiceResult<StaffProfile>.NotFound();
        }

        var employeeNo = Clean(input.EmployeeNo);
        if (employeeNo is not null && await db.StaffProfiles.AnyAsync(s => s.EmployeeNo == employeeNo && s.Id != id))
        {
            return ServiceResult<StaffProfile>.Fail("The employee number {0} is already in use.", employeeNo);
        }

        var userId = Clean(input.UserId);
        if (userId is not null && (await GetAvailableUsersAsync(id)).All(u => u.Id != userId))
        {
            return ServiceResult<StaffProfile>.Fail("Choose a login from the list.");
        }

        if (staff is null)
        {
            staff = new StaffProfile { Name = input.Name.Trim() };
            db.StaffProfiles.Add(staff);
        }

        staff.Name = input.Name.Trim();
        staff.EmployeeNo = employeeNo;
        staff.Designation = Clean(input.Designation);
        staff.Phone = Clean(input.Phone);
        staff.Email = Clean(input.Email);
        staff.Address = Clean(input.Address);
        staff.UserId = userId;
        await db.SaveChangesAsync();
        return ServiceResult<StaffProfile>.Ok(staff);
    }

    public async Task<ServiceResult<StaffDocument>> UploadAsync(Guid id, StaffDocumentType? type, IFormFile? file)
    {
        if (!await db.StaffProfiles.AnyAsync(s => s.Id == id))
        {
            return ServiceResult<StaffDocument>.NotFound();
        }

        if (type is null || !Enum.IsDefined(type.Value))
        {
            return ServiceResult<StaffDocument>.Fail("Choose the type of the document.");
        }

        if (file is null || file.Length == 0)
        {
            return ServiceResult<StaffDocument>.Fail("Choose a file.");
        }

        var saved = await files.SaveDocumentAsync(file);
        if (!saved.Succeeded)
        {
            return ServiceResult<StaffDocument>.Fail(saved.Error!, saved.ErrorValues);
        }

        var document = new StaffDocument { StaffProfileId = id, Type = type.Value, FileId = saved.Value!.Id };
        db.StaffDocuments.Add(document);
        await db.SaveChangesAsync();
        return ServiceResult<StaffDocument>.Ok(document);
    }

    public async Task<OpenedFile?> OpenAsync(Guid id, Guid documentId) =>
        await db.StaffDocuments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == documentId && d.StaffProfileId == id) is { } document
            ? await files.OpenAsync(document.FileId)
            : null;

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
