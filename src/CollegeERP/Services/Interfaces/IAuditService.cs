using CollegeERP.Models;

namespace CollegeERP.Services;

public interface IAuditService
{
    // Newest first, and only entries of the signed-in user's institution.
    // Check first that the record itself belongs to that institution.
    Task<IReadOnlyList<HistoryItem>> GetHistoryAsync<TEntity>(string id);
}
