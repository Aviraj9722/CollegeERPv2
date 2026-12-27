namespace CollegeERP.Models;

// Put this on every entity that belongs to one institution. AppDbContext then limits each read and write
// to the signed-in user's institution, fills in InstitutionId, and records changes in the audit trail.
public interface IInstitutionOwned
{
    Guid Id { get; }
    Guid InstitutionId { get; set; }
}
