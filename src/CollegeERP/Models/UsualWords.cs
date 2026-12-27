namespace CollegeERP.Models;

// Suggestions an administrator can fill in with one click. They are never applied by themselves.
public static class UsualWords
{
    public static readonly IReadOnlyDictionary<InstitutionType, IReadOnlyDictionary<Word, string>> For =
        new Dictionary<InstitutionType, IReadOnlyDictionary<Word, string>>
        {
            [InstitutionType.School] = Words("Stage", "Class", "Division", "Term", "General register number", "Parent"),
            [InstitutionType.JuniorCollege] = Words("Stream", "Class", "Division", "Term", "General register number", "Parent"),
            [InstitutionType.College] = Words("Course", "Year", "Division", "Semester", "Enrolment number", "Guardian"),
            [InstitutionType.Institute] = Words("Course", "Level", "Batch", "Term", "Registration number", "Guardian")
        };

    private static Dictionary<Word, string> Words(
        string programme, string level, string section, string term, string enrolmentNumber, string guardian) => new()
    {
        [Word.Programme] = programme, [Word.Level] = level, [Word.Section] = section, [Word.Term] = term,
        [Word.EnrolmentNumber] = enrolmentNumber, [Word.RollNumber] = "Roll number", [Word.Guardian] = guardian
    };
}
