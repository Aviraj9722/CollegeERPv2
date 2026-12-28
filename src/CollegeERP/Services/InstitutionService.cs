using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Services;

public interface IInstitutionService
{
    Task<IReadOnlyList<InstitutionListItem>> GetAllAsync();
    Task<Institution?> GetAsync(Guid id);
    Task<IReadOnlyList<UserListItem>> GetAdministratorsAsync(Guid id);
    Task<ServiceResult<IssuedCredentials>> CreateAsync(InstitutionCreateInput input);
    Task<ServiceResult<Institution>> UpdateAsync(Guid id, InstitutionProfileInput input);

    // For the signed-in administrator, with the pictures. Returns what is wrong; without errors, everything was saved.
    Task<IReadOnlyList<FieldError>> UpdateOwnAsync(OwnInstitutionInput input);
    Task<ServiceResult<Institution>> SetActiveAsync(Guid id, bool isActive);
    Task<ServiceResult<IssuedCredentials>> ResetAdministratorPasswordAsync(Guid id, string userId);
}

public sealed class InstitutionService(
    AppDbContext db, UserManager<AppUser> userManager, IFileStorage files, ICurrentInstitution current) : IInstitutionService
{
    public async Task<IReadOnlyList<InstitutionListItem>> GetAllAsync() =>
        await db.Institutions
            .OrderBy(i => i.Name)
            .Select(i => new InstitutionListItem(
                i.Id, i.Code, i.Name, i.Type, i.IsActive, db.Users.Count(u => u.InstitutionId == i.Id)))
            .ToListAsync();

    public Task<Institution?> GetAsync(Guid id) => db.Institutions.FirstOrDefaultAsync(i => i.Id == id);

    public async Task<IReadOnlyList<UserListItem>> GetAdministratorsAsync(Guid id)
    {
        var users = await db.GetUserListAsync(id);
        return users.Where(u => u.Roles.Contains(RoleNames.Administrator)).ToList();
    }

    public async Task<ServiceResult<IssuedCredentials>> CreateAsync(InstitutionCreateInput input)
    {
        var code = input.Code.Trim().ToUpperInvariant();
        if (await db.Institutions.AnyAsync(i => i.Code == code))
        {
            return ServiceResult<IssuedCredentials>.Fail("The code {0} is already taken.", code);
        }

        // Leaving this method without a commit undoes everything.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var institution = new Institution { Code = code, Name = input.Name.Trim(), Type = input.Type };
        Apply(institution, input);
        db.Institutions.Add(institution);
        await db.SaveChangesAsync();

        var administrator = new AppUser
        {
            InstitutionId = institution.Id,
            LoginName = AppUser.NormalizeLoginName(input.AdminLoginName),
            UserName = AppUser.UserNameFor(institution.Id, input.AdminLoginName),
            FullName = input.AdminFullName.Trim(),
            MustChangePassword = true
        };
        var password = Passwords.CreateTemporary();
        (await userManager.CreateAsync(administrator, password)).ThrowIfFailed();
        (await userManager.AddToRoleAsync(administrator, RoleNames.Administrator)).ThrowIfFailed();
        await transaction.CommitAsync();

        return ServiceResult<IssuedCredentials>.Ok(new IssuedCredentials(
            administrator.FullName, code, administrator.LoginName, password, "/admin/institutions"));
    }

    public async Task<ServiceResult<Institution>> UpdateAsync(Guid id, InstitutionProfileInput input)
    {
        var institution = await GetAsync(id);
        if (institution is null)
        {
            return ServiceResult<Institution>.NotFound();
        }

        Apply(institution, input);
        await db.SaveChangesAsync();
        return ServiceResult<Institution>.Ok(institution);
    }

    public async Task<IReadOnlyList<FieldError>> UpdateOwnAsync(OwnInstitutionInput input)
    {
        // Every file must be good before the institution is changed.
        var (errors, images) = (new List<FieldError>(), new Dictionary<string, Guid>());
        foreach (var (name, file) in new[] { (nameof(input.Logo), input.Logo), (nameof(input.Stamp), input.Stamp), (nameof(input.Signature), input.Signature) })
        {
            if (file is null)
            {
                continue;
            }

            var saved = await files.SaveImageAsync(file);
            if (saved.Succeeded)
            {
                images[name] = saved.Value!.Id;
            }
            else
            {
                errors.Add(new FieldError(name, saved.Error!, "", saved.ErrorValues));
            }
        }

        if (errors.Count > 0)
        {
            return errors;
        }

        var institution = (await GetAsync(current.Id))!;
        Apply(institution, input);
        if (images.TryGetValue(nameof(input.Logo), out var logo)) institution.LogoFileId = logo;
        if (images.TryGetValue(nameof(input.Stamp), out var stamp)) institution.StampFileId = stamp;
        if (images.TryGetValue(nameof(input.Signature), out var signature)) institution.SignatureFileId = signature;
        await db.SaveChangesAsync();
        return [];
    }

    public async Task<ServiceResult<Institution>> SetActiveAsync(Guid id, bool isActive)
    {
        var institution = await GetAsync(id);
        if (institution is null)
        {
            return ServiceResult<Institution>.NotFound();
        }

        institution.IsActive = isActive;
        await db.SaveChangesAsync();
        return ServiceResult<Institution>.Ok(institution);
    }

    public async Task<ServiceResult<IssuedCredentials>> ResetAdministratorPasswordAsync(Guid id, string userId)
    {
        var user = await db.Users.Include(u => u.Institution)
            .FirstOrDefaultAsync(u => u.Id == userId && u.InstitutionId == id);

        // The platform admin may reset institution administrators only, not other users.
        if (user is null || !await userManager.IsInRoleAsync(user, RoleNames.Administrator))
        {
            return ServiceResult<IssuedCredentials>.NotFound();
        }

        var password = await userManager.IssueTemporaryPasswordAsync(user);
        return ServiceResult<IssuedCredentials>.Ok(new IssuedCredentials(
            user.FullName, user.Institution!.Code, user.LoginName!, password, $"/admin/institutions/{id}"));
    }

    private static void Apply(Institution institution, InstitutionProfileInput input)
    {
        institution.Name = input.Name.Trim();
        institution.Address = input.Address?.Trim();
        institution.Phone = input.Phone?.Trim();
        institution.Email = input.Email?.Trim();
        institution.Website = input.Website?.Trim();
        institution.Affiliation = input.Affiliation?.Trim();
        if (input is InstitutionEditInput edit)
        {
            institution.Type = edit.Type;
        }
    }
}
