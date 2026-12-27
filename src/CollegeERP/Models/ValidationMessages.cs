namespace CollegeERP.Models;

// Every validation attribute needs one of these or its own ErrorMessage: built-in messages are never translated.
// {0} is the translated field name.
public static class ValidationMessages
{
    public const string Required = "The {0} field is required.";
    public const string MaxLength = "The {0} field must have at most {1} characters.";
    public const string Email = "The {0} field is not a valid email address.";
    public const string Phone = "The {0} field is not a valid phone number.";
    public const string Url = "The {0} field must be a full web address that starts with http:// or https://.";
}
