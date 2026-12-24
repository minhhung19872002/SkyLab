using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class TestingDocumentsDrawer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "SampleId",
                table: "AppSampleTestingImages",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<int>(
                name: "DisplayNo",
                table: "AppSampleTestingImages",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Hình cũ: bỏ phân theo mẫu thử → đánh số "Hình n" lại theo (task, mẫu, loại), giữ thứ tự tải lên
            migrationBuilder.Sql(@"
UPDATE ""AppSampleTestingImages"" AS t
SET ""DisplayNo"" = r.rn
FROM (
    SELECT ""Id"", ROW_NUMBER() OVER (
        PARTITION BY ""LaboratoryTaskId"", ""SampleId"", ""ImageType""
        ORDER BY ""CreationTime"", ""Id"") AS rn
    FROM ""AppSampleTestingImages""
) AS r
WHERE t.""Id"" = r.""Id"";");

            migrationBuilder.CreateTable(
                name: "AppLaboratoryTaskDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    LaboratoryTaskId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    FilePath = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppLaboratoryTaskDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppLaboratoryTaskDocuments_AppLaboratoryTasks_LaboratoryTas~",
                        column: x => x.LaboratoryTaskId,
                        principalTable: "AppLaboratoryTasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AppLaboratoryTaskFileLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    LaboratoryTaskId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Action = table.Column<int>(type: "integer", nullable: false),
                    TargetId = table.Column<Guid>(type: "uuid", nullable: true),
                    SampleId = table.Column<Guid>(type: "uuid", nullable: true),
                    ImageType = table.Column<int>(type: "integer", nullable: true),
                    DisplayNo = table.Column<int>(type: "integer", nullable: true),
                    Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Detail = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppLaboratoryTaskFileLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppLaboratoryTaskFileLogs_AppLaboratoryTasks_LaboratoryTask~",
                        column: x => x.LaboratoryTaskId,
                        principalTable: "AppLaboratoryTasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskDocuments_BranchId",
                table: "AppLaboratoryTaskDocuments",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskDocuments_LaboratoryTaskId",
                table: "AppLaboratoryTaskDocuments",
                column: "LaboratoryTaskId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskFileLogs_BranchId",
                table: "AppLaboratoryTaskFileLogs",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskFileLogs_LaboratoryTaskId_CreationTime",
                table: "AppLaboratoryTaskFileLogs",
                columns: new[] { "LaboratoryTaskId", "CreationTime" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppLaboratoryTaskDocuments");

            migrationBuilder.DropTable(
                name: "AppLaboratoryTaskFileLogs");

            migrationBuilder.DropColumn(
                name: "DisplayNo",
                table: "AppSampleTestingImages");

            migrationBuilder.AlterColumn<Guid>(
                name: "SampleId",
                table: "AppSampleTestingImages",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
