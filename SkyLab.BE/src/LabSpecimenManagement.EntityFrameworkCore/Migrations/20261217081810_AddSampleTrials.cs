using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class AddSampleTrials : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TrialNo",
                table: "AppSampleTestingImages",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<Guid>(
                name: "SelectedResultTrialId",
                table: "AppLaboratoryTaskIndicators",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AppLaboratoryTaskIndicatorTrials",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    LaboratoryTaskId = table.Column<Guid>(type: "uuid", nullable: false),
                    LaboratoryTaskIndicatorId = table.Column<Guid>(type: "uuid", nullable: false),
                    TrialNo = table.Column<int>(type: "integer", nullable: false),
                    Result = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Note = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    TestDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    EntryDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    EnteredById = table.Column<Guid>(type: "uuid", nullable: true),
                    SubmitDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    SubmittedById = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ApprovalDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ApprovedById = table.Column<Guid>(type: "uuid", nullable: true),
                    RejectionReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    RejectedById = table.Column<Guid>(type: "uuid", nullable: true),
                    RejectedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    IsRejectedByQuality = table.Column<bool>(type: "boolean", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppLaboratoryTaskIndicatorTrials", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppLaboratoryTaskIndicatorTrials_AppLaboratoryTaskIndicator~",
                        column: x => x.LaboratoryTaskIndicatorId,
                        principalTable: "AppLaboratoryTaskIndicators",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AppLaboratoryTaskIndicatorTrialAssignees",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    LaboratoryTaskId = table.Column<Guid>(type: "uuid", nullable: false),
                    LaboratoryTaskIndicatorId = table.Column<Guid>(type: "uuid", nullable: false),
                    TrialId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignedById = table.Column<Guid>(type: "uuid", nullable: true),
                    AssignedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppLaboratoryTaskIndicatorTrialAssignees", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppLaboratoryTaskIndicatorTrialAssignees_AppLaboratoryTaskI~",
                        column: x => x.TrialId,
                        principalTable: "AppLaboratoryTaskIndicatorTrials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AppLaboratoryTaskIndicatorTrialEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    LaboratoryTaskId = table.Column<Guid>(type: "uuid", nullable: false),
                    LaboratoryTaskIndicatorId = table.Column<Guid>(type: "uuid", nullable: false),
                    TrialId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<int>(type: "integer", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: true),
                    EventDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Result = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Comment = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    UserIds = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppLaboratoryTaskIndicatorTrialEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppLaboratoryTaskIndicatorTrialEvents_AppLaboratoryTaskIndi~",
                        column: x => x.TrialId,
                        principalTable: "AppLaboratoryTaskIndicatorTrials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskIndicatorTrialAssignees_BranchId",
                table: "AppLaboratoryTaskIndicatorTrialAssignees",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskIndicatorTrialAssignees_LaboratoryTaskId",
                table: "AppLaboratoryTaskIndicatorTrialAssignees",
                column: "LaboratoryTaskId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskIndicatorTrialAssignees_LaboratoryTaskIndi~",
                table: "AppLaboratoryTaskIndicatorTrialAssignees",
                column: "LaboratoryTaskIndicatorId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskIndicatorTrialAssignees_TrialId_UserId",
                table: "AppLaboratoryTaskIndicatorTrialAssignees",
                columns: new[] { "TrialId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskIndicatorTrialAssignees_UserId_LaboratoryT~",
                table: "AppLaboratoryTaskIndicatorTrialAssignees",
                columns: new[] { "UserId", "LaboratoryTaskId" });

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskIndicatorTrialEvents_BranchId",
                table: "AppLaboratoryTaskIndicatorTrialEvents",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskIndicatorTrialEvents_LaboratoryTaskIndicat~",
                table: "AppLaboratoryTaskIndicatorTrialEvents",
                column: "LaboratoryTaskIndicatorId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskIndicatorTrialEvents_TrialId",
                table: "AppLaboratoryTaskIndicatorTrialEvents",
                column: "TrialId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskIndicatorTrials_BranchId",
                table: "AppLaboratoryTaskIndicatorTrials",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskIndicatorTrials_LaboratoryTaskId",
                table: "AppLaboratoryTaskIndicatorTrials",
                column: "LaboratoryTaskId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskIndicatorTrials_LaboratoryTaskIndicatorId_~",
                table: "AppLaboratoryTaskIndicatorTrials",
                columns: new[] { "LaboratoryTaskIndicatorId", "TrialNo" },
                unique: true);

            // ===== Dữ liệu cũ: mỗi chỉ tiêu × mẫu = mẫu thử 01, mang nguyên KQ / ngày / trạng thái duyệt =====
            // Status: Entered(1)→1, Approved(2)→2, Rejected(3)→3, còn lại (chờ TN, huỷ, từ chối TN...) → Pending(0).
            migrationBuilder.Sql(@"
INSERT INTO ""AppLaboratoryTaskIndicatorTrials""
    (""Id"", ""BranchId"", ""LaboratoryTaskId"", ""LaboratoryTaskIndicatorId"", ""TrialNo"",
     ""Result"", ""Note"", ""TestDate"", ""EntryDate"", ""EnteredById"", ""SubmitDate"", ""SubmittedById"",
     ""Status"", ""ApprovalDate"", ""ApprovedById"", ""RejectionReason"", ""RejectedById"", ""RejectedDate"",
     ""IsRejectedByQuality"", ""CreationTime"")
SELECT gen_random_uuid(), ti.""BranchId"", ti.""LaboratoryTaskId"", ti.""Id"", 1,
       ti.""Result"", NULL, ti.""TestDate"", ti.""EntryDate"", ti.""EnteredById"",
       CASE WHEN ti.""ApprovalStatus"" IN (1, 2, 3) THEN ti.""SubmitDate"" END,
       CASE WHEN ti.""ApprovalStatus"" IN (1, 2, 3) AND ti.""SubmitDate"" IS NOT NULL THEN ti.""EnteredById"" END,
       CASE ti.""ApprovalStatus"" WHEN 1 THEN 1 WHEN 2 THEN 2 WHEN 3 THEN 3 ELSE 0 END,
       CASE WHEN ti.""ApprovalStatus"" = 2 THEN ti.""ApprovalDate"" END,
       CASE WHEN ti.""ApprovalStatus"" = 2 THEN ti.""ApprovedById"" END,
       CASE WHEN ti.""ApprovalStatus"" = 3 THEN ti.""RejectionReason"" END,
       CASE WHEN ti.""ApprovalStatus"" = 3 THEN ti.""ApprovedById"" END,
       NULL,
       (ti.""ApprovalStatus"" = 3 AND ti.""IsRejectedByQuality""),
       now()
FROM ""AppLaboratoryTaskIndicators"" ti;
");

            // Người thực hiện mẫu thử 01 = KTV đang được giao của chỉ tiêu
            migrationBuilder.Sql(@"
INSERT INTO ""AppLaboratoryTaskIndicatorTrialAssignees""
    (""Id"", ""BranchId"", ""LaboratoryTaskId"", ""LaboratoryTaskIndicatorId"", ""TrialId"", ""UserId"",
     ""AssignedById"", ""AssignedDate"", ""CreationTime"")
SELECT gen_random_uuid(), t.""BranchId"", t.""LaboratoryTaskId"", t.""LaboratoryTaskIndicatorId"", t.""Id"", ti.""TechnicianId"",
       ti.""AssignedById"", COALESCE(ti.""AssignedDate"", ti.""TestDate"", now()), now()
FROM ""AppLaboratoryTaskIndicatorTrials"" t
JOIN ""AppLaboratoryTaskIndicators"" ti ON ti.""Id"" = t.""LaboratoryTaskIndicatorId""
WHERE ti.""TechnicianId"" IS NOT NULL;
");

            // Lịch sử cũ → sự kiện của mẫu thử 01: phân công, gửi KQ, từ chối (bỏ báo 'Không TN được'), duyệt
            migrationBuilder.Sql(@"
INSERT INTO ""AppLaboratoryTaskIndicatorTrialEvents""
    (""Id"", ""BranchId"", ""LaboratoryTaskId"", ""LaboratoryTaskIndicatorId"", ""TrialId"", ""EventType"",
     ""ActorId"", ""EventDate"", ""Result"", ""Comment"", ""UserIds"", ""CreationTime"")
SELECT gen_random_uuid(), a.""BranchId"", a.""LaboratoryTaskId"", a.""LaboratoryTaskIndicatorId"", a.""TrialId"", 0,
       a.""AssignedById"", a.""AssignedDate"", NULL, NULL, a.""UserId""::text, now()
FROM ""AppLaboratoryTaskIndicatorTrialAssignees"" a;

INSERT INTO ""AppLaboratoryTaskIndicatorTrialEvents""
    (""Id"", ""BranchId"", ""LaboratoryTaskId"", ""LaboratoryTaskIndicatorId"", ""TrialId"", ""EventType"",
     ""ActorId"", ""EventDate"", ""Result"", ""Comment"", ""UserIds"", ""CreationTime"")
SELECT gen_random_uuid(), t.""BranchId"", t.""LaboratoryTaskId"", t.""LaboratoryTaskIndicatorId"", t.""Id"", 2,
       t.""SubmittedById"", t.""SubmitDate"", t.""Result"", NULL, NULL, now()
FROM ""AppLaboratoryTaskIndicatorTrials"" t
WHERE t.""SubmitDate"" IS NOT NULL;

INSERT INTO ""AppLaboratoryTaskIndicatorTrialEvents""
    (""Id"", ""BranchId"", ""LaboratoryTaskId"", ""LaboratoryTaskIndicatorId"", ""TrialId"", ""EventType"",
     ""ActorId"", ""EventDate"", ""Result"", ""Comment"", ""UserIds"", ""CreationTime"")
SELECT gen_random_uuid(), t.""BranchId"", t.""LaboratoryTaskId"", t.""LaboratoryTaskIndicatorId"", t.""Id"", 4,
       h.""RejectedById"", h.""RejectedDate"", NULL, h.""RejectionReason"", NULL, now()
FROM ""AppIndicatorRejectionHistories"" h
JOIN ""AppLaboratoryTaskIndicatorTrials"" t ON t.""LaboratoryTaskIndicatorId"" = h.""IndicatorId"" AND t.""TrialNo"" = 1
WHERE h.""IsCannotTest"" = false;

INSERT INTO ""AppLaboratoryTaskIndicatorTrialEvents""
    (""Id"", ""BranchId"", ""LaboratoryTaskId"", ""LaboratoryTaskIndicatorId"", ""TrialId"", ""EventType"",
     ""ActorId"", ""EventDate"", ""Result"", ""Comment"", ""UserIds"", ""CreationTime"")
SELECT gen_random_uuid(), t.""BranchId"", t.""LaboratoryTaskId"", t.""LaboratoryTaskIndicatorId"", t.""Id"", 3,
       t.""ApprovedById"", t.""ApprovalDate"", t.""Result"", NULL, NULL, now()
FROM ""AppLaboratoryTaskIndicatorTrials"" t
WHERE t.""Status"" = 2 AND t.""ApprovalDate"" IS NOT NULL;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppLaboratoryTaskIndicatorTrialAssignees");

            migrationBuilder.DropTable(
                name: "AppLaboratoryTaskIndicatorTrialEvents");

            migrationBuilder.DropTable(
                name: "AppLaboratoryTaskIndicatorTrials");

            migrationBuilder.DropColumn(
                name: "TrialNo",
                table: "AppSampleTestingImages");

            migrationBuilder.DropColumn(
                name: "SelectedResultTrialId",
                table: "AppLaboratoryTaskIndicators");
        }
    }
}
