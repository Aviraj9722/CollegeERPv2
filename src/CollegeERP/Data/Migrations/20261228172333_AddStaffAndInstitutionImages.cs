using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CollegeERP.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffAndInstitutionImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LogoFileId",
                table: "Institutions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SignatureFileId",
                table: "Institutions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "StampFileId",
                table: "Institutions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StaffProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    EmployeeNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Designation = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffProfiles", x => x.Id);
                    table.UniqueConstraint("AK_StaffProfiles_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_StaffProfiles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffProfiles_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StaffProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StaffDocuments_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffDocuments_StaffProfiles_InstitutionId_StaffProfileId",
                        columns: x => new { x.InstitutionId, x.StaffProfileId },
                        principalTable: "StaffProfiles",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffDocuments_StoredFiles_InstitutionId_FileId",
                        columns: x => new { x.InstitutionId, x.FileId },
                        principalTable: "StoredFiles",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Institutions_Id_LogoFileId",
                table: "Institutions",
                columns: new[] { "Id", "LogoFileId" });

            migrationBuilder.CreateIndex(
                name: "IX_Institutions_Id_SignatureFileId",
                table: "Institutions",
                columns: new[] { "Id", "SignatureFileId" });

            migrationBuilder.CreateIndex(
                name: "IX_Institutions_Id_StampFileId",
                table: "Institutions",
                columns: new[] { "Id", "StampFileId" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocuments_InstitutionId_FileId",
                table: "StaffDocuments",
                columns: new[] { "InstitutionId", "FileId" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffDocuments_InstitutionId_StaffProfileId",
                table: "StaffDocuments",
                columns: new[] { "InstitutionId", "StaffProfileId" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_InstitutionId_EmployeeNo",
                table: "StaffProfiles",
                columns: new[] { "InstitutionId", "EmployeeNo" },
                unique: true,
                filter: "[EmployeeNo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_InstitutionId_UserId",
                table: "StaffProfiles",
                columns: new[] { "InstitutionId", "UserId" },
                unique: true,
                filter: "[UserId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StaffProfiles_UserId",
                table: "StaffProfiles",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Institutions_StoredFiles_Id_LogoFileId",
                table: "Institutions",
                columns: new[] { "Id", "LogoFileId" },
                principalTable: "StoredFiles",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Institutions_StoredFiles_Id_SignatureFileId",
                table: "Institutions",
                columns: new[] { "Id", "SignatureFileId" },
                principalTable: "StoredFiles",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Institutions_StoredFiles_Id_StampFileId",
                table: "Institutions",
                columns: new[] { "Id", "StampFileId" },
                principalTable: "StoredFiles",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Institutions_StoredFiles_Id_LogoFileId",
                table: "Institutions");

            migrationBuilder.DropForeignKey(
                name: "FK_Institutions_StoredFiles_Id_SignatureFileId",
                table: "Institutions");

            migrationBuilder.DropForeignKey(
                name: "FK_Institutions_StoredFiles_Id_StampFileId",
                table: "Institutions");

            migrationBuilder.DropTable(
                name: "StaffDocuments");

            migrationBuilder.DropTable(
                name: "StaffProfiles");

            migrationBuilder.DropIndex(
                name: "IX_Institutions_Id_LogoFileId",
                table: "Institutions");

            migrationBuilder.DropIndex(
                name: "IX_Institutions_Id_SignatureFileId",
                table: "Institutions");

            migrationBuilder.DropIndex(
                name: "IX_Institutions_Id_StampFileId",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "LogoFileId",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "SignatureFileId",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "StampFileId",
                table: "Institutions");
        }
    }
}
