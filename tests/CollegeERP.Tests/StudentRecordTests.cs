using CollegeERP.Data;
using CollegeERP.Models;
using CollegeERP.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Tests;

public sealed class StudentRecordTests : IAsyncLifetime
{
    private const string Number = "4821 7730 9156";

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Guid _a = Guid.NewGuid();
    private readonly Guid _b = Guid.NewGuid();
    private readonly StoredFile _file = NewFile();
    private readonly CustomField _field = new() { Label = "Route" };
    private readonly AcademicYear _year = new() { Name = "2026-27" };
    private readonly TermPattern _pattern = new() { Name = "Semester", TermCount = 2 };
    private readonly Subject _subject = new() { Name = "English", Code = "ENG" };
    private Programme _programme = null!;
    private Level _level = null!;
    private readonly IdentityNumberProtector _numbers = new(Convert.ToBase64String(new byte[32]));

    public async Task InitializeAsync()
    {
        _connection.Open();
        await using var db = Open(null);
        await db.Database.EnsureCreatedAsync();
        db.Institutions.AddRange(
            new Institution { Id = _a, Code = "AAA", Name = "A" }, new Institution { Id = _b, Code = "BBB", Name = "B" });
        db.Users.Add(new AppUser { Id = "user", FullName = "User" });
        await db.SaveChangesAsync();

        await using var own = Open(_a);
        _programme = new Programme { Name = "BA", Code = "BA", TermPatternId = _pattern.Id };
        _level = new Level { Name = "First", ProgrammeId = _programme.Id };
        own.AddRange(_file, _field, _year, _pattern, _programme, _level, _subject);
        await own.SaveChangesAsync();
    }

    public Task DisposeAsync() => _connection.DisposeAsync().AsTask();

    [Fact]
    public Task Students_are_limited_to_their_institution() =>
        InstitutionIsolation.VerifyAsync(Open, _a, _b, () => new Student { FirstName = "Asha" }, s => s.FirstName = "Usha");

    [Fact]
    public Task Addresses_are_limited_to_their_institution() =>
        VerifyPartAsync(id => new StudentAddress { StudentId = id }, a => a.District = "Pune");

    [Fact]
    public Task Guardians_are_limited_to_their_institution() =>
        VerifyPartAsync(id => new StudentGuardian { StudentId = id, Name = "Ravi" }, g => g.Name = "Sunil");

    [Fact]
    public Task Reservations_are_limited_to_their_institution() =>
        VerifyPartAsync(id => new StudentReservation { StudentId = id, Reservation = "First" }, r => r.Reservation = "Second");

    [Fact]
    public Task Past_education_is_limited_to_its_institution() =>
        VerifyPartAsync(id => new PastEducation { StudentId = id, Exam = "10th" }, e => e.Exam = "12th");

    [Fact]
    public Task Documents_are_limited_to_their_institution() =>
        VerifyPartAsync(id => new StudentDocument { StudentId = id, DocumentType = "Mark sheet", FileId = _file.Id }, d => d.VerifiedBy = "someone");

    [Fact]
    public Task Extra_values_are_limited_to_their_institution() =>
        VerifyPartAsync(id => new StudentCustomValue { StudentId = id, CustomFieldId = _field.Id, Value = "Route 1" }, v => v.Value = "Route 2");

    [Fact]
    public Task Calendar_days_are_limited_to_their_institution() =>
        VerifyAsync(() => new CalendarDay { AcademicYearId = _year.Id, Date = new DateOnly(2026, 8, 15), Description = "Independence Day" }, d => d.Description = "Holiday");

    [Fact]
    public Task Files_are_limited_to_their_institution() => VerifyAsync(NewFile, f => f.FileName = "other.pdf", _file);

    [Fact]
    public Task Extra_fields_are_limited_to_their_institution() =>
        VerifyAsync(() => new CustomField { Label = "Bus" }, f => f.IsRequired = true, _field);

    [Fact]
    public Task Years_are_limited_to_their_institution() =>
        VerifyAsync(() => new AcademicYear { Name = "2030-31" }, y => y.IsClosed = true, _year);

    [Fact]
    public Task Term_patterns_are_limited_to_their_institution() =>
        VerifyAsync(() => new TermPattern { Name = "Trimester", TermCount = 3 }, p => p.TermCount = 4, _pattern);

    [Fact]
    public Task Terms_are_limited_to_their_institution() =>
        VerifyAsync(() => new Term { Name = "Term", AcademicYearId = _year.Id, TermPatternId = _pattern.Id }, t => t.Name = "First");

