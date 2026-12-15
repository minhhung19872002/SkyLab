using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class AddTechnicianAssignmentHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AssignedById",
                table: "AppLaboratoryTaskIndicators",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AppTechnicianAssignmentHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    LaboratoryTaskIndicatorId = table.Column<Guid>(type: "uuid", nullable: false),
                    OldTechnicianId = table.Column<Guid>(type: "uuid", nullable: true),
                    NewTechnicianId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssignedById = table.Column<Guid>(type: "uuid", nullable: true),
                    AssignedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppTechnicianAssignmentHistories", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppTechnicianAssignmentHistories_BranchId",
                table: "AppTechnicianAssignmentHistories",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTechnicianAssignmentHistories_LaboratoryTaskIndicatorId",
                table: "AppTechnicianAssignmentHistories",
                column: "LaboratoryTaskIndicatorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppTechnicianAssignmentHistories");

            migrationBuilder.DropColumn(
                name: "AssignedById",
                table: "AppLaboratoryTaskIndicators");
        }
    }
}
