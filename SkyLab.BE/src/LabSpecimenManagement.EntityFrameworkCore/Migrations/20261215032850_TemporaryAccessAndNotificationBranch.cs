using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class TemporaryAccessAndNotificationBranch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BranchCode",
                table: "AppTemporaryAccessGrants",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppTemporaryAccessGrants",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BranchName",
                table: "AppTemporaryAccessGrants",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppNotifications",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppTemporaryAccessGrants_BranchId",
                table: "AppTemporaryAccessGrants",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppNotifications_UserId_BranchId_IsRead",
                table: "AppNotifications",
                columns: new[] { "UserId", "BranchId", "IsRead" });

            // Thông báo cũ: lấy chi nhánh của phiếu / nhiệm vụ được tham chiếu (kể cả bản ghi đã xoá mềm).
            // Không xác định được → để null = thông báo chung, hiện ở mọi chi nhánh.
            // Lượt cấp quyền tạm thời cũ được gán / nhân bản chi nhánh bởi BranchUserPermissionSplitter (DbMigrator seed).
            migrationBuilder.Sql(@"
UPDATE ""AppNotifications"" n SET ""BranchId"" = t.""BranchId""
FROM ""AppTestRequests"" t
WHERE n.""BranchId"" IS NULL AND n.""ReferenceType"" = 'TestRequest'
  AND lower(n.""ReferenceId"") = t.""Id""::text;

UPDATE ""AppNotifications"" n SET ""BranchId"" = t.""BranchId""
FROM ""AppLaboratoryTasks"" t
WHERE n.""BranchId"" IS NULL AND n.""ReferenceType"" IN ('LaboratoryTask', 'Testing')
  AND lower(n.""ReferenceId"") = t.""Id""::text;

UPDATE ""AppNotifications"" n SET ""BranchId"" = t.""BranchId""
FROM ""AppQualityManagementTasks"" t
WHERE n.""BranchId"" IS NULL AND n.""ReferenceType"" = 'QualityManagement'
  AND lower(n.""ReferenceId"") = t.""Id""::text;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AppTemporaryAccessGrants_BranchId",
                table: "AppTemporaryAccessGrants");

            migrationBuilder.DropIndex(
                name: "IX_AppNotifications_UserId_BranchId_IsRead",
                table: "AppNotifications");

            migrationBuilder.DropColumn(
                name: "BranchCode",
                table: "AppTemporaryAccessGrants");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppTemporaryAccessGrants");

            migrationBuilder.DropColumn(
                name: "BranchName",
                table: "AppTemporaryAccessGrants");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppNotifications");
        }
    }
}
