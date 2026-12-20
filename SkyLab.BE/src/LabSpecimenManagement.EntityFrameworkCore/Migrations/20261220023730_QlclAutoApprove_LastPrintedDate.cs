using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class QlclAutoApprove_LastPrintedDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastPrintedDate",
                table: "AppQualityManagementIndicators",
                type: "timestamp without time zone",
                nullable: true);

            // Ngày in mới nhất: dữ liệu cũ lấy theo ngày in lần đầu
            migrationBuilder.Sql(@"UPDATE ""AppQualityManagementIndicators""
SET ""LastPrintedDate"" = ""PrintedDate""
WHERE ""PrintedDate"" IS NOT NULL AND ""LastPrintedDate"" IS NULL;");

            // BA 2026-12-20: QLCL không còn duyệt KQ — chỉ tiêu đang chờ QLCL duyệt (QLKT đã duyệt) → Đã duyệt.
            // Bảng backup để tra / khôi phục nếu cần.
            migrationBuilder.Sql(@"CREATE TABLE IF NOT EXISTS ""AppQualityManagementIndicatorsPendingBackup"" AS
SELECT qi.* FROM ""AppQualityManagementIndicators"" qi
WHERE qi.""ApprovalStatus"" = 0;");

            migrationBuilder.Sql(@"INSERT INTO ""AppQualityIndicatorStatusHistories""
    (""Id"", ""BranchId"", ""Comment"", ""CreationTime"", ""CreatorId"", ""NewStatus"", ""OldStatus"", ""QualityManagementIndicatorId"")
SELECT gen_random_uuid(), qi.""BranchId"",
       'Tự động duyệt — QLCL không còn duyệt kết quả (chuyển dữ liệu)',
       LOCALTIMESTAMP, lti.""ApprovedById"", 1, 0, qi.""Id""
FROM ""AppQualityManagementIndicators"" qi
JOIN ""AppLaboratoryTaskIndicators"" lti ON lti.""Id"" = qi.""LaboratoryTaskIndicatorId""
WHERE qi.""ApprovalStatus"" = 0 AND lti.""ApprovalStatus"" = 2;");

            migrationBuilder.Sql(@"UPDATE ""AppQualityManagementIndicators"" qi
SET ""ApprovalStatus"" = 1,
    ""ApprovalDate"" = COALESCE(lti.""ApprovalDate"", LOCALTIMESTAMP),
    ""ApprovedById"" = lti.""ApprovedById"",
    ""RejectionReason"" = NULL
FROM ""AppLaboratoryTaskIndicators"" lti
WHERE lti.""Id"" = qi.""LaboratoryTaskIndicatorId""
  AND qi.""ApprovalStatus"" = 0 AND lti.""ApprovalStatus"" = 2;");

            // Tính lại trạng thái task Phê duyệt KQ đang Chờ phê duyệt:
            // hết chỉ tiêu chờ duyệt → Từ chối (còn chỉ tiêu bị QLCL từ chối cũ) / Phát hành 1 phần (đã in 1 phần) / Chờ phát hành
            migrationBuilder.Sql(@"UPDATE ""AppQualityManagementTasks"" t
SET ""Status"" = CASE
        WHEN EXISTS (SELECT 1 FROM ""AppQualityManagementIndicators"" qi
                     WHERE qi.""QualityManagementTaskId"" = t.""Id"" AND qi.""ApprovalStatus"" = 2) THEN 1
        WHEN EXISTS (SELECT 1 FROM ""AppQualityManagementIndicators"" qi
                     WHERE qi.""QualityManagementTaskId"" = t.""Id"" AND qi.""IsPrinted"" = TRUE) THEN 3
        ELSE 2
    END
WHERE t.""TaskType"" = 0 AND t.""Status"" = 0 AND t.""IsDeleted"" = FALSE
  AND NOT EXISTS (SELECT 1 FROM ""AppQualityManagementIndicators"" qi
                  WHERE qi.""QualityManagementTaskId"" = t.""Id"" AND qi.""ApprovalStatus"" = 0);");

            // Thông tin Đã duyệt KQ trên phiếu (timeline / nhắc giao BPGN) cho phiếu vừa hết chỉ tiêu chờ duyệt
            migrationBuilder.Sql(@"UPDATE ""AppTestRequests"" tr
SET ""ApprovedDate"" = x.""ApprovalDate"",
    ""ApprovedByUserId"" = x.""ApprovedById"",
    ""ApprovedByUserName"" = COALESCE(NULLIF(TRIM(COALESCE(u.""Surname"", '') || ' ' || COALESCE(u.""Name"", '')), ''), u.""UserName"")
FROM (
    SELECT DISTINCT ON (t.""TestRequestId"") t.""TestRequestId"", qi.""ApprovalDate"", qi.""ApprovedById""
    FROM ""AppQualityManagementTasks"" t
    JOIN ""AppQualityManagementIndicators"" qi ON qi.""QualityManagementTaskId"" = t.""Id""
    WHERE t.""TaskType"" = 0 AND t.""IsDeleted"" = FALSE AND t.""Status"" IN (2, 3, 4, 5)
      AND qi.""ApprovalStatus"" = 1 AND qi.""ApprovalDate"" IS NOT NULL
    ORDER BY t.""TestRequestId"", qi.""ApprovalDate"" DESC
) x
LEFT JOIN ""AbpUsers"" u ON u.""Id"" = x.""ApprovedById""
WHERE tr.""Id"" = x.""TestRequestId"" AND tr.""ApprovedDate"" IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastPrintedDate",
                table: "AppQualityManagementIndicators");
        }
    }
}
