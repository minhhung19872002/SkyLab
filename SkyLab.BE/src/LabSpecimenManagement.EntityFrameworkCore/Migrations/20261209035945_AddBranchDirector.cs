using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class AddBranchDirector : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DirectorUserId",
                table: "AppBranches",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Province",
                table: "AppBranches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TaxCode",
                table: "AppBranches",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppBranches_DirectorUserId",
                table: "AppBranches",
                column: "DirectorUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_AppBranches_AbpUsers_DirectorUserId",
                table: "AppBranches",
                column: "DirectorUserId",
                principalTable: "AbpUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AppBranches_AbpUsers_DirectorUserId",
                table: "AppBranches");

            migrationBuilder.DropIndex(
                name: "IX_AppBranches_DirectorUserId",
                table: "AppBranches");

            migrationBuilder.DropColumn(
                name: "DirectorUserId",
                table: "AppBranches");

            migrationBuilder.DropColumn(
                name: "Province",
                table: "AppBranches");

            migrationBuilder.DropColumn(
                name: "TaxCode",
                table: "AppBranches");
        }
    }
}
