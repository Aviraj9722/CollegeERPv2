using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Services;

public sealed class ModuleService(AppDbContext db, ICurrentInstitution current, ICurrentUser user, IHttpContextAccessor accessor) : IModuleService
{
    private IReadOnlyList<Module>? _open;

    public async Task<IReadOnlyList<Module>> GetOpenAsync()
    {
        if (_open is not null)
        {
            return _open;
        }

        var person = accessor.HttpContext?.User;
        if (current.IdOrNull is not { } institutionId || person is null)
        {
            return _open = [];
        }

        var enabled = await GetEnabledAsync(institutionId);
        if (person.IsInRole(RoleNames.Administrator))
        {
            return _open = enabled;
        }

        if (!person.IsInRole(RoleNames.Staff))
        {
            return _open = [];
        }

        var ticked = await db.UserModules.Where(m => m.UserId == user.Id).Select(m => m.Module).ToListAsync();
        return _open = enabled.Intersect(ticked).ToList();
    }

    public async Task<IReadOnlyList<Module>> GetEnabledAsync(Guid institutionId)
    {
        var enabled = await db.InstitutionModules.Where(m => m.InstitutionId == institutionId && m.IsEnabled).Select(m => m.Module).ToListAsync();
        return Modules.Built.Intersect(enabled).ToList();
    }

    public async Task<ServiceResult<Institution>> SetEnabledAsync(Guid institutionId, IReadOnlyCollection<Module> modules)
    {
        if (await db.Institutions.FirstOrDefaultAsync(i => i.Id == institutionId) is not { } institution)
        {
            return ServiceResult<Institution>.NotFound();
        }

        if (modules.Except(Modules.Built).Any())
        {
            return ServiceResult<Institution>.Fail("This module is not available yet.");
        }

        var rows = await db.InstitutionModules.Where(m => m.InstitutionId == institutionId).ToListAsync();
        foreach (var module in Modules.Built)
        {
            var row = rows.FirstOrDefault(r => r.Module == module);
            if (row is not null)
            {
                row.IsEnabled = modules.Contains(module);
            }
            else if (modules.Contains(module))
            {
                db.InstitutionModules.Add(new InstitutionModule { InstitutionId = institutionId, Module = module, IsEnabled = true });
            }
        }

        await db.SaveChangesAsync();
        return ServiceResult<Institution>.Ok(institution);
    }
}

// Refuses everyone who may not open the module. Put it on the controller of the module.
[AttributeUsage(AttributeTargets.Class)]
public sealed class RequiresModuleAttribute(Module module) : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var services = context.HttpContext.RequestServices;
        var modules = services.GetRequiredService<IModuleService>();
        if ((await modules.GetOpenAsync()).Contains(module))
        {
            return;
        }

        var institution = services.GetRequiredService<ICurrentInstitution>().IdOrNull;
        if (institution is null || !context.HttpContext.User.IsInRole(RoleNames.Accountant) ||
            !context.ActionDescriptor.EndpointMetadata.OfType<AllowAccountantAttribute>().Any() ||
            !(await modules.GetEnabledAsync(institution.Value)).Contains(module))
        {
            context.Result = new ForbidResult();
        }
    }
}

// Also lets accountants open this page, when the module is on for their institution.
[AttributeUsage(AttributeTargets.Method)]
public sealed class AllowAccountantAttribute : Attribute;
