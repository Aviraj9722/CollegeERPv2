using CollegeERP.Models;

namespace CollegeERP.Services;

public interface INumberSeriesService
{
    // The saved format, or the usual one when the institution has not set its own.
    Task<NumberSeries> GetAsync(NumberPurpose purpose);
    Task<ServiceResult<NumberSeries>> SetAsync(NumberPurpose purpose, NumberFormatInput input);

    // What the next number would look like, or the reason why the format cannot be used.
    Task<ServiceResult<string>> GetSampleAsync(NumberPurpose purpose, NumberFormatInput input);

    // Saves everything that is waiting in the context together with the next number, so a number is never used twice or lost.
    // isTaken protects against numbers issued under an earlier format.
    Task SaveWithNumberAsync(NumberPurpose purpose, AcademicYear year, Level level, Func<string, Task<bool>> isTaken, Action<string> assign);
}
