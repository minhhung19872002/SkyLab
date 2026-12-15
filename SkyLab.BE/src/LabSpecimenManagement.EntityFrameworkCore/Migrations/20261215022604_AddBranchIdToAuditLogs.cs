using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class AddBranchIdToAuditLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AbpAuditLogs",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AbpAuditLogs_BranchId_ExecutionTime",
                table: "AbpAuditLogs",
                columns: new[] { "BranchId", "ExecutionTime" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AbpAuditLogs_BranchId_ExecutionTime",
                table: "AbpAuditLogs");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AbpAuditLogs");
        }
    }
}
