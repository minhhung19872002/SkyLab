using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class SamplingTicketNoApproval_SamplerDepartment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AppSamplingTickets_BranchId_TicketNumber",
                table: "AppSamplingTickets");

            migrationBuilder.AddColumn<bool>(
                name: "IsSamplingDepartment",
                table: "AppDepartments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_AppSamplingTickets_BranchId_TicketNumber",
                table: "AppSamplingTickets",
                columns: new[] { "BranchId", "TicketNumber" });

            // Bỏ luồng phê duyệt: phiếu "Chờ duyệt" (0) / "Từ chối" (1) → "Chưa lấy mẫu" (2)
            migrationBuilder.Sql(@"
UPDATE ""AppSamplingTickets"" SET ""Status"" = 2 WHERE ""Status"" IN (0, 1);
");

            // Số phiếu lấy mẫu = số phiếu thử nghiệm (ContractNumber, rỗng thì RequestNumber), kể cả phiếu cũ nhập tay
            migrationBuilder.Sql(@"
UPDATE ""AppSamplingTickets"" t
SET ""TicketNumber"" = LEFT(COALESCE(NULLIF(TRIM(tr.""ContractNumber""), ''), tr.""RequestNumber""), 64)
FROM ""AppTestRequests"" tr
WHERE tr.""Id"" = t.""TestRequestId"";
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AppSamplingTickets_BranchId_TicketNumber",
                table: "AppSamplingTickets");

            migrationBuilder.DropColumn(
                name: "IsSamplingDepartment",
                table: "AppDepartments");

            migrationBuilder.CreateIndex(
                name: "IX_AppSamplingTickets_BranchId_TicketNumber",
                table: "AppSamplingTickets",
                columns: new[] { "BranchId", "TicketNumber" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);
        }
    }
}
