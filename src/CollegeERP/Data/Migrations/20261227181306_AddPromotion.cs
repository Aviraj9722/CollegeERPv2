using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CollegeERP.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPromotion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Enrolments_InstitutionId_AcademicYearId_LevelId_SectionId_RollNumber",
                table: "Enrolments");

            migrationBuilder.AddColumn<DateOnly>(
                name: "LeavingDate",
                table: "Students",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LeavingReason",
                table: "Students",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedBatchId",
                table: "Enrolments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Outcome",
                table: "Enrolments",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Studying");

            migrationBuilder.AddColumn<Guid>(
                name: "OutcomeBatchId",
                table: "Enrolments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PromotionBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ToYearId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LevelId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MadeBy = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    MadeUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PromotionBatches", x => x.Id);
                    table.UniqueConstraint("AK_PromotionBatches_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_PromotionBatches_AcademicYears_InstitutionId_FromYearId",
                        columns: x => new { x.InstitutionId, x.FromYearId },
                        principalTable: "AcademicYears",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PromotionBatches_AcademicYears_InstitutionId_ToYearId",
                        columns: x => new { x.InstitutionId, x.ToYearId },
                        principalTable: "AcademicYears",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PromotionBatches_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PromotionBatches_Levels_InstitutionId_LevelId",
                        columns: x => new { x.InstitutionId, x.LevelId },
                        principalTable: "Levels",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PromotionBatches_Sections_InstitutionId_SectionId",
                        columns: x => new { x.InstitutionId, x.SectionId },
                        principalTable: "Sections",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Enrolments_InstitutionId_AcademicYearId_LevelId_SectionId_RollNumber",
                table: "Enrolments",
                columns: new[] { "InstitutionId", "AcademicYearId", "LevelId", "SectionId", "RollNumber" },
                unique: true,
                filter: "[RollNumber] IS NOT NULL AND [Outcome] <> 'Left'");

            migrationBuilder.CreateIndex(
                name: "IX_Enrolments_InstitutionId_CreatedBatchId",
                table: "Enrolments",
                columns: new[] { "InstitutionId", "CreatedBatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_Enrolments_InstitutionId_OutcomeBatchId",
                table: "Enrolments",
                columns: new[] { "InstitutionId", "OutcomeBatchId" });

            migrationBuilder.CreateIndex(
                name: "IX_PromotionBatches_InstitutionId_FromYearId",
                table: "PromotionBatches",
                columns: new[] { "InstitutionId", "FromYearId" });

            migrationBuilder.CreateIndex(
                name: "IX_PromotionBatches_InstitutionId_LevelId",
                table: "PromotionBatches",
                columns: new[] { "InstitutionId", "LevelId" });

            migrationBuilder.CreateIndex(
                name: "IX_PromotionBatches_InstitutionId_SectionId",
                table: "PromotionBatches",
                columns: new[] { "InstitutionId", "SectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_PromotionBatches_InstitutionId_ToYearId",
                table: "PromotionBatches",
                columns: new[] { "InstitutionId", "ToYearId" });

            migrationBuilder.AddForeignKey(
                name: "FK_Enrolments_PromotionBatches_InstitutionId_CreatedBatchId",
                table: "Enrolments",
                columns: new[] { "InstitutionId", "CreatedBatchId" },
                principalTable: "PromotionBatches",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Enrolments_PromotionBatches_InstitutionId_OutcomeBatchId",
                table: "Enrolments",
                columns: new[] { "InstitutionId", "OutcomeBatchId" },
                principalTable: "PromotionBatches",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Enrolments_PromotionBatches_InstitutionId_CreatedBatchId",
                table: "Enrolments");

            migrationBuilder.DropForeignKey(
                name: "FK_Enrolments_PromotionBatches_InstitutionId_OutcomeBatchId",
                table: "Enrolments");

            migrationBuilder.DropTable(
                name: "PromotionBatches");

            migrationBuilder.DropIndex(
                name: "IX_Enrolments_InstitutionId_AcademicYearId_LevelId_SectionId_RollNumber",
                table: "Enrolments");

            migrationBuilder.DropIndex(
                name: "IX_Enrolments_InstitutionId_CreatedBatchId",
                table: "Enrolments");

            migrationBuilder.DropIndex(
                name: "IX_Enrolments_InstitutionId_OutcomeBatchId",
                table: "Enrolments");

            migrationBuilder.DropColumn(
                name: "LeavingDate",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "LeavingReason",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "CreatedBatchId",
                table: "Enrolments");

            migrationBuilder.DropColumn(
                name: "Outcome",
                table: "Enrolments");

            migrationBuilder.DropColumn(
                name: "OutcomeBatchId",
                table: "Enrolments");

            migrationBuilder.CreateIndex(
                name: "IX_Enrolments_InstitutionId_AcademicYearId_LevelId_SectionId_RollNumber",
                table: "Enrolments",
                columns: new[] { "InstitutionId", "AcademicYearId", "LevelId", "SectionId", "RollNumber" },
                unique: true,
                filter: "[RollNumber] IS NOT NULL");
        }
    }
}
