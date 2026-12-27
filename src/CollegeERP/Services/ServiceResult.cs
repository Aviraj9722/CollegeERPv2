namespace CollegeERP.Services;

// Error is a message for the user. A missing record and another institution's record both give NotFound.
public sealed record ServiceResult<T>(T? Value, string? Error, bool IsNotFound = false) where T : class
{
    public bool Succeeded => Value is not null;

    public static ServiceResult<T> Ok(T value) => new(value, null);
    public static ServiceResult<T> Fail(string error) => new(null, error);
    public static ServiceResult<T> NotFound() => new(null, null, true);
}
