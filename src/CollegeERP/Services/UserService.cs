using System.Data;
using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Services;

// Every method works only on users of the signed-in administrator's own institution.
public interface IUserService
{
    Task<IReadOnlyList<UserListItem>> GetAllAsync();
    Task<UserEditPage?> GetForEditAsync(string id);
    Task<ServiceResult<IssuedCredentials>> CreateAsync(UserCreateInput input);
    Task<ServiceResult<AppUser>> UpdateAsync(string id, UserEditInput input);
    Task<ServiceResult<AppUser>> SetActiveAsync(string id, bool isActive);
    Task<ServiceResult<IssuedCredentials>> ResetPasswordAsync(string id);
}

public sealed class UserService(AppDbContext db, UserManager<AppUser> userManager, ICurrentInstitution current, IModuleService modules) : IUserService
{
    public Task<IReadOnlyList<UserListItem>> GetAllAsync() => db.GetUserListAsync(current.Id);

    public async Task<UserEditPage?> GetForEditAsync(string id)
    {
        var user = await FindAsync(id);
        if (user is null)
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);
        return new UserEditPage(
            new UserListItem(user.Id, user.LoginName!, user.FullName, [.. roles], user.IsActive, user.MustChangePassword),
            new UserEditInput
            {
                FullName = user.FullName, Email = user.Email, PhoneNumber = user.PhoneNumber, Roles = [.. roles],
                Modules = await db.UserModules.Where(m => m.UserId == id).Select(m => m.Module).ToListAsync()
            });
    }

    public async Task<ServiceResult<IssuedCredentials>> CreateAsync(UserCreateInput input)
    {
        var institution = await db.Institutions.SingleAsync(i => i.Id == current.Id);
        var user = new AppUser
        {
            InstitutionId = institution.Id,
            LoginName = AppUser.NormalizeLoginName(input.LoginName),
            UserName = AppUser.UserNameFor(institution.Id, input.LoginName),
            FullName = input.FullName.Trim(),
            Email = input.Email?.Trim(),
            PhoneNumber = input.PhoneNumber?.Trim(),
            MustChangePassword = true
        };
        if (await userManager.FindByNameAsync(user.UserName) is not null)
        {
            return ServiceResult<IssuedCredentials>.Fail("The login name {0} is already in use.", user.LoginName);
        }

        if (await HasUnavailableModuleAsync(input))
        {
            return ServiceResult<IssuedCredentials>.Fail(ValidationMessages.ChooseModules);
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        var password = Passwords.CreateTemporary();
        (await userManager.CreateAsync(user, password)).ThrowIfFailed();
        (await userManager.AddToRolesAsync(user, input.Roles.Distinct())).ThrowIfFailed();
        await SetModulesAsync(user.Id, input);
        await transaction.CommitAsync();

        return ServiceResult<IssuedCredentials>.Ok(new IssuedCredentials(
            user.FullName, institution.Code, user.LoginName, password, "/institution/users"));
    }

    public async Task<ServiceResult<AppUser>> UpdateAsync(string id, UserEditInput input)
    {
        // Serializable, so two administrators cannot demote each other at the same moment.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var user = await FindAsync(id);
        if (user is null)
        {
            return ServiceResult<AppUser>.NotFound();
        }

        if (!input.Roles.Contains(RoleNames.Administrator) && await IsLastActiveAdministratorAsync(user))
        {
            return LastAdministrator();
        }

        if (await HasUnavailableModuleAsync(input))
        {
            return ServiceResult<AppUser>.Fail(ValidationMessages.ChooseModules);
        }

        user.FullName = input.FullName.Trim();
        user.Email = input.Email?.Trim();
        user.PhoneNumber = input.PhoneNumber?.Trim();
        (await userManager.UpdateAsync(user)).ThrowIfFailed();

        var existing = await userManager.GetRolesAsync(user);
        (await userManager.RemoveFromRolesAsync(user, existing.Except(input.Roles))).ThrowIfFailed();
        (await userManager.AddToRolesAsync(user, input.Roles.Distinct().Except(existing))).ThrowIfFailed();
        await SetModulesAsync(user.Id, input);
        await transaction.CommitAsync();
        return ServiceResult<AppUser>.Ok(user);
    }

    public async Task<ServiceResult<AppUser>> SetActiveAsync(string id, bool isActive)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var user = await FindAsync(id);
        if (user is null)
        {
            return ServiceResult<AppUser>.NotFound();
        }

        if (!isActive && await IsLastActiveAdministratorAsync(user))
        {
            return LastAdministrator();
        }

        user.IsActive = isActive;
        (await userManager.UpdateSecurityStampAsync(user)).ThrowIfFailed();
        await transaction.CommitAsync();
        return ServiceResult<AppUser>.Ok(user);
    }

    public async Task<ServiceResult<IssuedCredentials>> ResetPasswordAsync(string id)
    {
        var user = await FindAsync(id);
        if (user is null)
        {
            return ServiceResult<IssuedCredentials>.NotFound();
        }

        var password = await userManager.IssueTemporaryPasswordAsync(user);
        return ServiceResult<IssuedCredentials>.Ok(new IssuedCredentials(
            user.FullName, user.Institution!.Code, user.LoginName!, password, "/institution/users"));
    }

    private async Task<bool> HasUnavailableModuleAsync(UserEditInput input) =>
        input.Modules.Except(await modules.GetEnabledAsync(current.Id)).Any();

    // Ticks for modules that are off for the institution are kept, because the form does not show them.
    private async Task SetModulesAsync(string userId, UserEditInput input)
    {
        var enabled = await modules.GetEnabledAsync(current.Id);
        var ticked = await db.UserModules.Where(m => m.UserId == userId).ToListAsync();
        db.UserModules.RemoveRange(ticked.Where(m => enabled.Contains(m.Module) && !input.Modules.Contains(m.Module)));
        db.UserModules.AddRange(input.Modules.Distinct().Where(m => ticked.All(t => t.Module != m))
            .Select(m => new UserModule { UserId = userId, Module = m }));
        await db.SaveChangesAsync();
    }

    private static ServiceResult<AppUser> LastAdministrator() => ServiceResult<AppUser>.Fail(
        "This is the only active administrator. Make another user an administrator first.");

    private Task<AppUser?> FindAsync(string id)
    {
        var institutionId = current.Id;
        return db.Users.Include(u => u.Institution)
            .FirstOrDefaultAsync(u => u.Id == id && u.InstitutionId == institutionId);
    }

    private async Task<bool> IsLastActiveAdministratorAsync(AppUser user)
    {
        var activeAdministrators = await (
            from u in db.Users
            join userRole in db.UserRoles on u.Id equals userRole.UserId
            join role in db.Roles on userRole.RoleId equals role.Id
            where u.InstitutionId == user.InstitutionId && u.IsActive && role.Name == RoleNames.Administrator
            select u.Id).ToListAsync();
        return activeAdministrators.Count == 1 && activeAdministrators[0] == user.Id;
    }
}

public static class UserQueries
{
    public static async Task<IReadOnlyList<UserListItem>> GetUserListAsync(this AppDbContext db, Guid institutionId) =>
        await db.Users
            .Where(u => u.InstitutionId == institutionId)
            .OrderBy(u => u.FullName)
            .Select(u => new UserListItem(
                u.Id, u.LoginName!, u.FullName,
                (from userRole in db.UserRoles
                 join role in db.Roles on userRole.RoleId equals role.Id
                 where userRole.UserId == u.Id
                 orderby role.Name
                 select role.Name!).ToList(),
                u.IsActive, u.MustChangePassword))
            .ToListAsync();
}
