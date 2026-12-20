using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class TechnicianCompetency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AppTechnicianCompetencies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SpecimenTypeId = table.Column<Guid>(type: "uuid", nullable: true),
                    IndicatorId = table.Column<Guid>(type: "uuid", nullable: false),
                    TestMethodId = table.Column<Guid>(type: "uuid", nullable: false),
                    EvaluatedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    ExpiryDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    EvidenceFileId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    EvidenceFileName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IsRevoked = table.Column<bool>(type: "boolean", nullable: false),
                    RevokeReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RevokedTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    RevokerId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppTechnicianCompetencies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppTechnicianCompetencyHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TechnicianCompetencyId = table.Column<Guid>(type: "uuid", nullable: false),
                    SpecimenTypeId = table.Column<Guid>(type: "uuid", nullable: true),
                    IndicatorId = table.Column<Guid>(type: "uuid", nullable: false),
                    TestMethodId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<int>(type: "integer", nullable: false),
                    ItemName = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Detail = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    EvidenceFileId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    EvidenceFileName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppTechnicianCompetencyHistories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppTechnicianCompetencyProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Qualification = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Experience = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Training = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppTechnicianCompetencyProfiles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppTechnicianCompetencies_BranchId_UserId",
                table: "AppTechnicianCompetencies",
                columns: new[] { "BranchId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_AppTechnicianCompetencies_BranchId_UserId_SpecimenTypeId_In~",
                table: "AppTechnicianCompetencies",
                columns: new[] { "BranchId", "UserId", "SpecimenTypeId", "IndicatorId", "TestMethodId" },
                unique: true,
                filter: "\"IsDeleted\" = false AND \"IsRevoked\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppTechnicianCompetencies_EvidenceFileId",
                table: "AppTechnicianCompetencies",
                column: "EvidenceFileId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTechnicianCompetencyHistories_BranchId_UserId_CreationTi~",
                table: "AppTechnicianCompetencyHistories",
                columns: new[] { "BranchId", "UserId", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_AppTechnicianCompetencyHistories_EvidenceFileId",
                table: "AppTechnicianCompetencyHistories",
                column: "EvidenceFileId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTechnicianCompetencyProfiles_BranchId_UserId",
                table: "AppTechnicianCompetencyProfiles",
                columns: new[] { "BranchId", "UserId" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppTechnicianCompetencies");

            migrationBuilder.DropTable(
                name: "AppTechnicianCompetencyHistories");

            migrationBuilder.DropTable(
                name: "AppTechnicianCompetencyProfiles");
        }
    }
}
