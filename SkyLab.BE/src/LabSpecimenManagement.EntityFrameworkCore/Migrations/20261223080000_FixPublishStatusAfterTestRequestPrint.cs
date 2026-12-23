using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <summary>
    /// #19: In kết quả ở trang Phiếu yêu cầu không tính lại trạng thái HĐ bên QLCL (kẹt "Chờ phát hành")
    /// và đặt phiếu về "Chờ phê duyệt KQ" thay vì "Đã phát hành BC". Sửa dữ liệu đã kẹt:
    /// 1. Task Phê duyệt KQ đang Chờ phát hành / Phát hành 1 phần, không còn chỉ tiêu chờ duyệt, đã in ≥ 1
    ///    → tính lại giống QualityTaskStatusUpdater: in đủ số chỉ tiêu của phiếu = Đã phát hành, thiếu = Phát hành 1 phần
    ///    (bỏ dòng cha có chỉ tiêu phụ, ghép cha/con như SubIndicatorParentMatcher).
    /// 2. Phiếu có chỉ tiêu đã in mà chưa ở trạng thái từ Đã phát hành BC trở đi → Đã phát hành BC
    ///    (ngày/người phát hành = phiên bản báo cáo đầu tiên; không đụng Chờ phê duyệt thay đổi / Đã trả 1 phần / Hoàn thành / Hủy).
    /// Có bảng backup, Down khôi phục.
    /// </summary>
    public partial class FixPublishStatusAfterTestRequestPrint : Migration
    {
        // Chỉ tiêu QLCL của các task cần xét + khoá ghép cha/con
        private const string TaskRows = @"
    SELECT qi.""Id"", qi.""QualityManagementTaskId"" AS ""TaskId"", qi.""ApprovalStatus"", qi.""IsPrinted"",
           si.""TestRequestSampleId"" AS ""SampleId"", si.""IndicatorId"", ind.""ParentIndicatorId"",
           lti.""MethodId"", si.""SpecimenTypeId""
    FROM ""AppQualityManagementIndicators"" qi
    JOIN ""AppQualityManagementTasks"" t ON t.""Id"" = qi.""QualityManagementTaskId""
    LEFT JOIN ""AppLaboratoryTaskIndicators"" lti ON lti.""Id"" = qi.""LaboratoryTaskIndicatorId""
    LEFT JOIN ""AppTestRequestSampleIndicators"" si ON si.""Id"" = lti.""TestRequestSampleIndicatorId""
    LEFT JOIN ""AppIndicators"" ind ON ind.""Id"" = si.""IndicatorId""
    WHERE t.""TaskType"" = 0 AND t.""IsDeleted"" = FALSE AND t.""Status"" IN (2, 3)";

        // Chỉ tiêu của phiếu (mẫu chưa xoá) — mẫu số để biết in đủ chưa
        private const string SampleRows = @"
    SELECT si.""Id"", smp.""TestRequestId"", si.""TestRequestSampleId"" AS ""SampleId"", si.""IndicatorId"",
           ind.""ParentIndicatorId"", si.""TestMethodId"" AS ""MethodId"", si.""SpecimenTypeId""
    FROM ""AppTestRequestSampleIndicators"" si
    JOIN ""AppTestRequestSamples"" smp ON smp.""Id"" = si.""TestRequestSampleId"" AND smp.""IsDeleted"" = FALSE
    LEFT JOIN ""AppIndicators"" ind ON ind.""Id"" = si.""IndicatorId""
    WHERE smp.""TestRequestId"" IN (SELECT t.""TestRequestId"" FROM ""AppQualityManagementTasks"" t
                                    WHERE t.""TaskType"" = 0 AND t.""IsDeleted"" = FALSE AND t.""Status"" IN (2, 3))";

        /// <summary>
        /// Điều kiện "dòng p là cha có chỉ tiêu phụ" trong tập {set} (cùng phạm vi {scope}):
        /// có sub cùng mẫu + PP trỏ ParentIndicatorId về chỉ tiêu của p, và p cùng nền mẫu với sub
        /// hoặc không có dòng cha ứng viên nào cùng nền mẫu với sub (NarrowBySpecimen).
        /// </summary>
        private static string IsParentWithSubs(string set, string scope) => $@"EXISTS (
        SELECT 1 FROM {set} s
        WHERE s.""{scope}"" = p.""{scope}"" AND s.""SampleId"" = p.""SampleId""
          AND s.""ParentIndicatorId"" = p.""IndicatorId""
          AND s.""MethodId"" IS NOT DISTINCT FROM p.""MethodId""
          AND (s.""SpecimenTypeId"" IS NOT DISTINCT FROM p.""SpecimenTypeId""
               OR NOT EXISTS (SELECT 1 FROM {set} c
                              WHERE c.""{scope}"" = p.""{scope}"" AND c.""SampleId"" = p.""SampleId""
                                AND c.""IndicatorId"" = p.""IndicatorId""
                                AND c.""MethodId"" IS NOT DISTINCT FROM p.""MethodId""
                                AND c.""SpecimenTypeId"" IS NOT DISTINCT FROM s.""SpecimenTypeId"")))";

        /// <summary>Task cần đổi: ("TaskId", "OldStatus", "NewStatus")</summary>
        private static readonly string TaskFix = $@"
    WITH q AS ({TaskRows}),
    qf AS (SELECT p.* FROM q p WHERE NOT {IsParentWithSubs("q", "TaskId")}),
    agg AS (
        SELECT ""TaskId"",
               COUNT(*) FILTER (WHERE ""ApprovalStatus"" = 0) AS ""Pending"",
               COUNT(*) FILTER (WHERE ""ApprovalStatus"" = 1 AND ""IsPrinted"" = TRUE) AS ""Printed""
        FROM qf GROUP BY ""TaskId""),
    s AS ({SampleRows}),
    total AS (
        SELECT p.""TestRequestId"", COUNT(*) AS ""Total""
        FROM s p WHERE NOT {IsParentWithSubs("s", "TestRequestId")}
        GROUP BY p.""TestRequestId""),
    calc AS (
        SELECT t.""Id"" AS ""TaskId"", t.""Status"" AS ""OldStatus"",
               CASE WHEN a.""Printed"" < COALESCE(tt.""Total"", 0) THEN 3 ELSE 4 END AS ""NewStatus""
        FROM ""AppQualityManagementTasks"" t
        JOIN agg a ON a.""TaskId"" = t.""Id""
        LEFT JOIN total tt ON tt.""TestRequestId"" = t.""TestRequestId""
        WHERE t.""TaskType"" = 0 AND t.""IsDeleted"" = FALSE AND t.""Status"" IN (2, 3)
          AND a.""Pending"" = 0 AND a.""Printed"" > 0)
    SELECT * FROM calc WHERE ""NewStatus"" <> ""OldStatus""";

        /// <summary>Phiếu cần chuyển Đã phát hành BC: ("TestRequestId", "PublishedAt", "PublisherId", "PublisherName")</summary>
        private const string TestRequestFix = @"
    SELECT tr.""Id"" AS ""TestRequestId"",
           COALESCE(v.""PrintedAt"", p.""FirstPrint"", LOCALTIMESTAMP) AS ""PublishedAt"",
           v.""PrinterId"" AS ""PublisherId"", v.""PrinterName"" AS ""PublisherName""
    FROM ""AppTestRequests"" tr
    LEFT JOIN LATERAL (
        SELECT rv.""PrintedAt"", rv.""PrinterId"", rv.""PrinterName""
        FROM ""AppReportVersions"" rv
        WHERE rv.""TestRequestId"" = tr.""Id""
        ORDER BY rv.""VersionNumber""
        LIMIT 1) v ON TRUE
    LEFT JOIN LATERAL (
        SELECT MIN(COALESCE(qi.""LastPrintedDate"", qi.""PrintedDate"")) AS ""FirstPrint""
        FROM ""AppQualityManagementTasks"" t
        JOIN ""AppQualityManagementIndicators"" qi ON qi.""QualityManagementTaskId"" = t.""Id""
        WHERE t.""TestRequestId"" = tr.""Id"" AND t.""TaskType"" = 0 AND t.""IsDeleted"" = FALSE
          AND qi.""ApprovalStatus"" = 1 AND qi.""IsPrinted"" = TRUE) p ON TRUE
    WHERE tr.""IsDeleted"" = FALSE
      AND tr.""Status"" NOT IN (5, 9, 10, 14, 15)
      AND EXISTS (SELECT 1
                  FROM ""AppQualityManagementTasks"" t
                  JOIN ""AppQualityManagementIndicators"" qi ON qi.""QualityManagementTaskId"" = t.""Id""
                  WHERE t.""TestRequestId"" = tr.""Id"" AND t.""TaskType"" = 0 AND t.""IsDeleted"" = FALSE
                    AND qi.""ApprovalStatus"" = 1 AND qi.""IsPrinted"" = TRUE)";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Bảng backup để tra / khôi phục (Down dùng lại)
            migrationBuilder.Sql($@"CREATE TABLE IF NOT EXISTS ""AppQualityManagementTasksPublishFixBackup"" AS
SELECT t.""Id"", t.""Status""
FROM ""AppQualityManagementTasks"" t
WHERE t.""Id"" IN (SELECT x.""TaskId"" FROM ({TaskFix}) x);");

            migrationBuilder.Sql($@"CREATE TABLE IF NOT EXISTS ""AppTestRequestsPublishFixBackup"" AS
SELECT tr.""Id"", tr.""Status"", tr.""ReportPublishedDate"", tr.""ReportPublishedByUserId"", tr.""ReportPublishedByUserName""
FROM ""AppTestRequests"" tr
WHERE tr.""Id"" IN (SELECT x.""TestRequestId"" FROM ({TestRequestFix}) x);");

            migrationBuilder.Sql($@"UPDATE ""AppQualityManagementTasks"" t
SET ""Status"" = x.""NewStatus""
FROM ({TaskFix}) x
WHERE t.""Id"" = x.""TaskId"";");

            migrationBuilder.Sql($@"UPDATE ""AppTestRequests"" tr
SET ""Status"" = 15,
    ""ReportPublishedDate"" = COALESCE(tr.""ReportPublishedDate"", x.""PublishedAt""),
    ""ReportPublishedByUserId"" = COALESCE(tr.""ReportPublishedByUserId"", x.""PublisherId""),
    ""ReportPublishedByUserName"" = COALESCE(tr.""ReportPublishedByUserName"", x.""PublisherName"")
FROM ({TestRequestFix}) x
WHERE tr.""Id"" = x.""TestRequestId"";");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"UPDATE ""AppQualityManagementTasks"" t
SET ""Status"" = b.""Status""
FROM ""AppQualityManagementTasksPublishFixBackup"" b
WHERE t.""Id"" = b.""Id"";");

            migrationBuilder.Sql(@"UPDATE ""AppTestRequests"" tr
SET ""Status"" = b.""Status"",
    ""ReportPublishedDate"" = b.""ReportPublishedDate"",
    ""ReportPublishedByUserId"" = b.""ReportPublishedByUserId"",
    ""ReportPublishedByUserName"" = b.""ReportPublishedByUserName""
FROM ""AppTestRequestsPublishFixBackup"" b
WHERE tr.""Id"" = b.""Id"";");

            migrationBuilder.Sql(@"DROP TABLE IF EXISTS ""AppQualityManagementTasksPublishFixBackup"";");
            migrationBuilder.Sql(@"DROP TABLE IF EXISTS ""AppTestRequestsPublishFixBackup"";");
        }
    }
}
