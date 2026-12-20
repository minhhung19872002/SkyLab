using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class ReportVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AppReportVersionLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReportVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<int>(type: "integer", nullable: false),
                    Detail = table.Column<string>(type: "text", nullable: true),
                    CreatorName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppReportVersionLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppReportVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    BranchCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    BranchName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    TestRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    QualityManagementTaskId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    Code = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Source = table.Column<int>(type: "integer", nullable: false),
                    IsLegacy = table.Column<bool>(type: "boolean", nullable: false),
                    PrintedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    PrinterId = table.Column<Guid>(type: "uuid", nullable: true),
                    PrinterName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    PendingDestructionAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    DestroyedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    DestroyedById = table.Column<Guid>(type: "uuid", nullable: true),
                    DestroyedByName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    TemplateNames = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    PrintNote = table.Column<string>(type: "text", nullable: true),
                    VicePresidentId = table.Column<Guid>(type: "uuid", nullable: true),
                    VicePresidentName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    SnapshotJson = table.Column<string>(type: "text", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppReportVersions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppReportVersionFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReportVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    StoredFileName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    TemplateName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    LaboratoryName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    SampleIds = table.Column<string>(type: "text", nullable: false),
                    SampleCodes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    IndicatorIds = table.Column<string>(type: "text", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppReportVersionFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppReportVersionFiles_AppReportVersions_ReportVersionId",
                        column: x => x.ReportVersionId,
                        principalTable: "AppReportVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppReportVersionFiles_BranchId",
                table: "AppReportVersionFiles",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppReportVersionFiles_ReportVersionId",
                table: "AppReportVersionFiles",
                column: "ReportVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_AppReportVersionLogs_BranchId",
                table: "AppReportVersionLogs",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppReportVersionLogs_ReportVersionId_CreationTime",
                table: "AppReportVersionLogs",
                columns: new[] { "ReportVersionId", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_AppReportVersions_BranchId",
                table: "AppReportVersions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppReportVersions_QualityManagementTaskId",
                table: "AppReportVersions",
                column: "QualityManagementTaskId");

            migrationBuilder.CreateIndex(
                name: "IX_AppReportVersions_TestRequestId_VersionNumber",
                table: "AppReportVersions",
                columns: new[] { "TestRequestId", "VersionNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppReportVersionFiles");

            migrationBuilder.DropTable(
                name: "AppReportVersionLogs");

            migrationBuilder.DropTable(
                name: "AppReportVersions");
        }
    }
}