    [Fact]
    public Task Programmes_are_limited_to_their_institution() =>
        VerifyAsync(() => new Programme { Name = "BSc", Code = "BSC", TermPatternId = _pattern.Id }, p => p.IsActive = false, _programme);

    [Fact]
    public Task Levels_are_limited_to_their_institution() =>
        VerifyAsync(() => new Level { Name = "Second", ProgrammeId = _programme.Id }, l => l.IsFinal = true, _level);

    [Fact]
    public Task Sections_are_limited_to_their_institution() =>
        VerifyAsync(() => new Section { Name = "A", AcademicYearId = _year.Id, LevelId = _level.Id }, s => s.Capacity = 40);

    [Fact]
    public Task Words_are_limited_to_their_institution() =>
        VerifyAsync(() => new InstitutionLabel { Word = Word.Level, Text = "Class" }, l => l.Text = "Standard");

    [Fact]
    public Task Lists_are_limited_to_their_institution() =>
        VerifyAsync(() => new LookupValue { List = LookupList.Category, Value = "Open" }, v => v.IsActive = false);

    [Fact]
    public Task Field_rules_are_limited_to_their_institution() =>
        VerifyAsync(() => new AdmissionFieldSetting { Field = AdmissionField.Caste }, s => s.Rule = FieldRule.Hidden);

    [Fact]
    public Task Module_ticks_are_limited_to_their_institution() =>
        VerifyAsync(() => new UserModule { UserId = "user", Module = Module.Students }, m => m.Module = Module.Library);

    [Fact]
    public Task Number_formats_are_limited_to_their_institution() =>
        VerifyAsync(() => new NumberSeries { Pattern = "{year}{number}" }, s => s.StartNumber = 5);

    [Fact]
    public Task Number_counters_are_limited_to_their_institution() =>
        VerifyAsync(() => new NumberCounter { Period = "A2026" }, c => c.LastNumber = 5);

    [Fact]
    public Task Subjects_are_limited_to_their_institution() =>
        VerifyAsync(() => new Subject { Name = "Hindi", Code = "HIN" }, s => s.IsActive = false, _subject);

    [Fact]
    public Task Subject_groups_are_limited_to_their_institution() =>
        VerifyAsync(NewGroup, g => g.ChooseMax = 1);

    [Fact]
    public async Task Subjects_of_a_group_are_limited_to_their_institution()
    {
        var group = NewGroup();
        await using (var db = Open(_a))
        {
            db.Add(group);
            await db.SaveChangesAsync();
        }

        await VerifyAsync(() => new SubjectGroupItem { SubjectGroupId = group.Id, SubjectId = _subject.Id }, i => i.IsCompulsory = true);
    }

    [Fact]
    public Task Enrolments_are_limited_to_their_institution() => VerifyPartAsync(NewEnrolment, e => e.RollNumber = 5);

    [Fact]
    public Task Promotions_are_limited_to_their_institution()
    {
        // Only made and deleted, so the institution stands in for an edit.
        return VerifyAsync(() => new PromotionBatch { FromYearId = _year.Id, LevelId = _level.Id }, _ => { });
    }

    [Fact]
    public async Task Subjects_of_a_student_are_limited_to_their_institution()
    {
        var enrolment = NewEnrolment((await AddStudentAsync()).Id);
        await using (var db = Open(_a))
        {
            db.Add(enrolment);
            await db.SaveChangesAsync();
        }

        await VerifyAsync(() => new EnrolmentSubject { StudentId = enrolment.StudentId, EnrolmentId = enrolment.Id, SubjectId = _subject.Id }, s => s.IsOptional = true);
    }

