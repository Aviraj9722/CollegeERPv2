using System.ComponentModel.DataAnnotations;

namespace CollegeERP.Models;

// The content is on disk under the ID, outside the web folder. Serve it only through the page of the record it belongs to.
public sealed class StoredFile : IInstitutionOwned
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid InstitutionId { get; set; }
    [MaxLength(255)] public required string FileName { get; set; }
    [MaxLength(100)] public required string ContentType { get; init; }
    public long Size { get; init; }
    [MaxLength(450)] public string? CreatedBy { get; init; }
    public DateTime CreatedUtc { get; init; } = DateTime.UtcNow;
}
