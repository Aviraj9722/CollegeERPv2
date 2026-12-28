using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using CollegeERP.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace CollegeERP.Data;

public static class AuditTrail
{
    public const string Hidden = "***";
    public const string Roles = "Roles";
    public const string Modules = "Modules";

    // Recorded as changed, but the value is never written. Add every secret or full identity number here.
    private static readonly HashSet<string> Masked = [nameof(AppUser.PasswordHash), nameof(Student.EncryptedIdentityNumber)];

    // Internal values that say nothing to a reader.
    private static readonly HashSet<string> Skipped =
    [
        nameof(AppUser.Id), nameof(AppUser.InstitutionId), nameof(AppUser.CreatedUtc), nameof(AppUser.UserName),
        nameof(AppUser.NormalizedUserName), nameof(AppUser.NormalizedEmail), nameof(AppUser.EmailConfirmed),
        nameof(AppUser.PhoneNumberConfirmed), nameof(AppUser.TwoFactorEnabled), nameof(AppUser.SecurityStamp),
        nameof(AppUser.ConcurrencyStamp), nameof(AppUser.LockoutEnabled), nameof(AppUser.LockoutEnd),
        nameof(AppUser.AccessFailedCount), nameof(Student.IdentityNumberHash), nameof(IStudentOwned.StudentId),
        nameof(StoredFile.CreatedBy),
        nameof(EnrolmentSubject.EnrolmentId), nameof(NumberCounter.Period), nameof(NumberCounter.LastNumber),
        nameof(Enrolment.OutcomeBatchId), nameof(Enrolment.CreatedBatchId)
    ];

