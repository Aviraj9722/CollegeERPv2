namespace CollegeERP.Services;

public interface ICurrentUser
{
    // Null when nobody is signed in, for example in the setup command.
    string? Id { get; }
}
