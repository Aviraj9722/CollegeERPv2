using System.Reflection;
using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentInstitution institution, ICurrentUser user)
    : IdentityDbContext<AppUser>(options)
{
    public DbSet<Institution> Institutions => Set<Institution>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    public DbSet<InstitutionModule> InstitutionModules => Set<InstitutionModule>();
    public DbSet<UserModule> UserModules => Set<UserModule>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
    public DbSet<AcademicYear> AcademicYears => Set<AcademicYear>();
    public DbSet<CalendarDay> CalendarDays => Set<CalendarDay>();
    public DbSet<TermPattern> TermPatterns => Set<TermPattern>();
    public DbSet<Term> Terms => Set<Term>();
    public DbSet<Programme> Programmes => Set<Programme>();
    public DbSet<Level> Levels => Set<Level>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<InstitutionLabel> InstitutionLabels => Set<InstitutionLabel>();
    public DbSet<LookupValue> LookupValues => Set<LookupValue>();
    public DbSet<CustomField> CustomFields => Set<CustomField>();
    public DbSet<AdmissionFieldSetting> AdmissionFieldSettings => Set<AdmissionFieldSetting>();
    public DbSet<RequiredDocument> RequiredDocuments => Set<RequiredDocument>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudentAddress> StudentAddresses => Set<StudentAddress>();
    public DbSet<StudentGuardian> StudentGuardians => Set<StudentGuardian>();
    public DbSet<StudentReservation> StudentReservations => Set<StudentReservation>();
    public DbSet<PastEducation> PastEducation => Set<PastEducation>();
    public DbSet<StudentCustomValue> StudentCustomValues => Set<StudentCustomValue>();
    public DbSet<StudentDocument> StudentDocuments => Set<StudentDocument>();

    public DbSet<NumberSeries> NumberSeries => Set<NumberSeries>();
    public DbSet<NumberCounter> NumberCounters => Set<NumberCounter>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<SubjectGroup> SubjectGroups => Set<SubjectGroup>();
    public DbSet<SubjectGroupItem> SubjectGroupItems => Set<SubjectGroupItem>();
    public DbSet<Enrolment> Enrolments => Set<Enrolment>();
    public DbSet<PromotionBatch> PromotionBatches => Set<PromotionBatch>();
    public DbSet<EnrolmentSubject> EnrolmentSubjects => Set<EnrolmentSubject>();
    public DbSet<StaffProfile> StaffProfiles => Set<StaffProfile>();
    public DbSet<StaffDocument> StaffDocuments => Set<StaffDocument>();

    private Guid? CurrentInstitutionId => institution.IdOrNull;

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        CheckInstitutions();
        if (ChangeTracker.Entries<AuditEntry>().Any(e => e.State is EntityState.Modified or EntityState.Deleted))
        {
            throw new InvalidOperationException("Audit entries cannot be changed or deleted.");
        }

        var audit = await AuditTrail.CreateEntriesAsync(this, user.Id, cancellationToken);
        AuditEntries.AddRange(audit);
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch
        {
            // Otherwise a second try would record the change twice.
            audit.ForEach(e => Entry(e).State = EntityState.Detached);
            throw;
        }
    }

    // Records that somebody looked at a value that is normally hidden. Saved with the next SaveChangesAsync.
    public void RecordView(Student student, string field) =>
        AuditEntries.Add(AuditTrail.Viewed(student.InstitutionId, user.Id, nameof(Student), student.Id.ToString(), field));

    // Records that somebody took a report out of the application, and with which filters. Saved with the next SaveChangesAsync.
    public void RecordExport(string report, string name, IReadOnlyDictionary<string, string?> filters) =>
        AuditEntries.Add(AuditTrail.Exported(institution.Id, user.Id, report, name, filters));

    // Would skip the checks above.
    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new NotSupportedException("Use SaveChangesAsync.");

    private void CheckInstitutions()
    {
        foreach (var entry in ChangeTracker.Entries<IInstitutionOwned>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
        {
            var property = entry.Property(e => e.InstitutionId);
            if (entry.State == EntityState.Added && property.CurrentValue == Guid.Empty && CurrentInstitutionId is { } current)
            {
                property.CurrentValue = current;
            }

            if (property.CurrentValue != CurrentInstitutionId || (entry.State != EntityState.Added && property.OriginalValue != CurrentInstitutionId))
            {
                throw new InvalidOperationException($"{entry.Metadata.ClrType.Name} does not belong to the signed-in user's institution.");
            }
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration) =>
        // Readable in the database, and safe when the order in the code changes.
        configuration.Properties<Enum>().HaveConversion<string>().HaveMaxLength(30);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Institution>(institution =>
        {
            // Set by the class. EF would otherwise also make up an InstitutionId for records that have it in a key.
            institution.Property(i => i.Id).ValueGeneratedNever();
            institution.HasIndex(i => i.Code).IsUnique();
            // Like Refers below: the institution can only show its own files.
            foreach (var image in new[] { nameof(Institution.LogoFileId), nameof(Institution.StampFileId), nameof(Institution.SignatureFileId) })
            {
                institution.HasOne<StoredFile>().WithMany().HasForeignKey(nameof(Institution.Id), image)
                    .HasPrincipalKey(nameof(StoredFile.InstitutionId), nameof(StoredFile.Id)).OnDelete(DeleteBehavior.Restrict);
            }
        });

        builder.Entity<AppUser>(user =>
        {
            user.HasOne(u => u.Institution).WithMany().HasForeignKey(u => u.InstitutionId).OnDelete(DeleteBehavior.Restrict);
            user.HasIndex(u => new { u.InstitutionId, u.LoginName }).IsUnique();
        });

        builder.Entity<AuditEntry>(entry =>
        {
            entry.HasIndex(e => new { e.InstitutionId, e.Entity, e.EntityId });
            entry.HasQueryFilter(e => e.InstitutionId != null && e.InstitutionId == CurrentInstitutionId);
        });

        builder.Entity<InstitutionModule>(module =>
        {
            module.HasOne<Institution>().WithMany().HasForeignKey(m => m.InstitutionId).OnDelete(DeleteBehavior.Restrict);
            module.HasIndex(m => new { m.InstitutionId, m.Module }).IsUnique();
        });
        builder.Entity<UserModule>(module =>
        {
            module.HasOne<AppUser>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);
            module.HasIndex(m => new { m.InstitutionId, m.UserId, m.Module }).IsUnique();
        });

        builder.Entity<AcademicYear>().HasIndex(y => new { y.InstitutionId, y.Name }).IsUnique();
        builder.Entity<CalendarDay>().HasIndex(d => new { d.InstitutionId, d.AcademicYearId, d.Date }).IsUnique();
        Refers<CalendarDay, AcademicYear>(builder, nameof(CalendarDay.AcademicYearId), nameof(CalendarDay.AcademicYear));
        builder.Entity<TermPattern>().HasIndex(p => new { p.InstitutionId, p.Name }).IsUnique();
        builder.Entity<Term>().HasIndex(t => new { t.InstitutionId, t.AcademicYearId, t.TermPatternId, t.Order }).IsUnique();
        builder.Entity<Programme>().HasIndex(p => new { p.InstitutionId, p.Code }).IsUnique();
        builder.Entity<Level>().HasIndex(l => new { l.InstitutionId, l.ProgrammeId, l.Name }).IsUnique();
        builder.Entity<Section>().HasIndex(s => new { s.InstitutionId, s.AcademicYearId, s.LevelId, s.Name }).IsUnique();
        Refers<Term, AcademicYear>(builder, nameof(Term.AcademicYearId), nameof(Term.AcademicYear));
        Refers<Term, TermPattern>(builder, nameof(Term.TermPatternId), nameof(Term.TermPattern));
        Refers<Programme, TermPattern>(builder, nameof(Programme.TermPatternId), nameof(Programme.TermPattern));
        Refers<Level, Programme>(builder, nameof(Level.ProgrammeId), nameof(Level.Programme), nameof(Programme.Levels));
        Refers<Section, AcademicYear>(builder, nameof(Section.AcademicYearId), nameof(Section.AcademicYear));
        Refers<Section, Level>(builder, nameof(Section.LevelId), nameof(Section.Level));

        builder.Entity<InstitutionLabel>().HasIndex(l => new { l.InstitutionId, l.Word }).IsUnique();
        builder.Entity<LookupValue>().HasIndex(v => new { v.InstitutionId, v.List, v.Value }).IsUnique();
        builder.Entity<CustomField>().HasIndex(f => new { f.InstitutionId, f.Label }).IsUnique();
        builder.Entity<AdmissionFieldSetting>().HasIndex(s => new { s.InstitutionId, s.Field }).IsUnique();
        builder.Entity<RequiredDocument>()
            .HasIndex(d => new { d.InstitutionId, d.DocumentType, d.ProgrammeId, d.Category }).IsUnique().HasFilter(null);
        Refers<RequiredDocument, Programme>(builder, nameof(RequiredDocument.ProgrammeId), nameof(RequiredDocument.Programme));

        builder.Entity<Student>(student =>
        {
            student.HasIndex(s => new { s.InstitutionId, s.DateOfBirth });
            student.HasIndex(s => new { s.InstitutionId, s.Mobile });
            student.HasIndex(s => new { s.InstitutionId, s.IdentityNumberHash });
            student.HasIndex(s => new { s.InstitutionId, s.EnrolmentNumber }).IsUnique().HasFilter("[EnrolmentNumber] IS NOT NULL");
            student.Ignore(s => s.FullName);
        });
        builder.Entity<StudentAddress>().HasIndex(a => new { a.InstitutionId, a.StudentId, a.AddressKind }).IsUnique();
        builder.Entity<StudentGuardian>().HasIndex(g => new { g.InstitutionId, g.Mobile });
        builder.Entity<StudentReservation>().HasIndex(r => new { r.InstitutionId, r.StudentId, r.Reservation }).IsUnique();
        builder.Entity<StudentCustomValue>().HasIndex(v => new { v.InstitutionId, v.StudentId, v.CustomFieldId }).IsUnique();
        Refers<Student, AcademicYear>(builder, nameof(Student.AdmissionYearId), nameof(Student.AdmissionYear));
        Refers<Student, Level>(builder, nameof(Student.LevelId), nameof(Student.Level));
        Refers<Student, StoredFile>(builder, nameof(Student.PhotoFileId));
        Refers<Student, StoredFile>(builder, nameof(Student.SignatureFileId));
        Refers<StudentAddress, Student>(builder, nameof(IStudentOwned.StudentId), null, nameof(Student.Addresses));
        Refers<StudentGuardian, Student>(builder, nameof(IStudentOwned.StudentId), null, nameof(Student.Guardians));
        Refers<StudentReservation, Student>(builder, nameof(IStudentOwned.StudentId), null, nameof(Student.Reservations));
        Refers<PastEducation, Student>(builder, nameof(IStudentOwned.StudentId), null, nameof(Student.PastEducation));
        Refers<StudentCustomValue, Student>(builder, nameof(IStudentOwned.StudentId), null, nameof(Student.CustomValues));
        Refers<StudentCustomValue, CustomField>(builder, nameof(StudentCustomValue.CustomFieldId), nameof(StudentCustomValue.CustomField));
        Refers<StudentDocument, Student>(builder, nameof(IStudentOwned.StudentId), null, nameof(Student.Documents));
        Refers<StudentDocument, StoredFile>(builder, nameof(StudentDocument.FileId), nameof(StudentDocument.File));

        builder.Entity<NumberSeries>().HasIndex(s => new { s.InstitutionId, s.Purpose }).IsUnique();
        builder.Entity<NumberCounter>().HasIndex(c => new { c.InstitutionId, c.Purpose, c.Period }).IsUnique();
        builder.Entity<Subject>().HasIndex(s => new { s.InstitutionId, s.Code }).IsUnique();
        builder.Entity<SubjectGroup>().HasIndex(g => new { g.InstitutionId, g.AcademicYearId, g.LevelId, g.Name }).IsUnique();
        builder.Entity<SubjectGroupItem>().HasIndex(i => new { i.InstitutionId, i.SubjectGroupId, i.SubjectId }).IsUnique();
        Refers<SubjectGroup, AcademicYear>(builder, nameof(SubjectGroup.AcademicYearId), nameof(SubjectGroup.AcademicYear));
        Refers<SubjectGroup, Level>(builder, nameof(SubjectGroup.LevelId), nameof(SubjectGroup.Level));
        Refers<SubjectGroupItem, SubjectGroup>(builder, nameof(SubjectGroupItem.SubjectGroupId), null, nameof(SubjectGroup.Items));
        Refers<SubjectGroupItem, Subject>(builder, nameof(SubjectGroupItem.SubjectId), nameof(SubjectGroupItem.Subject));

        builder.Entity<Enrolment>(enrolment =>
        {
            enrolment.HasIndex(e => new { e.InstitutionId, e.StudentId, e.AcademicYearId, e.ProgrammeId }).IsUnique();
            enrolment.HasIndex(e => new { e.InstitutionId, e.AcademicYearId, e.LevelId, e.SectionId, e.RollNumber }).IsUnique()
                // The number of a student who left stays in the history, and may be given again.
                .HasFilter("[RollNumber] IS NOT NULL AND [Outcome] <> 'Left'");
        });
        builder.Entity<EnrolmentSubject>().HasIndex(s => new { s.InstitutionId, s.EnrolmentId, s.SubjectId }).IsUnique();
        Refers<Enrolment, Student>(builder, nameof(IStudentOwned.StudentId), nameof(Enrolment.Student), nameof(Student.Enrolments));
        Refers<Enrolment, AcademicYear>(builder, nameof(Enrolment.AcademicYearId), nameof(Enrolment.AcademicYear));
        Refers<Enrolment, Programme>(builder, nameof(Enrolment.ProgrammeId));
        Refers<Enrolment, Level>(builder, nameof(Enrolment.LevelId), nameof(Enrolment.Level));
        Refers<Enrolment, Section>(builder, nameof(Enrolment.SectionId), nameof(Enrolment.Section));
        Refers<Enrolment, SubjectGroup>(builder, nameof(Enrolment.SubjectGroupId), nameof(Enrolment.SubjectGroup));
        Refers<Enrolment, PromotionBatch>(builder, nameof(Enrolment.OutcomeBatchId));
        Refers<Enrolment, PromotionBatch>(builder, nameof(Enrolment.CreatedBatchId));
        Refers<PromotionBatch, AcademicYear>(builder, nameof(PromotionBatch.FromYearId), nameof(PromotionBatch.FromYear));
        Refers<PromotionBatch, AcademicYear>(builder, nameof(PromotionBatch.ToYearId), nameof(PromotionBatch.ToYear));
        Refers<PromotionBatch, Level>(builder, nameof(PromotionBatch.LevelId), nameof(PromotionBatch.Level));
        Refers<PromotionBatch, Section>(builder, nameof(PromotionBatch.SectionId), nameof(PromotionBatch.Section));
        Refers<EnrolmentSubject, Student>(builder, nameof(IStudentOwned.StudentId));
        Refers<EnrolmentSubject, Enrolment>(builder, nameof(EnrolmentSubject.EnrolmentId), null, nameof(Enrolment.Subjects));
        Refers<EnrolmentSubject, Subject>(builder, nameof(EnrolmentSubject.SubjectId), nameof(EnrolmentSubject.Subject));

        builder.Entity<StaffProfile>(staff =>
        {
            staff.HasOne<AppUser>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Restrict);
            staff.HasIndex(s => new { s.InstitutionId, s.UserId }).IsUnique().HasFilter("[UserId] IS NOT NULL");
            staff.HasIndex(s => new { s.InstitutionId, s.EmployeeNo }).IsUnique().HasFilter("[EmployeeNo] IS NOT NULL");
        });
        Refers<StaffDocument, StaffProfile>(builder, nameof(StaffDocument.StaffProfileId));
        Refers<StaffDocument, StoredFile>(builder, nameof(StaffDocument.FileId), nameof(StaffDocument.File));

        foreach (var type in builder.Model.GetEntityTypes().Select(t => t.ClrType).Where(typeof(IInstitutionOwned).IsAssignableFrom).ToList())
        {
            typeof(AppDbContext).GetMethod(nameof(LimitToInstitution), BindingFlags.Instance | BindingFlags.NonPublic)!
                .MakeGenericMethod(type).Invoke(this, [builder]);
        }

        builder.Entity<IdentityRole>().HasData(
            Role("5b0a4f0e-6a0b-4d55-8d5c-0d7f3a1c0001", RoleNames.PlatformAdmin),
            Role("5b0a4f0e-6a0b-4d55-8d5c-0d7f3a1c0002", RoleNames.Administrator),
            Role("5b0a4f0e-6a0b-4d55-8d5c-0d7f3a1c0003", RoleNames.Accountant),
            Role("5b0a4f0e-6a0b-4d55-8d5c-0d7f3a1c0004", RoleNames.Staff));
    }

    private void LimitToInstitution<TEntity>(ModelBuilder builder) where TEntity : class, IInstitutionOwned =>
        builder.Entity<TEntity>(entity =>
        {
            // Set by the class, so a new part added to a tracked record is recognised as new.
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.HasQueryFilter(e => e.InstitutionId == CurrentInstitutionId);
            entity.HasOne<Institution>().WithMany().HasForeignKey(e => e.InstitutionId).OnDelete(DeleteBehavior.Restrict);
            // Puts the institution in the WHERE of every update and delete, so a forged object cannot reach another one's row.
            entity.Property(e => e.InstitutionId).IsConcurrencyToken();
        });

    // The key includes the institution, so the database refuses a link to another institution's record.
    private static void Refers<TFrom, TTo>(ModelBuilder builder, string key, string? from = null, string? to = null)
        where TFrom : class, IInstitutionOwned where TTo : class, IInstitutionOwned =>
        builder.Entity<TFrom>().HasOne<TTo>(from).WithMany(to)
            .HasForeignKey(nameof(IInstitutionOwned.InstitutionId), key)
            .HasPrincipalKey(nameof(IInstitutionOwned.InstitutionId), nameof(IInstitutionOwned.Id))
            .OnDelete(DeleteBehavior.Restrict);

    private static IdentityRole Role(string id, string name) =>
        new(name) { Id = id, NormalizedName = name.ToUpperInvariant(), ConcurrencyStamp = id };
}