    // The name shown for each recorded field. Every one needs a translation.
    public static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>
    {
        [nameof(AppUser.FullName)] = "Full name",
        [nameof(AppUser.LoginName)] = "Login name",
        [nameof(AppUser.Email)] = "Email",
        [nameof(AppUser.PhoneNumber)] = "Contact number",
        [nameof(AppUser.PasswordHash)] = "Password",
        [nameof(AppUser.MustChangePassword)] = "Must change password",
        [nameof(AppUser.IsActive)] = "Status",
        [Roles] = "Roles",
        [Modules] = "Modules",
        [nameof(Institution.Code)] = "Institution code",
        [nameof(Institution.Name)] = "Name",
        [nameof(Institution.Type)] = "Type",
        [nameof(Institution.Address)] = "Address",
        [nameof(Institution.Phone)] = "Phone",
        [nameof(Institution.Website)] = "Website",
        [nameof(Institution.Affiliation)] = "Affiliation details",
        [nameof(Student.Status)] = "Status",
        [nameof(Student.CancelReason)] = "Reason for cancelling",
        [nameof(Student.FirstName)] = "First name",
        [nameof(Student.MiddleName)] = "Middle name",
        [nameof(Student.LastName)] = "Last name",
        [nameof(Student.RegionalName)] = "Name in regional language",
        [nameof(Student.DateOfBirth)] = "Date of birth",
        [nameof(Student.Gender)] = "Gender",
        [nameof(Student.Mobile)] = "Mobile number",
        [nameof(Student.Category)] = "Category",
        [nameof(Student.Religion)] = "Religion",
        [nameof(Student.Caste)] = "Caste",
        [nameof(Student.EncryptedIdentityNumber)] = "Identity number",
        [nameof(StudentAddress.AddressKind)] = "Address type",
        [nameof(StudentAddress.AddressLines)] = "Address",
        [nameof(StudentAddress.VillageOrCity)] = "Village or city",
        [nameof(StudentAddress.Taluka)] = "Taluka",
        [nameof(StudentAddress.District)] = "District",
        [nameof(StudentAddress.State)] = "State",
        [nameof(StudentAddress.PinCode)] = "PIN code",
        [nameof(StudentGuardian.Relation)] = "Relation",
        [nameof(StudentGuardian.Occupation)] = "Occupation",
        [nameof(StudentGuardian.AnnualIncome)] = "Annual income",
        [nameof(StudentGuardian.IsMainContact)] = "Main contact",
        [nameof(StudentReservation.Reservation)] = "Social reservation",
        [nameof(PastEducation.Exam)] = "Exam",
        [nameof(PastEducation.BoardOrUniversity)] = "Board or university",
        [nameof(PastEducation.PreviousInstitution)] = "Previous school or college",
        [nameof(PastEducation.PassingMonth)] = "Month of passing",
        [nameof(PastEducation.PassingYear)] = "Year of passing",
        [nameof(PastEducation.SeatNumber)] = "Seat number",
        [nameof(PastEducation.Marks)] = "Marks",
        [nameof(PastEducation.MaximumMarks)] = "Maximum marks",
        [nameof(PastEducation.Grade)] = "Grade",
        [nameof(Student.AdmissionYearId)] = "Academic year",
        [nameof(Student.LevelId)] = "Level",
        [nameof(Student.HusbandName)] = "Husband's name",
        [nameof(Student.BloodGroup)] = "Blood group",
        [nameof(Student.PhotoFileId)] = "Photo",
        [nameof(Student.SignatureFileId)] = "Signature",
        [nameof(StudentCustomValue.CustomFieldId)] = "Extra field",
        [nameof(StudentCustomValue.Value)] = "Value",
        [nameof(StudentDocument.DocumentType)] = "Document type",
        [nameof(StudentDocument.FileId)] = "File",
        [nameof(StudentDocument.VerifiedBy)] = "Verified by",
        [nameof(StudentDocument.VerifiedUtc)] = "Verified on",
        [nameof(StudentDocument.ReplacedUtc)] = "Replaced on",
        [nameof(StoredFile.FileName)] = "File name",
        [nameof(StoredFile.ContentType)] = "File type",
        [nameof(StoredFile.Size)] = "Size",
        [nameof(AcademicYear.StartDate)] = "Start date",
        [nameof(AcademicYear.EndDate)] = "End date",
        [nameof(AcademicYear.IsCurrent)] = "Current year",
        [nameof(AcademicYear.IsClosed)] = "Closed",
        [nameof(AcademicYear.ReopenReason)] = "Reason for reopening",
        [nameof(AcademicYear.WorkingDays)] = "Working days",
        [nameof(CalendarDay.Date)] = "Date",
        [nameof(CalendarDay.DayKind)] = "Kind",
        [nameof(CalendarDay.Description)] = "Description",
        [nameof(TermPattern.TermCount)] = "Number of terms",
        [nameof(Term.AcademicYearId)] = "Academic year",
        [nameof(Term.TermPatternId)] = "Term pattern",
        [nameof(Term.Order)] = "Order",
        [nameof(Level.ProgrammeId)] = "Programme",
        [nameof(Level.IsFinal)] = "Final level",
        [nameof(Section.Capacity)] = "Capacity",
        [nameof(InstitutionLabel.Word)] = "Word",
        [nameof(InstitutionLabel.Text)] = "Text",
        [nameof(LookupValue.List)] = "List",
        [nameof(CustomField.Label)] = "Field name",
        [nameof(CustomField.Kind)] = "Kind",
        [nameof(CustomField.IsRequired)] = "Required",
        [nameof(CustomField.Options)] = "Choices",
        [nameof(AdmissionFieldSetting.Field)] = "Field",
        [nameof(AdmissionFieldSetting.Rule)] = "Rule",
        [nameof(Student.EnrolmentNumber)] = "Enrolment number",
        [nameof(Enrolment.SectionId)] = "Section",
        [nameof(Enrolment.RollNumber)] = "Roll number",
        [nameof(Enrolment.FormNumber)] = "Form number",
        [nameof(Enrolment.UniversityNumber)] = "University or board number",
        [nameof(Enrolment.AdmissionDate)] = "Admission date",
        [nameof(Enrolment.SubjectGroupId)] = "Subject group",
        [nameof(Enrolment.Outcome)] = "Outcome",
        [nameof(Student.LeavingDate)] = "Date of leaving or completing",
        [nameof(Student.LeavingReason)] = "Reason for leaving",
        [nameof(PromotionBatch.FromYearId)] = "From year",
        [nameof(PromotionBatch.ToYearId)] = "To year",
        [nameof(PromotionBatch.MadeBy)] = "Made by",
        [nameof(PromotionBatch.MadeUtc)] = "Made on",
        [nameof(EnrolmentSubject.SubjectId)] = "Subject",
        [nameof(EnrolmentSubject.IsOptional)] = "Optional",
        [nameof(SubjectGroup.ChooseMin)] = "Fewest optional subjects",
        [nameof(SubjectGroup.ChooseMax)] = "Most optional subjects",
        [nameof(SubjectGroupItem.IsCompulsory)] = "Compulsory",
        [nameof(NumberSeries.Purpose)] = "Kind",
        [nameof(NumberSeries.Pattern)] = "Format",
        [nameof(NumberSeries.Digits)] = "Digits of the running number",
        [nameof(NumberSeries.StartNumber)] = "First number",
        [nameof(NumberSeries.ResetRule)] = "Start again from the first number",
        [nameof(UserModule.UserId)] = "User",
        [nameof(UserModule.Module)] = "Module",
        [nameof(Institution.LogoFileId)] = "Logo",
        [nameof(Institution.StampFileId)] = "Stamp",
        [nameof(StaffProfile.EmployeeNo)] = "Employee number",
        [nameof(StaffProfile.Designation)] = "Designation",
        [nameof(StaffDocument.StaffProfileId)] = "Staff member",
        [nameof(ExportFormat)] = "File type",
        [nameof(CategoryGrouping)] = "Group by"
    };

