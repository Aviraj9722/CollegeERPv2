using CollegeERP.Models;

namespace CollegeERP.Services;

// Keeps Aadhaar and similar numbers unreadable in the database.
public interface IIdentityNumberProtector
{
    // Stores the number encrypted, with its search hash. An empty number removes both.
    void Set(Student student, Guid institutionId, string? number);

    // The full number. Show it only to an administrator who asks for it, and record that in the audit trail.
    string? Reveal(Student student);

    // Only the last four characters, for normal pages.
    string? Mask(Student student);

    // Finds the same number within one institution. The same number in another institution gives another hash.
    string? Hash(Guid institutionId, string? number);
}
