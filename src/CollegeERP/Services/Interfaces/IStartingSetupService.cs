using CollegeERP.Models;

namespace CollegeERP.Services;

public interface IStartingSetupService
{
    // What is still needed before students can be admitted.
    Task<SetupPage> GetPageAsync();

    // Adds what the institution does not have yet. Refused once there are students.
    Task<ServiceResult<StartingSetup>> ApplyAsync(string key);
}
