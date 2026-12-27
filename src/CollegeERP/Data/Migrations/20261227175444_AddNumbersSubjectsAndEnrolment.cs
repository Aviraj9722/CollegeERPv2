using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CollegeERP.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddNumbersSubjectsAndEnrolment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EnrolmentNumber",
                table: "Students",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Sections_InstitutionId_Id",
                table: "Sections",
                columns: new[] { "InstitutionId", "Id" });

            migrationBuilder.CreateTable(
                name: "NumberCounters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Period = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    LastNumber = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NumberCounters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NumberCounters_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NumberSeries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Pattern = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Digits = table.Column<int>(type: "int", nullable: false),
                    StartNumber = table.Column<int>(type: "int", nullable: false),
                    ResetRule = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NumberSeries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NumberSeries_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SubjectGroups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademicYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LevelId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ChooseMin = table.Column<int>(type: "int", nullable: false),
                    ChooseMax = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubjectGroups", x => x.Id);
                    table.UniqueConstraint("AK_SubjectGroups_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_SubjectGroups_AcademicYears_InstitutionId_AcademicYearId",
                        columns: x => new { x.InstitutionId, x.AcademicYearId },
                        principalTable: "AcademicYears",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubjectGroups_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubjectGroups_Levels_InstitutionId_LevelId",
                        columns: x => new { x.InstitutionId, x.LevelId },
                        principalTable: "Levels",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Subjects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Subjects", x => x.Id);
                    table.UniqueConstraint("AK_Subjects_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_Subjects_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Enrolments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademicYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProgrammeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LevelId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RollNumber = table.Column<int>(type: "int", nullable: true),
                    FormNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    UniversityNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AdmissionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    SubjectGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Enrolments", x => x.Id);
                    table.UniqueConstraint("AK_Enrolments_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_Enrolments_AcademicYears_InstitutionId_AcademicYearId",
                        columns: x => new { x.InstitutionId, x.AcademicYearId },
                        principalTable: "AcademicYears",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Enrolments_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Enrolments_Levels_InstitutionId_LevelId",
                        columns: x => new { x.InstitutionId, x.LevelId },
                        principalTable: "Levels",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Enrolments_Programmes_InstitutionId_ProgrammeId",
                        columns: x => new { x.InstitutionId, x.ProgrammeId },
                        principalTable: "Programmes",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Enrolments_Sections_InstitutionId_SectionId",
                        columns: x => new { x.InstitutionId, x.SectionId },
                        principalTable: "Sections",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Enrolments_Students_InstitutionId_StudentId",
                        columns: x => new { x.InstitutionId, x.StudentId },
                        principalTable: "Students",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Enrolments_SubjectGroups_InstitutionId_SubjectGroupId",
                        columns: x => new { x.InstitutionId, x.SubjectGroupId },
                        principalTable: "SubjectGroups",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SubjectGroupItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubjectGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsCompulsory = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubjectGroupItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SubjectGroupItems_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubjectGroupItems_SubjectGroups_InstitutionId_SubjectGroupId",
                        columns: x => new { x.InstitutionId, x.SubjectGroupId },
                        principalTable: "SubjectGroups",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubjectGroupItems_Subjects_InstitutionId_SubjectId",
                        columns: x => new { x.InstitutionId, x.SubjectId },
                        principalTable: "Subjects",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EnrolmentSubjects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnrolmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsOptional = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnrolmentSubjects", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EnrolmentSubjects_Enrolments_InstitutionId_EnrolmentId",
                        columns: x => new { x.InstitutionId, x.EnrolmentId },
                        principalTable: "Enrolments",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnrolmentSubjects_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnrolmentSubjects_Students_InstitutionId_StudentId",
                        columns: x => new { x.InstitutionId, x.StudentId },
                        principalTable: "Students",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnrolmentSubjects_Subjects_InstitutionId_SubjectId",
                        columns: x => new { x.InstitutionId, x.SubjectId },
                        principalTable: "Subjects",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Students_InstitutionId_EnrolmentNumber",
                table: "Students",
                columns: new[] { "InstitutionId", "EnrolmentNumber" },
                unique: true,
                filter: "[EnrolmentNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Enrolments_InstitutionId_AcademicYearId_LevelId_SectionId_RollNumber",
                table: "Enrolments",
                columns: new[] { "InstitutionId", "AcademicYearId", "LevelId", "SectionId", "RollNumber" },
                unique: true,
                filter: "[RollNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Enrolments_InstitutionId_LevelId",
                table: "Enrolments",
                columns: new[] { "InstitutionId", "LevelId" });

            migrationBuilder.CreateIndex(
                name: "IX_Enrolments_InstitutionId_ProgrammeId",
                table: "Enrolments",
                columns: new[] { "InstitutionId", "ProgrammeId" });

            migrationBuilder.CreateIndex(
                name: "IX_Enrolments_InstitutionId_SectionId",
                table: "Enrolments",
                columns: new[] { "InstitutionId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_Enrolments_InstitutionId_StudentId_AcademicYearId_ProgrammeId",
                table: "Enrolments",
                columns: new[] { "InstitutionId", "StudentId", "AcademicYearId", "ProgrammeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Enrolments_InstitutionId_SubjectGroupId",
                table: "Enrolments",
                columns: new[] { "InstitutionId", "SubjectGroupId" });

            migrationBuilder.CreateIndex(
                name: "IX_EnrolmentSubjects_InstitutionId_EnrolmentId_SubjectId",
                table: "EnrolmentSubjects",
                columns: new[] { "InstitutionId", "EnrolmentId", "SubjectId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnrolmentSubjects_InstitutionId_StudentId",
                table: "EnrolmentSubjects",
                columns: new[] { "InstitutionId", "StudentId" });

            migrationBuilder.CreateIndex(
                name: "IX_EnrolmentSubjects_InstitutionId_SubjectId",
                table: "EnrolmentSubjects",
                columns: new[] { "InstitutionId", "SubjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_NumberCounters_InstitutionId_Purpose_Period",
                table: "NumberCounters",
                columns: new[] { "InstitutionId", "Purpose", "Period" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NumberSeries_InstitutionId_Purpose",
                table: "NumberSeries",
                columns: new[] { "InstitutionId", "Purpose" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubjectGroupItems_InstitutionId_SubjectGroupId_SubjectId",
                table: "SubjectGroupItems",
                columns: new[] { "InstitutionId", "SubjectGroupId", "SubjectId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubjectGroupItems_InstitutionId_SubjectId",
                table: "SubjectGroupItems",
                columns: new[] { "InstitutionId", "SubjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_SubjectGroups_InstitutionId_AcademicYearId_LevelId_Name",
                table: "SubjectGroups",
                columns: new[] { "InstitutionId", "AcademicYearId", "LevelId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubjectGroups_InstitutionId_LevelId",
                table: "SubjectGroups",
                columns: new[] { "InstitutionId", "LevelId" });

            migrationBuilder.CreateIndex(
                name: "IX_Subjects_InstitutionId_Code",
                table: "Subjects",
                columns: new[] { "InstitutionId", "Code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EnrolmentSubjects");

            migrationBuilder.DropTable(
                name: "NumberCounters");

            migrationBuilder.DropTable(
                name: "NumberSeries");

            migrationBuilder.DropTable(
                name: "SubjectGroupItems");

            migrationBuilder.DropTable(
                name: "Enrolments");

            migrationBuilder.DropTable(
                name: "Subjects");

            migrationBuilder.DropTable(
                name: "SubjectGroups");

            migrationBuilder.DropIndex(
                name: "IX_Students_InstitutionId_EnrolmentNumber",
                table: "Students");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Sections_InstitutionId_Id",
                table: "Sections");

            migrationBuilder.DropColumn(
                name: "EnrolmentNumber",
                table: "Students");
        }
    }
}
