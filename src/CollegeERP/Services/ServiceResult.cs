namespace CollegeERP.Services;

// Error is an English message for the user, which the controller translates. Its values are kept apart in ErrorValues.
// A missing record and another institution's record both give NotFound.
public sealed record ServiceResult<T>(T? Value, string? Error, bool IsNotFound = false) where T : class
{
    public object[] ErrorValues { get; private init; } = [];
    public bool Succeeded => Value is not null;

    public static ServiceResult<T> Ok(T value) => new(value, null);
    public static ServiceResult<T> Fail(string error, params object[] values) => new(null, error) { ErrorValues = values };
    public static ServiceResult<T> NotFound() => new(null, null, true);
}
