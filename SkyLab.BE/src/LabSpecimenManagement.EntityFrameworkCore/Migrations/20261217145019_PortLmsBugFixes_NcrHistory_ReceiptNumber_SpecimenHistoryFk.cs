using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class PortLmsBugFixes_NcrHistory_ReceiptNumber_SpecimenHistoryFk : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AppSpecimenHistories_AppSpecimens_SpecimenId",
                table: "AppSpecimenHistories");

            migrationBuilder.AddColumn<string>(
                name: "ReceiptNumber",
                table: "AppPaymentHistories",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AppNCRStatusHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NCRId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromStatus = table.Column<int>(type: "integer", nullable: true),
                    ToStatus = table.Column<int>(type: "integer", nullable: false),
                    Reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Action = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppNCRStatusHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppNCRStatusHistories_AppNCRs_NCRId",
                        column: x => x.NCRId,
                        principalTable: "AppNCRs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppPaymentHistories_ReceiptNumber",
                table: "AppPaymentHistories",
                column: "ReceiptNumber");

            migrationBuilder.CreateIndex(
                name: "IX_AppNCRStatusHistories_NCRId",
                table: "AppNCRStatusHistories",
                column: "NCRId");

            // Bug #22: lịch sử cũ gắn với bảng Specimen (không dùng) — không map được sang mẫu thực.
            // Xóa dòng mồ côi để FK mới sang AppTestRequestSamples không lỗi.
            // Sao lưu dòng mồ côi trước khi xóa (để khôi phục được nếu cần), rồi mới xóa để gắn FK mới
            migrationBuilder.Sql(@"CREATE TABLE IF NOT EXISTS ""AppSpecimenHistoriesOrphanBackup"" AS
SELECT h.* FROM ""AppSpecimenHistories"" h
WHERE NOT EXISTS (SELECT 1 FROM ""AppTestRequestSamples"" s WHERE s.""Id"" = h.""SpecimenId"");");

            migrationBuilder.Sql(@"DELETE FROM ""AppSpecimenHistories"" h
WHERE NOT EXISTS (SELECT 1 FROM ""AppTestRequestSamples"" s WHERE s.""Id"" = h.""SpecimenId"");");

            migrationBuilder.AddForeignKey(
                name: "FK_AppSpecimenHistories_AppTestRequestSamples_SpecimenId",
                table: "AppSpecimenHistories",
                column: "SpecimenId",
                principalTable: "AppTestRequestSamples",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AppSpecimenHistories_AppTestRequestSamples_SpecimenId",
                table: "AppSpecimenHistories");

            migrationBuilder.DropTable(
                name: "AppNCRStatusHistories");

            migrationBuilder.DropIndex(
                name: "IX_AppPaymentHistories_ReceiptNumber",
                table: "AppPaymentHistories");

            migrationBuilder.DropColumn(
                name: "ReceiptNumber",
                table: "AppPaymentHistories");

            migrationBuilder.Sql(@"DELETE FROM ""AppSpecimenHistories"" h
WHERE NOT EXISTS (SELECT 1 FROM ""AppSpecimens"" s WHERE s.""Id"" = h.""SpecimenId"");");

            migrationBuilder.AddForeignKey(
                name: "FK_AppSpecimenHistories_AppSpecimens_SpecimenId",
                table: "AppSpecimenHistories",
                column: "SpecimenId",
                principalTable: "AppSpecimens",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
