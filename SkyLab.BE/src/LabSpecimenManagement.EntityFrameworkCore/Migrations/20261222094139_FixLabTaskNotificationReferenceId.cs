using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <summary>
    /// #16: thông báo QLKT (ReferenceType = "LaboratoryTask") từng lưu nhầm id phiếu yêu cầu thay vì id công việc
    /// → bấm vào báo "Không tìm thấy công việc". Các loại bị: 2/3 Chờ phê duyệt (gửi KQ, gửi lại KQ, không thể TN),
    /// 4/5/6 QLCL từ chối/duyệt KQ. Đổi ReferenceId sang công việc (LaboratoryTask) của phiếu đó, ưu tiên:
    /// người nhận là QLKT của công việc → công việc có chỉ tiêu nêu trong nội dung → chưa xoá → tạo sớm nhất.
    /// </summary>
    public partial class FixLabTaskNotificationReferenceId : Migration
    {
        private const string Candidates = @"
    SELECT DISTINCT ON (n.""Id"") n.""Id"" AS ""NotificationId"", lt.""Id"" AS ""TaskId"", lt.""BranchId"" AS ""TaskBranchId""
    FROM ""AppNotifications"" n
    JOIN ""AppLaboratoryTasks"" lt ON lt.""TestRequestId""::text = n.""ReferenceId""
    WHERE n.""ReferenceType"" = 'LaboratoryTask'
      AND n.""Type"" IN (2, 3, 4, 5, 6)
      AND NOT EXISTS (SELECT 1 FROM ""AppLaboratoryTasks"" x WHERE x.""Id""::text = n.""ReferenceId"")
    ORDER BY n.""Id"",
        (n.""UserId"" = ANY (lt.""TechnicalManagerIds"")) DESC,
        EXISTS (SELECT 1
                FROM ""AppLaboratoryTaskIndicators"" lti
                JOIN ""AppTestRequestSampleIndicators"" si ON si.""Id"" = lti.""TestRequestSampleIndicatorId""
                WHERE lti.""LaboratoryTaskId"" = lt.""Id""
                  AND COALESCE(si.""IndicatorName"", '') <> ''
                  AND position(si.""IndicatorName"" in n.""Message"") > 0) DESC,
        lt.""IsDeleted"" ASC,
        lt.""CreationTime"" ASC";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Bảng backup để tra / khôi phục (Down dùng lại).
            migrationBuilder.Sql($@"CREATE TABLE IF NOT EXISTS ""AppNotificationsRefIdBackup"" AS
SELECT n.""Id"", n.""ReferenceId"", n.""BranchId""
FROM ""AppNotifications"" n
WHERE n.""Id"" IN (SELECT c.""NotificationId"" FROM ({Candidates}) c);");

            migrationBuilder.Sql($@"UPDATE ""AppNotifications"" n
SET ""ReferenceId"" = c.""TaskId""::text,
    ""BranchId"" = COALESCE(c.""TaskBranchId"", n.""BranchId"")
FROM ({Candidates}) c
WHERE n.""Id"" = c.""NotificationId"";");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"UPDATE ""AppNotifications"" n
SET ""ReferenceId"" = b.""ReferenceId"",
    ""BranchId"" = b.""BranchId""
FROM ""AppNotificationsRefIdBackup"" b
WHERE n.""Id"" = b.""Id"";");

            migrationBuilder.Sql(@"DROP TABLE IF EXISTS ""AppNotificationsRefIdBackup"";");
        }
    }
}
