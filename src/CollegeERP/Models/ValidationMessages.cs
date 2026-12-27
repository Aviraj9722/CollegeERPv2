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
    public const string Range = "{0} must be between {1} and {2}.";
    public const string Unreadable = "The value is not valid for {0}.";
    public const string ChooseFromList = "Choose a value for {0} from the list.";

    // For services. {0} is the name of the record.
    public const string AlreadyExists = "{0} already exists.";
    public const string InUse = "{0} is in use, so it cannot be deleted. Make it inactive instead.";
    public const string ChooseModules = "Choose modules from the list.";
    public const string SectionFull = "{0} is full: it has {1} students and a capacity of {2}.";
    public const string SectionWouldBeFull = "{0} would have {1} students, but its capacity is {2}.";
    public const string ClassChanged = "The class has changed since you opened this page. Nothing was saved. Check the list again.";
    public const string HasLaterRecords = "This cannot be undone any more, because later records depend on it.";
    public const string RollNumberTaken = "The roll number {0} is already used in this class.";
    public const string YearClosed = "The academic year {0} is closed. Reopen it before making changes.";
}