    [Fact]
    public async Task Database_refuses_a_second_enrolment_and_a_double_roll_number()
    {
        var (first, second) = (await AddStudentAsync(), await AddStudentAsync());
        var section = new Section { Name = "A", AcademicYearId = _year.Id, LevelId = _level.Id };
        await using (var db = Open(_a))
        {
            db.Add(section);
            await db.SaveChangesAsync();
        }

        async Task SaveAsync(Guid student, int roll)
        {
            await using var db = Open(_a);
            var enrolment = NewEnrolment(student);
            (enrolment.SectionId, enrolment.RollNumber) = (section.Id, roll);
            db.Add(enrolment);
            await db.SaveChangesAsync();
        }

        await SaveAsync(first.Id, 1);
        await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(first.Id, 2));
        await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(second.Id, 1));
        await SaveAsync(second.Id, 2);

        // The number of a student who left can be given again, and stays in the history.
        await using (var db = Open(_a))
        {
            (await db.Enrolments.SingleAsync(e => e.StudentId == first.Id)).Outcome = EnrolmentOutcome.Left;
            await db.SaveChangesAsync();
        }

        await SaveAsync((await AddStudentAsync()).Id, 1);
    }

    // Its only fields are set once, so the institution stands in for an edit.
    [Fact]
    public Task Required_documents_are_limited_to_their_institution() =>
        VerifyAsync(() => new RequiredDocument { DocumentType = "Mark sheet" }, _ => { });

    [Fact]
    public async Task Every_institution_owned_table_has_an_isolation_test()
    {
        await using var db = Open(_a);
        var owned = db.Model.GetEntityTypes().Select(t => t.ClrType).Where(typeof(IInstitutionOwned).IsAssignableFrom).Select(t => t.Name).Order();
        Assert.Equal(
        [
            "AcademicYear", "AdmissionFieldSetting", "CalendarDay", "CustomField", "Enrolment", "EnrolmentSubject", "InstitutionLabel", "Level", "LookupValue",
            "NumberCounter", "NumberSeries", "PastEducation", "Programme", "PromotionBatch", "RequiredDocument", "Section", "StaffDocument", "StaffProfile", "StoredFile", "Student", "StudentAddress",
            "StudentCustomValue", "StudentDocument", "StudentGuardian", "StudentReservation", "Subject", "SubjectGroup", "SubjectGroupItem",
            "Term", "TermPattern", "UserModule"
        ], owned);
    }

    [Fact]
    public async Task Parts_cannot_point_to_a_student_of_another_institution()
    {
        var student = await AddStudentAsync();
        await using var db = Open(_b);
        db.Add(new StudentGuardian { StudentId = student.Id, Name = "Ravi" });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Complete_student_is_saved_with_all_parts_and_audited()
    {
        var student = new Student
        {
            FirstName = "Asha", LastName = "Patil", RegionalName = "आशा पाटील", DateOfBirth = new DateOnly(2008, 4, 5), Gender = Gender.Female,
            Addresses = { new StudentAddress { VillageOrCity = "Satara" } },
            Guardians = { new StudentGuardian { Name = "Mother", IsMainContact = true }, new StudentGuardian { Name = "Father" } },
            Reservations = { new StudentReservation { Reservation = "Ex-serviceman's ward" } },
            PastEducation = { new PastEducation { Exam = "10th", Marks = 431, MaximumMarks = 600 } }
        };
        await using (var db = Open(_a))
        {
            db.Add(student);
            await db.SaveChangesAsync();
        }

        await using var read = Open(_a);
        var saved = await read.Students.Include(s => s.Addresses).Include(s => s.Guardians).Include(s => s.Reservations)
            .Include(s => s.PastEducation).AsSplitQuery().SingleAsync();
        Assert.Equal("आशा पाटील", saved.RegionalName);
        Assert.Equal(StudentStatus.Draft, saved.Status);
        Assert.Equal("Satara", Assert.Single(saved.Addresses).VillageOrCity);
        Assert.Equal(2, saved.Guardians.Count);
        Assert.Single(saved.Reservations);
        Assert.Equal(71.83m, Assert.Single(saved.PastEducation).Percentage);

        var audit = await read.AuditEntries.ToListAsync();
        // The parts are recorded in the history of the student.
        var history = audit.Where(e => e.Entity == nameof(Student) && e.EntityId == student.Id.ToString()).ToList();
        Assert.Equal(6, history.Count);
        var changes = history.SelectMany(e => AuditTrail.Read(e.Changes)).ToList();
        Assert.Equal("2008-04-05", changes.Single(c => c.Key == "DateOfBirth").Value.New);
        Assert.Equal(["Father", "Mother"], changes.Where(c => c.Key == "StudentGuardian.Name").Select(c => c.Value.New).Order());
    }

    [Theory]
    [InlineData(null, 600)]
    [InlineData(431, null)]
    [InlineData(431, 0)]
    public void Percentage_needs_marks_and_maximum(int? marks, int? maximum) =>
        Assert.Null(new PastEducation { Exam = "10th", Marks = marks, MaximumMarks = maximum }.Percentage);

    [Fact]
    public void Every_recorded_student_field_has_a_name_for_the_history()
    {
        using var db = Open(_a);
        var fields = db.Model.GetEntityTypes().Where(t => typeof(IInstitutionOwned).IsAssignableFrom(t.ClrType))
            .SelectMany(t => t.GetProperties()).Select(p => p.Name).Where(AuditTrail.IsRecorded).ToHashSet();
        Assert.Contains("DateOfBirth", fields);
        Assert.Empty(fields.Except(AuditTrail.Labels.Keys));
    }

    [Fact]
    public async Task Database_holds_no_readable_identity_number()
    {
        var student = await AddStudentAsync(Number);
        await using (var db = Open(_a))
        {
            // Also through a change, which records an old and a new value.
            var saved = await db.Students.SingleAsync();
            _numbers.Set(saved, _a, "5932 8841 0267");
            await db.SaveChangesAsync();
        }

        var everything = await ReadEveryValueAsync();
        Assert.Contains("Asha", everything);
        foreach (var part in new[] { "482177309156", Number, "9156", "593288410267", "0267" })
        {
            // Four digits can turn up by chance in a hash or an ID, so they are looked for only as a value of their own.
            Assert.DoesNotContain(everything, value => part.Length > 4 ? value.Contains(part) : value == part);
        }

        await using var read = Open(_a);
        var changes = await read.AuditEntries.Where(e => e.EntityId == student.Id.ToString() && e.Action == AuditAction.Updated).SingleAsync();
        Assert.Equal(new AuditChange(AuditTrail.Hidden, AuditTrail.Hidden), Assert.Single(AuditTrail.Read(changes.Changes)).Value);
        Assert.Equal("593288410267", _numbers.Reveal(await read.Students.SingleAsync()));
    }

    [Fact]
    public async Task Identity_number_is_masked_and_found_by_its_hash()
    {
        await AddStudentAsync(Number);
        await using var db = Open(_a);
        var hash = _numbers.Hash(_a, "4821-7730-9156");
        var student = await db.Students.SingleAsync(s => s.IdentityNumberHash == hash);
        Assert.Equal("XXXX 9156", _numbers.Mask(student));
        Assert.NotEqual(hash, _numbers.Hash(_b, Number));

        // The same number again is no change.
        _numbers.Set(student, _a, "482177309156");
        Assert.False(db.ChangeTracker.HasChanges());

        _numbers.Set(student, _a, " ");
        Assert.Null(student.EncryptedIdentityNumber);
        Assert.Null(student.IdentityNumberHash);
        Assert.Null(_numbers.Mask(student));

        _numbers.Set(student, _a, "1234");
        Assert.Equal("XXXX", _numbers.Mask(student));
    }

    private AppDbContext Open(Guid? institution)
    {
        var current = new FixedInstitution(institution);
        return new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options, current, current);
    }

    private async Task<Student> AddStudentAsync(string? number = null)
    {
        await using var db = Open(_a);
        var student = new Student { FirstName = "Asha" };
        _numbers.Set(student, _a, number);
        db.Add(student);
        await db.SaveChangesAsync();
        return student;
    }

    private async Task VerifyPartAsync<TPart>(Func<Guid, TPart> create, Action<TPart> change) where TPart : class, IStudentOwned
    {
        var student = await AddStudentAsync();
        await InstitutionIsolation.VerifyAsync(Open, _a, _b, () => create(student.Id), change);
    }

    // existing: the record of this kind that other records need. The helper expects to start with none.
    private async Task VerifyAsync<T>(Func<T> create, Action<T> change, T? existing = null) where T : class, IInstitutionOwned
    {
        if (existing is not null)
        {
            await using var db = Open(_a);
            db.RemoveRange(await db.Levels.ToListAsync());
            if (existing is not Level) db.RemoveRange(await db.Programmes.ToListAsync());
            if (existing is not (Level or Programme)) db.Remove(existing);
            await db.SaveChangesAsync();
        }

        await InstitutionIsolation.VerifyAsync(Open, _a, _b, create, change);
    }

    private SubjectGroup NewGroup() => new() { Name = "Science", AcademicYearId = _year.Id, LevelId = _level.Id };

    private Enrolment NewEnrolment(Guid student) => new() { StudentId = student, AcademicYearId = _year.Id, ProgrammeId = _programme.Id, LevelId = _level.Id };

    private static StoredFile NewFile() => new() { FileName = "a.pdf", ContentType = "application/pdf" };

    private async Task<List<string>> ReadEveryValueAsync()
    {
        var tables = new List<string>();
        await using (var command = _connection.CreateCommand())
        {
            command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table'";
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                tables.Add(reader.GetString(0));
            }
        }

        var values = new List<string>();
        foreach (var table in tables)
        {
            await using var command = _connection.CreateCommand();
            command.CommandText = $"SELECT * FROM \"{table}\"";
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                values.AddRange(Enumerable.Range(0, reader.FieldCount).Select(i => reader.GetValue(i).ToString()!));
            }
        }

        return values;
    }
}
