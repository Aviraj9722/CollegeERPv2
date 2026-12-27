using System.Security.Claims;

namespace CollegeERP.Services;

public interface ICurrentInstitution
{
    // The institution of the signed-in user. Never taken from a form or an address.
    Guid Id { get; }
}

public sealed class CurrentInstitution(IHttpContextAccessor accessor) : ICurrentInstitution
{
    public Guid Id => Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(AppClaims.InstitutionId), out var id)
        ? id
        : throw new InvalidOperationException("This action needs a signed-in institution user.");
}
