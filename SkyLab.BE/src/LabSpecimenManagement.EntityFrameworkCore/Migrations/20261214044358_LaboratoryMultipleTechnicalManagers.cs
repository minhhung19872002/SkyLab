using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <summary>
    /// Khoa phòng / nhiệm vụ PTN có nhiều Quản lý kỹ thuật: TechnicalManagerId (uuid) → TechnicalManagerIds (uuid[]).
    /// Giữ dữ liệu: QLKT hiện có được chép thành phần tử đầu của mảng trước khi xoá cột cũ.
    /// </summary>
    public partial class LaboratoryMultipleTechnicalManagers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<List<Guid>>(
                name: "TechnicalManagerIds",
                table: "AppLaboratoryTasks",
                type: "uuid[]",
                nullable: false,
                defaultValueSql: "'{}'::uuid[]");

            migrationBuilder.AddColumn<List<Guid>>(
                name: "TechnicalManagerIds",
                table: "AppLaboratories",
                type: "uuid[]",
                nullable: false,
                defaultValueSql: "'{}'::uuid[]");

            migrationBuilder.Sql(@"
UPDATE ""AppLaboratories""
SET ""TechnicalManagerIds"" = ARRAY[""TechnicalManagerId""]
WHERE ""TechnicalManagerId"" IS NOT NULL;

UPDATE ""AppLaboratoryTasks""
SET ""TechnicalManagerIds"" = ARRAY[""TechnicalManagerId""]
WHERE ""TechnicalManagerId"" IS NOT NULL;");

            migrationBuilder.DropIndex(
                name: "IX_AppLaboratoryTasks_TechnicalManagerId",
                table: "AppLaboratoryTasks");

            migrationBuilder.DropColumn(
                name: "TechnicalManagerId",
                table: "AppLaboratoryTasks");

            migrationBuilder.DropColumn(
                name: "TechnicalManagerId",
                table: "AppLaboratories");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TechnicalManagerId",
                table: "AppLaboratoryTasks",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TechnicalManagerId",
                table: "AppLaboratories",
                type: "uuid",
                nullable: true);

            // Quay lại 1 QLKT: giữ người đầu tiên trong danh sách
            migrationBuilder.Sql(@"
UPDATE ""AppLaboratories"" SET ""TechnicalManagerId"" = ""TechnicalManagerIds""[1];
UPDATE ""AppLaboratoryTasks"" SET ""TechnicalManagerId"" = ""TechnicalManagerIds""[1];");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTasks_TechnicalManagerId",
                table: "AppLaboratoryTasks",
                column: "TechnicalManagerId");

            migrationBuilder.DropColumn(
                name: "TechnicalManagerIds",
                table: "AppLaboratoryTasks");

            migrationBuilder.DropColumn(
                name: "TechnicalManagerIds",
                table: "AppLaboratories");
        }
    }
}
