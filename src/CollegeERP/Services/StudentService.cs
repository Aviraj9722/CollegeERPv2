using System.Globalization;
using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Services;

public sealed class StudentService(
    AppDbContext db, ICurrentInstitution institution, IInstitutionSettings settings, IAcademicYearService years, IStructureService structure,
    IIdentityNumberProtector numbers, IFileStorage files) : IStudentService
{
    public const string Yes = "Yes";
    public const string No = "No";

    public async Task<StudentListPage> SearchAsync(StudentSearch search, bool canOpen)
    {
        var switcher = await years.GetSwitcherAsync();
        Guid? yearId = search.Year == "all" ? null : Guid.TryParse(search.Year, out var chosen) ? chosen : switcher.Viewed?.Id;
        var students = db.Students.AsNoTracking();
        foreach (var word in (search.Q ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(5))
        {
            var pattern = $"%{word.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[")}%";
            students = students.Where(s =>
                EF.Functions.Like(s.FirstName, pattern, "\\") || EF.Functions.Like(s.MiddleName!, pattern, "\\") ||
                EF.Functions.Like(s.LastName!, pattern, "\\") || EF.Functions.Like(s.RegionalName!, pattern, "\\") ||
                EF.Functions.Like(s.Mobile!, pattern, "\\") || EF.Functions.Like(s.EnrolmentNumber!, pattern, "\\"));
        }

        // The class of a student is the enrolment of that year. Until there is one, it is the year and level of the admission.
        if (yearId is not null || search.Programme is not null || search.Level is not null || search.Section is not null)
        {
            students = students.Where(s =>
                s.Enrolments.Any(e =>
                    (yearId == null || e.AcademicYearId == yearId) && (search.Programme == null || e.ProgrammeId == search.Programme) &&
                    (search.Level == null || e.LevelId == search.Level) && (search.Section == null || e.SectionId == search.Section)) ||
                (search.Section == null && !s.Enrolments.Any(e => yearId == null || e.AcademicYearId == yearId) &&
                    (yearId == null || s.AdmissionYearId == yearId) && (search.Programme == null || s.Level!.ProgrammeId == search.Programme) &&
                    (search.Level == null || s.LevelId == search.Level)));
        }

        if (search.Gender is not null) students = students.Where(s => s.Gender == search.Gender);
        if (search.Status is not null) students = students.Where(s => s.Status == search.Status);
        // The filter would tell an accountant the category of a student.
        if (canOpen && !string.IsNullOrEmpty(search.Category)) students = students.Where(s => s.Category == search.Category);

        var total = await students.CountAsync();
        search.Page = Math.Clamp(search.Page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)StudentSearch.PageSize)));
        var page = await List(students.OrderBy(s => s.FirstName).ThenBy(s => s.LastName).ThenBy(s => s.Id)
            .Skip((search.Page - 1) * StudentSearch.PageSize).Take(StudentSearch.PageSize), yearId).ToListAsync();
        var categories = canOpen ? (await settings.GetValuesAsync(LookupList.Category)).Select(v => v.Value).ToList() : [];
        return new StudentListPage(page, total, search, switcher, yearId, await structure.GetProgrammesAsync(),
            yearId is null ? [] : await structure.GetSectionsAsync(yearId.Value), categories, canOpen);
    }

    public Task<Student?> GetAsync(Guid id) =>
        db.Students.Include(s => s.Level!.Programme).Include(s => s.AdmissionYear).Include(s => s.Addresses).Include(s => s.Guardians)
            .Include(s => s.Reservations).Include(s => s.PastEducation).Include(s => s.CustomValues).ThenInclude(v => v.CustomField)
            .AsSplitQuery().FirstOrDefaultAsync(s => s.Id == id);

    public async Task<StudentFormPage?> GetFormAsync(Guid? id, Guid? copyFrom = null)
    {
        if (id is not null)
        {
            return await GetAsync(id.Value) is { } student ? await FormAsync(student, ToInput(student), []) : null;
        }

        var input = new StudentInput { AdmissionYearId = (await years.GetSwitcherAsync()).Viewed is { IsClosed: false } year ? year.Id : null };
        if (copyFrom is not null)
        {
            if (await GetAsync(copyFrom.Value) is not { } source)
            {
                return null;
            }

            var copy = ToInput(source);
            copy.AdmissionYearId = input.AdmissionYearId;
            copy.LevelId = null;
            copy.Reservations = [];
            copy.PastEducation = [];
            copy.Extra = [];
            copy.Guardians.ForEach(g => g.Id = null);
            copy.CopiedFromId = source.Id;
            input = copy;
        }

        return await FormAsync(null, input, []);
    }

    public async Task<IReadOnlyList<FieldError>> GetMissingAsync(Guid id) =>
        await GetAsync(id) is { } student ? FindMissing(student, ToInput(student), await settings.GetAdmissionFormAsync(), null) : [];

    public async Task<StudentFormPage?> GetFormAsync(Guid? id, StudentInput input, IReadOnlyList<StudentListItem> matches)
    {
        var student = id is null ? null : await GetAsync(id.Value);
        return id is not null && student is null ? null : await FormAsync(student, input, matches);
    }

    public async Task<StudentSaveResult> SaveAsync(Guid? id, StudentInput input, bool submit)
    {
        var student = id is null ? new Student { FirstName = "" } : await GetAsync(id.Value);
        if (student is null || student.Status == StudentStatus.Cancelled)
        {
            return new StudentSaveResult(null, [], [], true);
        }

        var form = await settings.GetAdmissionFormAsync();
        if (await FindWrongValuesAsync(student, input, form) is { Count: > 0 } wrong)
        {
            return new StudentSaveResult(null, wrong, []);
        }

        var source = id is null && input.CopiedFromId is { } sourceId ? await db.Students.FirstOrDefaultAsync(s => s.Id == sourceId) : null;
        var number = !form.Shows(AdmissionField.IdentityNumber) || input.RemoveIdentityNumber ? null
            : !string.IsNullOrWhiteSpace(input.IdentityNumber) ? input.IdentityNumber
            : source is not null ? numbers.Reveal(source) : null;
        if (!input.ConfirmDuplicate && await FindMatchesAsync(id is null ? null : student, input, number, source?.Id) is { Count: > 0 } matches)
        {
            return new StudentSaveResult(null, [], matches);
        }

        var missing = submit || student.Status != StudentStatus.Draft ? FindMissing(student, input, form, number) : [];
        if (missing.Count > 0 && student.Status != StudentStatus.Draft)
        {
            return new StudentSaveResult(null, missing, []);
        }

        // Both files must be good before the student is changed.
        var images = new Dictionary<AdmissionField, Guid>();
        foreach (var (field, file) in new[] { (AdmissionField.Photo, input.Photo), (AdmissionField.Signature, input.Signature) })
        {
            if (file is null || !form.Shows(field))
            {
                continue;
            }

            var saved = await files.SaveImageAsync(file);
            if (!saved.Succeeded)
            {
                return new StudentSaveResult(null, [new FieldError(field.ToString(), saved.Error!, "", saved.ErrorValues)], []);
            }

            images[field] = saved.Value!.Id;
        }

        if (images.TryGetValue(AdmissionField.Photo, out var photo)) student.PhotoFileId = photo;
        if (images.TryGetValue(AdmissionField.Signature, out var signature)) student.SignatureFileId = signature;

        Apply(student, input, form);
        if (number is not null || input.RemoveIdentityNumber)
        {
            numbers.Set(student, institution.Id, number);
        }

        if (submit && missing.Count == 0 && student.Status == StudentStatus.Draft)
        {
            student.Status = StudentStatus.Submitted;
        }

        if (id is null)
        {
            db.Students.Add(student);
        }

        await db.SaveChangesAsync();
        return new StudentSaveResult(student, missing, []);
    }

    public async Task<ServiceResult<Student>> CancelAsync(Guid id, string reason)
    {
        if (await db.Students.Include(s => s.AdmissionYear).FirstOrDefaultAsync(s => s.Id == id && (s.Status == StudentStatus.Draft || s.Status == StudentStatus.Submitted)) is not { } student)
        {
            return ServiceResult<Student>.NotFound();
        }

        if (student.AdmissionYear is { IsClosed: true } closed)
        {
            return ServiceResult<Student>.Fail(ValidationMessages.YearClosed, closed.Name);
        }

        // Others in the class may use the roll number now.
        foreach (var enrolment in await db.Enrolments.Where(e => e.StudentId == id && !e.AcademicYear!.IsClosed).ToListAsync())
        {
            enrolment.RollNumber = null;
        }

        (student.Status, student.CancelReason) = (StudentStatus.Cancelled, reason.Trim());
        await db.SaveChangesAsync();
        return ServiceResult<Student>.Ok(student);
    }

    public async Task<ServiceResult<IdentityNumberPage>> RevealIdentityNumberAsync(Guid id)
    {
        if (await db.Students.FirstOrDefaultAsync(s => s.Id == id) is not { } student || numbers.Reveal(student) is not { } number)
        {
            return ServiceResult<IdentityNumberPage>.NotFound();
        }

        db.RecordView(student, nameof(Student.EncryptedIdentityNumber));
        await db.SaveChangesAsync();
        return ServiceResult<IdentityNumberPage>.Ok(new IdentityNumberPage(id, student.FullName, number));
    }

    // Shows the class in the given year, or else the latest one.
    private static IQueryable<StudentListItem> List(IQueryable<Student> students, Guid? yearId = null) => students
        .Select(s => new
        {
            Student = s,
            Class = s.Enrolments.Where(e => yearId == null || e.AcademicYearId == yearId).OrderByDescending(e => e.AcademicYear!.StartDate)
                .Select(e => new { Year = e.AcademicYear!.Name, Programme = e.Level!.Programme!.Name, Level = e.Level!.Name, Section = e.Section!.Name }).FirstOrDefault()
        })
        .Select(x => new StudentListItem(
            x.Student.Id, x.Student.FirstName, x.Student.MiddleName, x.Student.LastName, x.Student.RegionalName, x.Student.DateOfBirth, x.Student.Mobile,
            x.Student.EnrolmentNumber, x.Class == null ? x.Student.AdmissionYear!.Name : x.Class.Year,
            x.Class == null ? x.Student.Level!.Programme!.Name : x.Class.Programme, x.Class == null ? x.Student.Level!.Name : x.Class.Level,
            x.Class == null ? null : x.Class.Section, x.Student.Status));

    private async Task<StudentFormPage> FormAsync(Student? student, StudentInput input, IReadOnlyList<StudentListItem> matches)
    {
        // Always leave an empty row. Saving a draft gives another one.
        while (input.Guardians.Count < 2 || !input.Guardians[^1].IsEmpty) input.Guardians.Add(new GuardianInput());
        while (input.PastEducation.Count < 2 || !input.PastEducation[^1].IsEmpty) input.PastEducation.Add(new PastEducationInput());
        var numberOwner = student ?? (input.CopiedFromId is { } id ? await db.Students.FirstOrDefaultAsync(s => s.Id == id) : null);
        return new StudentFormPage(student, input, await settings.GetAdmissionFormAsync(), await settings.GetChoicesAsync(),
            (await years.GetAllAsync()).Where(y => !y.IsClosed || y.Id == student?.AdmissionYearId).ToList(),
            await structure.GetProgrammesAsync(), numberOwner is null ? null : numbers.Mask(numberOwner), matches);
    }

    private static StudentInput ToInput(Student s) => new()
    {
        AdmissionYearId = s.AdmissionYearId, LevelId = s.LevelId, FirstName = s.FirstName, MiddleName = s.MiddleName, LastName = s.LastName,
        RegionalName = s.RegionalName, HusbandName = s.HusbandName, DateOfBirth = s.DateOfBirth, Gender = s.Gender, Mobile = s.Mobile,
        BloodGroup = s.BloodGroup, Category = s.Category, Religion = s.Religion, Caste = s.Caste,
        PermanentAddress = ToInput(s.Addresses.FirstOrDefault(a => a.AddressKind == AddressKind.Permanent)),
        CurrentAddress = ToInput(s.Addresses.FirstOrDefault(a => a.AddressKind == AddressKind.Current)),
        Reservations = s.Reservations.Select(r => r.Reservation).ToList(),
        // The main contact comes first, so its position is 0.
        Guardians = s.Guardians.OrderByDescending(g => g.IsMainContact).ThenBy(g => g.Name).Select(g => new GuardianInput
        {
            Id = g.Id, Name = g.Name, Relation = g.Relation, Occupation = g.Occupation, AnnualIncome = g.AnnualIncome, Mobile = g.Mobile
        }).ToList(),
        PastEducation = s.PastEducation.OrderBy(e => e.PassingYear).ThenBy(e => e.Exam).Select(e => new PastEducationInput
        {
            Id = e.Id, Exam = e.Exam, BoardOrUniversity = e.BoardOrUniversity, PreviousInstitution = e.PreviousInstitution,
            PassingMonth = e.PassingMonth, PassingYear = e.PassingYear, SeatNumber = e.SeatNumber, Marks = e.Marks,
            MaximumMarks = e.MaximumMarks, Grade = e.Grade
        }).ToList(),
        Extra = s.CustomValues.ToDictionary(v => v.CustomFieldId.ToString(), v => (string?)v.Value)
    };

    private static AddressInput ToInput(StudentAddress? a) => a is null ? new AddressInput() : new AddressInput
    {
        AddressLines = a.AddressLines, VillageOrCity = a.VillageOrCity, Taluka = a.Taluka, District = a.District, State = a.State, PinCode = a.PinCode
    };

    // A hidden field is left alone, so its saved value is kept.
    private void Apply(Student student, StudentInput input, AdmissionForm form)
    {
        (student.AdmissionYearId, student.LevelId) = (input.AdmissionYearId, input.LevelId);
        (student.FirstName, student.DateOfBirth, student.Gender) = (input.FirstName.Trim(), input.DateOfBirth, input.Gender);
        if (form.Shows(AdmissionField.MiddleName)) student.MiddleName = Clean(input.MiddleName);
        if (form.Shows(AdmissionField.LastName)) student.LastName = Clean(input.LastName);
        if (form.Shows(AdmissionField.RegionalName)) student.RegionalName = Clean(input.RegionalName);
        if (form.Shows(AdmissionField.HusbandName)) student.HusbandName = Clean(input.HusbandName);
        if (form.Shows(AdmissionField.Mobile)) student.Mobile = CleanMobile(input.Mobile);
        if (form.Shows(AdmissionField.BloodGroup)) student.BloodGroup = Clean(input.BloodGroup);
        if (form.Shows(AdmissionField.Category)) student.Category = Clean(input.Category);
        if (form.Shows(AdmissionField.Religion)) student.Religion = Clean(input.Religion);
        if (form.Shows(AdmissionField.Caste)) student.Caste = Clean(input.Caste);
        if (form.Shows(AdmissionField.PermanentAddress)) ApplyAddress(student, AddressKind.Permanent, input.PermanentAddress);
        if (form.Shows(AdmissionField.CurrentAddress)) ApplyAddress(student, AddressKind.Current, input.CurrentAddress);

        if (form.Shows(AdmissionField.SocialReservation))
        {
            Remove(student.Reservations.Where(r => !input.Reservations.Contains(r.Reservation)));
            student.Reservations.AddRange(input.Reservations.Distinct()
                .Where(r => student.Reservations.All(s => s.Reservation != r)).Select(r => new StudentReservation { Reservation = r }).ToList());
        }

        if (form.Shows(AdmissionField.Guardians))
        {
            var rows = input.Guardians.Select((g, i) => (Input: g, IsMain: i == input.MainContact)).Where(r => !r.Input.IsEmpty).ToList();
            var hasMain = rows.Any(r => r.IsMain);
            Remove(student.Guardians.Where(g => rows.All(r => r.Input.Id != g.Id)));
            foreach (var (row, index) in rows.Select((r, i) => (r, i)))
            {
                var guardian = student.Guardians.FirstOrDefault(g => g.Id == row.Input.Id);
                if (guardian is null)
                {
                    student.Guardians.Add(guardian = new StudentGuardian { Name = "" });
                }

                (guardian.Name, guardian.Relation, guardian.Occupation) = (row.Input.Name!.Trim(), Clean(row.Input.Relation), Clean(row.Input.Occupation));
                (guardian.AnnualIncome, guardian.Mobile) = (row.Input.AnnualIncome, CleanMobile(row.Input.Mobile));
                guardian.IsMainContact = hasMain ? row.IsMain : index == 0;
            }
        }

        if (form.Shows(AdmissionField.PastEducation))
        {
            var rows = input.PastEducation.Where(e => !e.IsEmpty).ToList();
            Remove(student.PastEducation.Where(e => rows.All(r => r.Id != e.Id)));
            foreach (var row in rows)
            {
                var education = student.PastEducation.FirstOrDefault(e => e.Id == row.Id);
                if (education is null)
                {
                    student.PastEducation.Add(education = new PastEducation { Exam = "" });
                }

                (education.Exam, education.BoardOrUniversity, education.PreviousInstitution) =
                    (row.Exam!.Trim(), Clean(row.BoardOrUniversity), Clean(row.PreviousInstitution));
                (education.PassingMonth, education.PassingYear, education.SeatNumber) = (row.PassingMonth, row.PassingYear, Clean(row.SeatNumber));
                (education.Marks, education.MaximumMarks, education.Grade) = (row.Marks, row.MaximumMarks, Clean(row.Grade));
            }
        }

        foreach (var field in form.CustomFields)
        {
            var value = Clean(input.Extra.GetValueOrDefault(field.Id.ToString()));
            var saved = student.CustomValues.FirstOrDefault(v => v.CustomFieldId == field.Id);
            if (value is null)
            {
                Remove(student.CustomValues.Where(v => v == saved));
            }
            else if (saved is null)
            {
                student.CustomValues.Add(new StudentCustomValue { CustomFieldId = field.Id, Value = value });
            }
            else
            {
                saved.Value = value;
            }
        }
    }

    private void ApplyAddress(Student student, AddressKind kind, AddressInput input)
    {
        var address = student.Addresses.FirstOrDefault(a => a.AddressKind == kind);
        if (input.IsEmpty)
        {
            Remove(student.Addresses.Where(a => a == address));
            return;
        }

        if (address is null)
        {
            student.Addresses.Add(address = new StudentAddress { AddressKind = kind });
        }

        (address.AddressLines, address.VillageOrCity, address.Taluka) = (Clean(input.AddressLines), Clean(input.VillageOrCity), Clean(input.Taluka));
        (address.District, address.State, address.PinCode) = (Clean(input.District), Clean(input.State), Clean(input.PinCode));
    }

    // Through the context, because a part cannot exist without its student.
    private void Remove<TPart>(IEnumerable<TPart> parts) where TPart : class, IStudentOwned => db.RemoveRange(parts.ToList());

    // Values that cannot be saved at all, not even in a draft.
    private async Task<List<FieldError>> FindWrongValuesAsync(Student student, StudentInput input, AdmissionForm form)
    {
        var errors = new List<FieldError>();
        if ((input.AdmissionYearId != student.AdmissionYearId || student.Status == StudentStatus.Draft) && input.AdmissionYearId is { } yearId)
        {
            if (await years.GetAsync(yearId) is not { } year)
            {
                errors.Add(new(nameof(input.AdmissionYearId), ValidationMessages.ChooseFromList, "Academic year"));
            }
            else if (year.IsClosed)
            {
                errors.Add(new(nameof(input.AdmissionYearId), ValidationMessages.YearClosed, "", year.Name));
            }
        }

        // Personal details can always be corrected, but the admission itself belongs to its year.
        if (student.Status != StudentStatus.Draft && student.AdmissionYear is { IsClosed: true } closed &&
            (input.AdmissionYearId != student.AdmissionYearId || input.LevelId != student.LevelId))
        {
            errors.Add(new(nameof(input.AdmissionYearId), ValidationMessages.YearClosed, "", closed.Name));
        }

        if (input.LevelId != student.LevelId && input.LevelId is { } levelId &&
            await structure.GetLevelAsync(levelId) is not { IsActive: true, Programme.IsActive: true })
        {
            errors.Add(new(nameof(input.LevelId), ValidationMessages.ChooseFromList, "Level"));
        }

        if (input.DateOfBirth is { } birth && (birth > DateOnly.FromDateTime(DateTime.UtcNow) || birth.Year < 1900))
        {
            errors.Add(new(nameof(input.DateOfBirth), ValidationMessages.Unreadable, "Date of birth"));
        }

        var choices = await settings.GetChoicesAsync();
        // A value that is no longer offered may stay on a student who already has it.
        void Check(string key, string field, LookupList list, string? value, params string?[] saved)
        {
            if (Clean(value) is { } text && !choices[list].Contains(text) && !saved.Contains(text))
            {
                errors.Add(new(key, ValidationMessages.ChooseFromList, field));
            }
        }

        Check(nameof(input.BloodGroup), "Blood group", LookupList.BloodGroup, input.BloodGroup, student.BloodGroup);
        Check(nameof(input.Category), "Category", LookupList.Category, input.Category, student.Category);
        Check(nameof(input.Religion), "Religion", LookupList.Religion, input.Religion, student.Religion);
        Check(nameof(input.Caste), "Caste", LookupList.Caste, input.Caste, student.Caste);
        foreach (var reservation in input.Reservations)
        {
            Check(nameof(input.Reservations), "Social reservation", LookupList.SocialReservation, reservation,
                student.Reservations.Select(r => r.Reservation).ToArray());
        }

        for (var i = 0; i < input.Guardians.Count; i++)
        {
            var guardian = input.Guardians[i];
            Check($"Guardians[{i}].Relation", "Relation", LookupList.Relation, guardian.Relation, student.Guardians.Select(g => g.Relation).ToArray());
            if (!guardian.IsEmpty && string.IsNullOrWhiteSpace(guardian.Name))
            {
                errors.Add(new($"Guardians[{i}].Name", ValidationMessages.Required, "Name"));
            }
        }

        for (var i = 0; i < input.PastEducation.Count; i++)
        {
            if (!input.PastEducation[i].IsEmpty && string.IsNullOrWhiteSpace(input.PastEducation[i].Exam))
            {
                errors.Add(new($"PastEducation[{i}].Exam", ValidationMessages.Required, "Exam"));
            }
        }

        foreach (var field in form.CustomFields)
        {
            var saved = student.CustomValues.FirstOrDefault(v => v.CustomFieldId == field.Id)?.Value;
            if (Clean(input.Extra.GetValueOrDefault(field.Id.ToString())) is { } value && value != saved && !IsValid(field, value))
            {
                errors.Add(new($"Extra[{field.Id}]", ValidationMessages.Unreadable, field.Label));
            }
        }

        return errors;
    }

    private static bool IsValid(CustomField field, string value) => field.Kind switch
    {
        CustomFieldKind.Number => decimal.TryParse(value, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _),
        CustomFieldKind.Date => DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _),
        CustomFieldKind.YesNo => value is Yes or No,
        CustomFieldKind.List => field.Choices.Contains(value),
        _ => value.Length <= 500
    };

    private static List<FieldError> FindMissing(Student student, StudentInput input, AdmissionForm form, string? number)
    {
        var missing = new List<FieldError>();
        void Need(string key, string field, bool isEmpty)
        {
            if (isEmpty)
            {
                missing.Add(new(key, ValidationMessages.Required, field));
            }
        }

        Need(nameof(input.AdmissionYearId), "Academic year", input.AdmissionYearId is null);
        Need(nameof(input.LevelId), "Level", input.LevelId is null);
        Need(nameof(input.DateOfBirth), "Date of birth", input.DateOfBirth is null);
        Need(nameof(input.Gender), "Gender", input.Gender is null);
        void NeedIf(AdmissionField rule, string key, string field, bool isEmpty) => Need(key, field, form.Requires(rule) && isEmpty);
        NeedIf(AdmissionField.MiddleName, nameof(input.MiddleName), "Middle name", Clean(input.MiddleName) is null);
        NeedIf(AdmissionField.LastName, nameof(input.LastName), "Last name", Clean(input.LastName) is null);
        NeedIf(AdmissionField.RegionalName, nameof(input.RegionalName), "Name in regional language", Clean(input.RegionalName) is null);
        NeedIf(AdmissionField.HusbandName, nameof(input.HusbandName), "Husband's name", Clean(input.HusbandName) is null);
        NeedIf(AdmissionField.Mobile, nameof(input.Mobile), "Mobile number", Clean(input.Mobile) is null);
        NeedIf(AdmissionField.BloodGroup, nameof(input.BloodGroup), "Blood group", Clean(input.BloodGroup) is null);
        NeedIf(AdmissionField.IdentityNumber, nameof(input.IdentityNumber), "Identity number",
            number is null && (student.EncryptedIdentityNumber is null || input.RemoveIdentityNumber));
        NeedIf(AdmissionField.Category, nameof(input.Category), "Category", Clean(input.Category) is null);
        NeedIf(AdmissionField.Religion, nameof(input.Religion), "Religion", Clean(input.Religion) is null);
        NeedIf(AdmissionField.Caste, nameof(input.Caste), "Caste", Clean(input.Caste) is null);
        NeedIf(AdmissionField.PermanentAddress, "PermanentAddress.AddressLines", "Permanent address", input.PermanentAddress.IsEmpty);
        NeedIf(AdmissionField.CurrentAddress, "CurrentAddress.AddressLines", "Current address", input.CurrentAddress.IsEmpty);
        NeedIf(AdmissionField.SocialReservation, nameof(input.Reservations), "Social reservation", input.Reservations.Count == 0);
        NeedIf(AdmissionField.Guardians, "Guardians[0].Name", "Guardian", input.Guardians.All(g => g.IsEmpty));
        NeedIf(AdmissionField.PastEducation, "PastEducation[0].Exam", "Past education", input.PastEducation.All(e => e.IsEmpty));
        NeedIf(AdmissionField.Photo, nameof(input.Photo), "Photo", input.Photo is null && student.PhotoFileId is null);
        NeedIf(AdmissionField.Signature, nameof(input.Signature), "Signature", input.Signature is null && student.SignatureFileId is null);
        foreach (var field in form.CustomFields.Where(f => f.IsRequired))
        {
            Need($"Extra[{field.Id}]", field.Label, Clean(input.Extra.GetValueOrDefault(field.Id.ToString())) is null);
        }

        return missing;
    }

    // Only the institution's own students can match, because every query on students is limited to them.
    private async Task<IReadOnlyList<StudentListItem>> FindMatchesAsync(Student? saved, StudentInput input, string? number, Guid? copiedFrom)
    {
        var (first, last) = (input.FirstName.Trim().ToLowerInvariant(), Clean(input.LastName)?.ToLowerInvariant() ?? "");
        var birth = input.DateOfBirth;
        var mobile = CleanMobile(input.Mobile);
        var hash = numbers.Hash(institution.Id, number);

        // Do not ask again when nothing that identifies the student has changed.
        if (saved is not null)
        {
            if (saved.FirstName.ToLowerInvariant() == first && (saved.LastName?.ToLowerInvariant() ?? "") == last && saved.DateOfBirth == birth) birth = null;
            if (saved.Mobile == mobile) mobile = null;
            if (saved.IdentityNumberHash == hash) hash = null;
        }

        if (birth is null && mobile is null && hash is null)
        {
            return [];
        }

        var self = saved?.Id;
        return await List(db.Students.AsNoTracking().Where(s => s.Id != self && s.Id != copiedFrom &&
            ((birth != null && s.DateOfBirth == birth && s.FirstName.ToLower() == first && (s.LastName ?? "").ToLower() == last) ||
             (mobile != null && s.Mobile == mobile) || (hash != null && s.IdentityNumberHash == hash)))
            .OrderBy(s => s.FirstName).Take(10)).ToListAsync();
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    // Without spaces and hyphens, so the same number is always found.
    private static string? CleanMobile(string? text) => Clean(text)?.Replace(" ", "").Replace("-", "");
}
