using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class ContractNumberUniquePerBranch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AppTestRequests_ContractNumber",
                table: "AppTestRequests");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestRequests_BranchId_ContractNumber",
                table: "AppTestRequests",
                columns: new[] { "BranchId", "ContractNumber" },
                unique: true,
                filter: "\"ContractNumber\" IS NOT NULL AND \"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AppTestRequests_BranchId_ContractNumber",
                table: "AppTestRequests");

            // Trả lại đúng index thật trong DB (unique toàn hệ thống, tạo ở MakeTestMethodUnitNullable).
            migrationBuilder.CreateIndex(
                name: "IX_AppTestRequests_ContractNumber",
                table: "AppTestRequests",
                column: "ContractNumber",
                unique: true,
                filter: "\"ContractNumber\" IS NOT NULL AND \"IsDeleted\" = false");
        }
    }
}
