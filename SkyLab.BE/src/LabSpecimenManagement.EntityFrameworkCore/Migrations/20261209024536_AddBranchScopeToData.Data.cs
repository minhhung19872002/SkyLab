using System.Linq;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <summary>
    /// Dữ liệu có sẵn trước khi có tính năng chi nhánh → dồn hết vào chi nhánh khởi tạo "CN01".
    /// <list type="number">
    /// <item>Tạo chi nhánh khởi tạo (Id cố định = BranchConsts.InitialBranchId).</item>
    /// <item>Gán BranchId cho mọi bảng dữ liệu theo chi nhánh.</item>
    /// <item>Điền snapshot mã/tên chi nhánh cho chứng từ.</item>
    /// <item>Tạo dòng phân công: user có nhóm quyền "admin" → "Tất cả chi nhánh"; user khác → CN01 kèm
    /// phòng ban/chức vụ đang lưu trên tài khoản. Nhóm quyền giữ nguyên như hiện tại.</item>
    /// </list>
    /// Chạy lặp lại an toàn (chỉ điền chỗ còn trống). BranchAssignmentDataSeedContributor làm lại bước 4 cho user tạo sau.
    /// </summary>
    public partial class AddBranchScopeToData
    {
        private const string InitialBranchId = "3a1b0000-0000-4000-8000-000000000001";
        private const string InitialBranchCode = "CN01";
        private const string InitialBranchName = "Chi nhánh chính";

        private static readonly string[] BranchTables =
        {
            "AppCostChangeHistories", "AppCustomers", "AppDepartments", "AppIndicatorGroups", "AppIndicatorImages",
            "AppIndicatorNameChangeHistories", "AppIndicatorRejectionHistories", "AppIndicators", "AppLaboratories",
            "AppLaboratoryDepartmentSupporters", "AppLaboratoryTaskIndicators", "AppLaboratoryTaskSampleReceiveds",
            "AppLaboratoryTaskSupporters", "AppLaboratoryTasks", "AppMethodChangeHistories", "AppNCRs", "AppNotes",
            "AppOrganizations", "AppPaymentHistories", "AppPublishedReports", "AppQualityIndicatorStatusHistories",
            "AppQualityManagementIndicators", "AppQualityManagementTasks", "AppQuotationSampleIndicators",
            "AppQuotationSamples", "AppQuotations", "AppReceipts", "AppRejectionHistoryImages", "AppReports",
            "AppSampleConditions", "AppSampleTestingImages", "AppSampleTypeCategories", "AppSpecimenHistories",
            "AppSpecimenTypeIndicators", "AppSpecimenTypes", "AppSpecimens", "AppStandardIndicators", "AppStandards",
            "AppStorageLocations", "AppSubcontractorCertifications", "AppSubcontractors", "AppSupplementaryTaskLogs",
            "AppSupplementaryTasks", "AppTaskAssignments", "AppTestMethodIndicators", "AppTestMethods",
            "AppTestRequestAttachments", "AppTestRequestChangeHistories", "AppTestRequestDeliveryHistories",
            "AppTestRequestIndicators", "AppTestRequestSampleAttachments", "AppTestRequestSampleIndicators",
            "AppTestRequestSamples", "AppTestRequests", "AppTestResultValueIndicators", "AppTestResultValues",
            "AppTestResults", "AppTests", "SampleIndicatorNotes"
        };

        private static readonly string[] SnapshotTables =
        {
            "AppNCRs", "AppPublishedReports", "AppQuotations", "AppReceipts", "AppReports", "AppTestRequests"
        };

        private static void BackfillInitialBranch(MigrationBuilder migrationBuilder)
        {
            // SQL dưới đây viết cho PostgreSQL (môi trường chạy thật); provider khác (SQLite test) bỏ qua.
            if (migrationBuilder.ActiveProvider != "Npgsql.EntityFrameworkCore.PostgreSQL")
            {
                return;
            }

            // 1. Chi nhánh khởi tạo
            migrationBuilder.Sql($@"
INSERT INTO ""AppBranches"" (""Id"", ""Code"", ""Name"", ""IsActive"", ""SortOrder"", ""ExtraProperties"", ""ConcurrencyStamp"", ""CreationTime"", ""IsDeleted"")
SELECT '{InitialBranchId}'::uuid, '{InitialBranchCode}', '{InitialBranchName}', TRUE, 1, '{{}}', replace(gen_random_uuid()::text, '-', ''), now() AT TIME ZONE 'UTC', FALSE
WHERE NOT EXISTS (SELECT 1 FROM ""AppBranches"" WHERE ""Id"" = '{InitialBranchId}'::uuid);");

            // 2. Dữ liệu cũ thuộc chi nhánh khởi tạo
            migrationBuilder.Sql(string.Join("\n", BranchTables.Select(t =>
                $@"UPDATE ""{t}"" SET ""BranchId"" = '{InitialBranchId}'::uuid WHERE ""BranchId"" IS NULL;")));

            // 3. Snapshot chi nhánh trên chứng từ
            migrationBuilder.Sql(string.Join("\n", SnapshotTables.Select(t => $@"
UPDATE ""{t}"" d SET ""BranchCode"" = b.""Code"", ""BranchName"" = b.""Name""
FROM ""AppBranches"" b
WHERE b.""Id"" = d.""BranchId"" AND d.""BranchCode"" IS NULL;")));

            // 4. Phân công chi nhánh cho tài khoản hiện có (chỉ user chưa có dòng nào)
            migrationBuilder.Sql($@"
DROP TABLE IF EXISTS ""__branch_seed"";
CREATE TEMP TABLE ""__branch_seed"" AS
SELECT
    gen_random_uuid() AS ""AssignmentId"",
    u.""Id"" AS ""UserId"",
    CASE WHEN EXISTS (
        SELECT 1 FROM ""AbpUserRoles"" ur JOIN ""AbpRoles"" r ON r.""Id"" = ur.""RoleId""
        WHERE ur.""UserId"" = u.""Id"" AND r.""NormalizedName"" = 'ADMIN'
    ) THEN NULL ELSE '{InitialBranchId}'::uuid END AS ""BranchId"",
    CASE WHEN (NULLIF(u.""ExtraProperties"", '')::jsonb ->> 'DepartmentId') ~* '^[0-9a-f]{{8}}-[0-9a-f]{{4}}-[0-9a-f]{{4}}-[0-9a-f]{{4}}-[0-9a-f]{{12}}$'
         THEN (NULLIF(u.""ExtraProperties"", '')::jsonb ->> 'DepartmentId')::uuid END AS ""RawDepartmentId"",
    left(NULLIF(btrim(NULLIF(u.""ExtraProperties"", '')::jsonb ->> 'Position'), ''), 100) AS ""Position""
FROM ""AbpUsers"" u
WHERE u.""IsDeleted"" = FALSE
  AND NOT EXISTS (SELECT 1 FROM ""AppUserBranchAssignments"" a WHERE a.""UserId"" = u.""Id"");

INSERT INTO ""AppUserBranchAssignments"" (""Id"", ""UserId"", ""BranchId"", ""DepartmentId"", ""Position"", ""ExtraProperties"", ""ConcurrencyStamp"", ""CreationTime"")
SELECT s.""AssignmentId"", s.""UserId"", s.""BranchId"",
       -- dòng ""Tất cả chi nhánh"" (admin) không gắn phòng ban; chỉ giữ phòng ban còn tồn tại
       CASE WHEN s.""BranchId"" IS NULL THEN NULL ELSE d.""Id"" END,
       s.""Position"", '{{}}', replace(gen_random_uuid()::text, '-', ''), now() AT TIME ZONE 'UTC'
FROM ""__branch_seed"" s
LEFT JOIN ""AppDepartments"" d ON d.""Id"" = s.""RawDepartmentId"" AND d.""IsDeleted"" = FALSE;

INSERT INTO ""AppUserBranchAssignmentRoles"" (""AssignmentId"", ""RoleId"")
SELECT DISTINCT s.""AssignmentId"", ur.""RoleId""
FROM ""__branch_seed"" s
JOIN ""AbpUserRoles"" ur ON ur.""UserId"" = s.""UserId"";

DROP TABLE ""__branch_seed"";");
        }
    }
}