    // Parts of a student are recorded in the history of the student, with the part before the field: StudentGuardian.Name.
    public static readonly IReadOnlyDictionary<string, string> Parts = new Dictionary<string, string>
    {
        [nameof(StudentAddress)] = "Address",
        [nameof(StudentGuardian)] = "Guardian",
        [nameof(StudentReservation)] = "Social reservation",
        [nameof(PastEducation)] = "Past education",
        [nameof(StudentCustomValue)] = "Extra field",
        [nameof(StudentDocument)] = "Document",
        [nameof(Enrolment)] = "Enrolment",
        [nameof(EnrolmentSubject)] = "Subject"
    };

    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    public static IReadOnlyDictionary<string, AuditChange> Read(string changes) =>
        JsonSerializer.Deserialize<Dictionary<string, AuditChange>>(changes, Json)!;

    public static bool IsRecorded(string field) => !Skipped.Contains(field);

    public static async Task<List<AuditEntry>> CreateEntriesAsync(AppDbContext db, string? actorId, CancellationToken cancellationToken)
    {
        var tracked = db.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList();
        var entries = new List<AuditEntry>();
        foreach (var entry in tracked)
        {
            if (entry.Entity is IStudentOwned part)
            {
                var partChanges = Changes(entry).ToDictionary(c => $"{entry.Metadata.ClrType.Name}.{c.Key}", c => c.Value);
                if (partChanges.Count > 0)
                {
                    entries.Add(Create(part.InstitutionId, actorId, AuditAction.Updated, nameof(Student), part.StudentId.ToString(), partChanges));
                }

                continue;
            }

            var (institutionId, id) = entry.Entity switch
            {
                UserModule => (null, null),
                // Changes with every number. The number itself is in the history of its record.
                NumberCounter => (null, null),
                Institution i => (i.Id, i.Id.ToString()),
                AppUser u => (u.InstitutionId, u.Id),
                IInstitutionOwned o => ((Guid?)o.InstitutionId, o.Id.ToString()),
                _ => (null, null)
            };
            if (id is null)
            {
                continue;
            }

            var changes = Changes(entry);
            if (changes.Count > 0)
            {
                entries.Add(Create(institutionId, actorId, Action(entry, changes), entry.Metadata.ClrType.Name, id, changes));
            }
        }

        entries.AddRange(ModuleEntries(tracked, actorId));
        entries.AddRange(await RoleEntriesAsync(db, tracked, actorId, cancellationToken));
        return entries;
    }

    private static Dictionary<string, AuditChange> Changes(EntityEntry entry)
    {
        var changes = new Dictionary<string, AuditChange>();
        foreach (var property in entry.Properties.Where(p => IsRecorded(p.Metadata.Name)))
        {
            // Compares the values, because UserManager marks every field as modified.
            var old = entry.State == EntityState.Added ? null : Text(property.OriginalValue);
            var current = entry.State == EntityState.Deleted ? null : Text(property.CurrentValue);
            if (old != current)
            {
                var masked = Masked.Contains(property.Metadata.Name);
                changes[property.Metadata.Name] = masked
                    ? new AuditChange(old is null ? null : Hidden, current is null ? null : Hidden)
                    : new AuditChange(old, current);
            }
        }

        return changes;
    }

