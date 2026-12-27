using System.Security.Claims;

namespace CollegeERP.Services;

public interface ICurrentInstitution
{
    // The institution of the signed-in user. Never taken from a form or an address.
    Guid Id { get; }

    // Null for platform admins and when nobody is signed in.
    Guid? IdOrNull { get; }
}

public sealed class CurrentInstitution(IHttpContextAccessor accessor) : ICurrentInstitution
{
    public Guid Id => IdOrNull ?? throw new InvalidOperationException("This action needs a signed-in institution user.");

    public Guid? IdOrNull =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(AppClaims.InstitutionId), out var id) ? id : null;
}