    private static AuditAction Action(EntityEntry entry, Dictionary<string, AuditChange> changes) => entry.State switch
    {
        EntityState.Added => AuditAction.Created,
        EntityState.Deleted => AuditAction.Deleted,
        _ when changes.TryGetValue(nameof(AppUser.IsActive), out var active) =>
            active.New == bool.TrueString ? AuditAction.Activated : AuditAction.Deactivated,
        _ when changes.ContainsKey(nameof(AppUser.PasswordHash)) => AuditAction.PasswordChanged,
        _ => AuditAction.Updated
    };

    // Modules are kept in separate tables, but belong to the history of the institution or the user.
    private static IEnumerable<AuditEntry> ModuleEntries(List<EntityEntry> tracked, string? actorId)
    {
        static string? Names(IEnumerable<Module> modules) => Text(string.Join(",", modules.Order()));

        foreach (var group in tracked.Where(e => e.Entity is InstitutionModule).GroupBy(e => ((InstitutionModule)e.Entity).InstitutionId))
        {
            var modules = group.Select(e => (InstitutionModule)e.Entity).ToList();
            yield return Create(group.Key, actorId, AuditAction.Updated, nameof(Institution), group.Key.ToString(), new()
            {
                [Modules] = new(Names(modules.Where(m => !m.IsEnabled).Select(m => m.Module)), Names(modules.Where(m => m.IsEnabled).Select(m => m.Module)))
            });
        }

        foreach (var group in tracked.Where(e => e.Entity is UserModule).GroupBy(e => ((UserModule)e.Entity).UserId))
        {
            string? InState(EntityState state) => Names(group.Where(e => e.State == state).Select(e => ((UserModule)e.Entity).Module));
            yield return Create(((UserModule)group.First().Entity).InstitutionId, actorId, AuditAction.Updated, nameof(AppUser), group.Key,
                new() { [Modules] = new(InState(EntityState.Deleted), InState(EntityState.Added)) });
        }
    }

    public static AuditEntry Viewed(Guid institutionId, string? actorId, string entity, string id, string field) =>
        Create(institutionId, actorId, AuditAction.Viewed, entity, id, new() { [field] = new(Hidden, Hidden) });

    public static AuditEntry Exported(Guid institutionId, string? actorId, string report, string name, IReadOnlyDictionary<string, string?> filters) =>
        Create(institutionId, actorId, AuditAction.Exported, report, name,
            filters.Where(f => f.Value is not null).ToDictionary(f => f.Key, f => new AuditChange(null, f.Value)));

    // Roles are kept in a separate table, but belong to the history of the user.
    private static async Task<List<AuditEntry>> RoleEntriesAsync(
        AppDbContext db, List<EntityEntry> tracked, string? actorId, CancellationToken cancellationToken)
    {
        var entries = new List<AuditEntry>();
        var users = tracked.Where(e => e.Entity is IdentityUserRole<string>)
            .GroupBy(e => ((IdentityUserRole<string>)e.Entity).UserId).ToList();
        if (users.Count == 0)
        {
            return entries;
        }

        var names = await db.Roles.ToDictionaryAsync(r => r.Id, r => r.Name!, cancellationToken);
        foreach (var user in users)
        {
            string? Names(EntityState state)
            {
                var roles = user.Where(e => e.State == state).Select(e => names[((IdentityUserRole<string>)e.Entity).RoleId]).Order().ToList();
                return roles.Count == 0 ? null : string.Join(",", roles);
            }

            var owner = await db.Users.FindAsync([user.Key], cancellationToken);
            entries.Add(Create(owner!.InstitutionId, actorId, AuditAction.Updated, nameof(AppUser), user.Key,
                new Dictionary<string, AuditChange> { [Roles] = new(Names(EntityState.Deleted), Names(EntityState.Added)) }));
        }

        return entries;
    }

    private static AuditEntry Create(Guid? institutionId, string? actorId, AuditAction action, string entity, string id,
        Dictionary<string, AuditChange> changes) => new()
    {
        InstitutionId = institutionId, ActorId = actorId, Action = action, Entity = entity, EntityId = id,
        Changes = JsonSerializer.Serialize(changes, Json)
    };

    private static string? Text(object? value)
    {
        var text = value switch
        {
            // Year first, so day and month cannot be confused.
            DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTime time => time.ToString("O", CultureInfo.InvariantCulture),
            // 450 and 450.00 are the same value.
            decimal number => number.ToString("G29", CultureInfo.InvariantCulture),
            _ => Convert.ToString(value, CultureInfo.InvariantCulture)
        };
        return string.IsNullOrEmpty(text) ? null : text;
    }
}
