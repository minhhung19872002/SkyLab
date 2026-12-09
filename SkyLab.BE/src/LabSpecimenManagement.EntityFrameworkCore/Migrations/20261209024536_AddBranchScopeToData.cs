using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class AddBranchScopeToData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AppTestResultValues_Code",
                table: "AppTestResultValues");

            migrationBuilder.DropIndex(
                name: "IX_AppTestMethods_Code",
                table: "AppTestMethods");

            migrationBuilder.DropIndex(
                name: "IX_AppTaskAssignments_TaskNumber",
                table: "AppTaskAssignments");

            migrationBuilder.DropIndex(
                name: "IX_AppSubcontractors_Code",
                table: "AppSubcontractors");

            migrationBuilder.DropIndex(
                name: "IX_AppStorageLocations_Code",
                table: "AppStorageLocations");

            migrationBuilder.DropIndex(
                name: "IX_AppStandards_Code",
                table: "AppStandards");

            migrationBuilder.DropIndex(
                name: "IX_AppSpecimenTypes_Code",
                table: "AppSpecimenTypes");

            migrationBuilder.DropIndex(
                name: "IX_AppReports_ReportNumber",
                table: "AppReports");

            migrationBuilder.DropIndex(
                name: "IX_AppQuotations_QuotationNumber",
                table: "AppQuotations");

            migrationBuilder.DropIndex(
                name: "IX_AppNotes_Code",
                table: "AppNotes");

            migrationBuilder.DropIndex(
                name: "IX_AppNCRs_NCRNumber",
                table: "AppNCRs");

            migrationBuilder.DropIndex(
                name: "IX_AppLaboratories_Code",
                table: "AppLaboratories");

            migrationBuilder.DropIndex(
                name: "IX_AppIndicators_Code",
                table: "AppIndicators");

            migrationBuilder.DropIndex(
                name: "IX_AppIndicatorGroups_Name",
                table: "AppIndicatorGroups");

            migrationBuilder.DropIndex(
                name: "IX_AppDepartments_Code",
                table: "AppDepartments");

            migrationBuilder.DropIndex(
                name: "IX_AppCustomers_Code",
                table: "AppCustomers");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "SampleIndicatorNotes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppTests",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppTestResultValues",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppTestResultValueIndicators",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppTestResults",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppTestRequestSamples",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppTestRequestSampleIndicators",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppTestRequestSampleAttachments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BranchCode",
                table: "AppTestRequests",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppTestRequests",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BranchName",
                table: "AppTestRequests",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppTestRequestIndicators",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppTestRequestDeliveryHistories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppTestRequestChangeHistories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppTestRequestAttachments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppTestMethods",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppTestMethodIndicators",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppTaskAssignments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppSupplementaryTasks",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppSupplementaryTaskLogs",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppSubcontractors",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppSubcontractorCertifications",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppStorageLocations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppStandards",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppStandardIndicators",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppSpecimenTypes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppSpecimenTypeIndicators",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppSpecimens",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppSpecimenHistories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppSampleTypeCategories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppSampleTestingImages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppSampleConditions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BranchCode",
                table: "AppReports",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppReports",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BranchName",
                table: "AppReports",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppRejectionHistoryImages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BranchCode",
                table: "AppReceipts",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppReceipts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BranchName",
                table: "AppReceipts",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppQuotationSamples",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppQuotationSampleIndicators",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BranchCode",
                table: "AppQuotations",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppQuotations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BranchName",
                table: "AppQuotations",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppQualityManagementTasks",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppQualityManagementIndicators",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppQualityIndicatorStatusHistories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BranchCode",
                table: "AppPublishedReports",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppPublishedReports",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BranchName",
                table: "AppPublishedReports",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppPaymentHistories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppOrganizations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppNotes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BranchCode",
                table: "AppNCRs",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppNCRs",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BranchName",
                table: "AppNCRs",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppMethodChangeHistories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppLaboratoryTaskSupporters",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppLaboratoryTaskSampleReceiveds",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppLaboratoryTasks",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppLaboratoryTaskIndicators",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppLaboratoryDepartmentSupporters",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppLaboratories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppIndicators",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppIndicatorRejectionHistories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppIndicatorNameChangeHistories",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppIndicatorImages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppIndicatorGroups",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppDepartments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppCustomers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                table: "AppCostChangeHistories",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SampleIndicatorNotes_BranchId",
                table: "SampleIndicatorNotes",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTests_BranchId",
                table: "AppTests",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestResultValues_BranchId_Code",
                table: "AppTestResultValues",
                columns: new[] { "BranchId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppTestResultValueIndicators_BranchId",
                table: "AppTestResultValueIndicators",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestResults_BranchId",
                table: "AppTestResults",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestRequestSamples_BranchId",
                table: "AppTestRequestSamples",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestRequestSampleIndicators_BranchId",
                table: "AppTestRequestSampleIndicators",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestRequestSampleAttachments_BranchId",
                table: "AppTestRequestSampleAttachments",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestRequests_BranchId",
                table: "AppTestRequests",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestRequestIndicators_BranchId",
                table: "AppTestRequestIndicators",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestRequestDeliveryHistories_BranchId",
                table: "AppTestRequestDeliveryHistories",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestRequestChangeHistories_BranchId",
                table: "AppTestRequestChangeHistories",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestRequestAttachments_BranchId",
                table: "AppTestRequestAttachments",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestMethods_BranchId_Code",
                table: "AppTestMethods",
                columns: new[] { "BranchId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppTestMethodIndicators_BranchId",
                table: "AppTestMethodIndicators",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTaskAssignments_BranchId_TaskNumber",
                table: "AppTaskAssignments",
                columns: new[] { "BranchId", "TaskNumber" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppSupplementaryTasks_BranchId",
                table: "AppSupplementaryTasks",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSupplementaryTaskLogs_BranchId",
                table: "AppSupplementaryTaskLogs",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSubcontractors_BranchId_Code",
                table: "AppSubcontractors",
                columns: new[] { "BranchId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppSubcontractorCertifications_BranchId",
                table: "AppSubcontractorCertifications",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppStorageLocations_BranchId_Code",
                table: "AppStorageLocations",
                columns: new[] { "BranchId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppStandards_BranchId_Code",
                table: "AppStandards",
                columns: new[] { "BranchId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppStandardIndicators_BranchId",
                table: "AppStandardIndicators",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSpecimenTypes_BranchId_Code",
                table: "AppSpecimenTypes",
                columns: new[] { "BranchId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppSpecimenTypeIndicators_BranchId",
                table: "AppSpecimenTypeIndicators",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSpecimens_BranchId",
                table: "AppSpecimens",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSpecimenHistories_BranchId",
                table: "AppSpecimenHistories",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSampleTypeCategories_BranchId",
                table: "AppSampleTypeCategories",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSampleTestingImages_BranchId",
                table: "AppSampleTestingImages",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSampleConditions_BranchId",
                table: "AppSampleConditions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppReports_BranchId_ReportNumber",
                table: "AppReports",
                columns: new[] { "BranchId", "ReportNumber" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppRejectionHistoryImages_BranchId",
                table: "AppRejectionHistoryImages",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppReceipts_BranchId",
                table: "AppReceipts",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppQuotationSamples_BranchId",
                table: "AppQuotationSamples",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppQuotationSampleIndicators_BranchId",
                table: "AppQuotationSampleIndicators",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppQuotations_BranchId_QuotationNumber",
                table: "AppQuotations",
                columns: new[] { "BranchId", "QuotationNumber" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppQualityManagementTasks_BranchId",
                table: "AppQualityManagementTasks",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppQualityManagementIndicators_BranchId",
                table: "AppQualityManagementIndicators",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppQualityIndicatorStatusHistories_BranchId",
                table: "AppQualityIndicatorStatusHistories",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppPublishedReports_BranchId",
                table: "AppPublishedReports",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppPaymentHistories_BranchId",
                table: "AppPaymentHistories",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppOrganizations_BranchId",
                table: "AppOrganizations",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppNotes_BranchId_Code",
                table: "AppNotes",
                columns: new[] { "BranchId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppNCRs_BranchId_NCRNumber",
                table: "AppNCRs",
                columns: new[] { "BranchId", "NCRNumber" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppMethodChangeHistories_BranchId",
                table: "AppMethodChangeHistories",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskSupporters_BranchId",
                table: "AppLaboratoryTaskSupporters",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskSampleReceiveds_BranchId",
                table: "AppLaboratoryTaskSampleReceiveds",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTasks_BranchId",
                table: "AppLaboratoryTasks",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryTaskIndicators_BranchId",
                table: "AppLaboratoryTaskIndicators",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratoryDepartmentSupporters_BranchId",
                table: "AppLaboratoryDepartmentSupporters",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratories_BranchId_Code",
                table: "AppLaboratories",
                columns: new[] { "BranchId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppIndicators_BranchId_Code",
                table: "AppIndicators",
                columns: new[] { "BranchId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppIndicatorRejectionHistories_BranchId",
                table: "AppIndicatorRejectionHistories",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppIndicatorNameChangeHistories_BranchId",
                table: "AppIndicatorNameChangeHistories",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppIndicatorImages_BranchId",
                table: "AppIndicatorImages",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppIndicatorGroups_BranchId_Name",
                table: "AppIndicatorGroups",
                columns: new[] { "BranchId", "Name" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppDepartments_BranchId_Code",
                table: "AppDepartments",
                columns: new[] { "BranchId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppCustomers_BranchId_Code",
                table: "AppCustomers",
                columns: new[] { "BranchId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppCostChangeHistories_BranchId",
                table: "AppCostChangeHistories",
                column: "BranchId");

            BackfillInitialBranch(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SampleIndicatorNotes_BranchId",
                table: "SampleIndicatorNotes");

            migrationBuilder.DropIndex(
                name: "IX_AppTests_BranchId",
                table: "AppTests");

            migrationBuilder.DropIndex(
                name: "IX_AppTestResultValues_BranchId_Code",
                table: "AppTestResultValues");

            migrationBuilder.DropIndex(
                name: "IX_AppTestResultValueIndicators_BranchId",
                table: "AppTestResultValueIndicators");

            migrationBuilder.DropIndex(
                name: "IX_AppTestResults_BranchId",
                table: "AppTestResults");

            migrationBuilder.DropIndex(
                name: "IX_AppTestRequestSamples_BranchId",
                table: "AppTestRequestSamples");

            migrationBuilder.DropIndex(
                name: "IX_AppTestRequestSampleIndicators_BranchId",
                table: "AppTestRequestSampleIndicators");

            migrationBuilder.DropIndex(
                name: "IX_AppTestRequestSampleAttachments_BranchId",
                table: "AppTestRequestSampleAttachments");

            migrationBuilder.DropIndex(
                name: "IX_AppTestRequests_BranchId",
                table: "AppTestRequests");

            migrationBuilder.DropIndex(
                name: "IX_AppTestRequestIndicators_BranchId",
                table: "AppTestRequestIndicators");

            migrationBuilder.DropIndex(
                name: "IX_AppTestRequestDeliveryHistories_BranchId",
                table: "AppTestRequestDeliveryHistories");

            migrationBuilder.DropIndex(
                name: "IX_AppTestRequestChangeHistories_BranchId",
                table: "AppTestRequestChangeHistories");

            migrationBuilder.DropIndex(
                name: "IX_AppTestRequestAttachments_BranchId",
                table: "AppTestRequestAttachments");

            migrationBuilder.DropIndex(
                name: "IX_AppTestMethods_BranchId_Code",
                table: "AppTestMethods");

            migrationBuilder.DropIndex(
                name: "IX_AppTestMethodIndicators_BranchId",
                table: "AppTestMethodIndicators");

            migrationBuilder.DropIndex(
                name: "IX_AppTaskAssignments_BranchId_TaskNumber",
                table: "AppTaskAssignments");

            migrationBuilder.DropIndex(
                name: "IX_AppSupplementaryTasks_BranchId",
                table: "AppSupplementaryTasks");

            migrationBuilder.DropIndex(
                name: "IX_AppSupplementaryTaskLogs_BranchId",
                table: "AppSupplementaryTaskLogs");

            migrationBuilder.DropIndex(
                name: "IX_AppSubcontractors_BranchId_Code",
                table: "AppSubcontractors");

            migrationBuilder.DropIndex(
                name: "IX_AppSubcontractorCertifications_BranchId",
                table: "AppSubcontractorCertifications");

            migrationBuilder.DropIndex(
                name: "IX_AppStorageLocations_BranchId_Code",
                table: "AppStorageLocations");

            migrationBuilder.DropIndex(
                name: "IX_AppStandards_BranchId_Code",
                table: "AppStandards");

            migrationBuilder.DropIndex(
                name: "IX_AppStandardIndicators_BranchId",
                table: "AppStandardIndicators");

            migrationBuilder.DropIndex(
                name: "IX_AppSpecimenTypes_BranchId_Code",
                table: "AppSpecimenTypes");

            migrationBuilder.DropIndex(
                name: "IX_AppSpecimenTypeIndicators_BranchId",
                table: "AppSpecimenTypeIndicators");

            migrationBuilder.DropIndex(
                name: "IX_AppSpecimens_BranchId",
                table: "AppSpecimens");

            migrationBuilder.DropIndex(
                name: "IX_AppSpecimenHistories_BranchId",
                table: "AppSpecimenHistories");

            migrationBuilder.DropIndex(
                name: "IX_AppSampleTypeCategories_BranchId",
                table: "AppSampleTypeCategories");

            migrationBuilder.DropIndex(
                name: "IX_AppSampleTestingImages_BranchId",
                table: "AppSampleTestingImages");

            migrationBuilder.DropIndex(
                name: "IX_AppSampleConditions_BranchId",
                table: "AppSampleConditions");

            migrationBuilder.DropIndex(
                name: "IX_AppReports_BranchId_ReportNumber",
                table: "AppReports");

            migrationBuilder.DropIndex(
                name: "IX_AppRejectionHistoryImages_BranchId",
                table: "AppRejectionHistoryImages");

            migrationBuilder.DropIndex(
                name: "IX_AppReceipts_BranchId",
                table: "AppReceipts");

            migrationBuilder.DropIndex(
                name: "IX_AppQuotationSamples_BranchId",
                table: "AppQuotationSamples");

            migrationBuilder.DropIndex(
                name: "IX_AppQuotationSampleIndicators_BranchId",
                table: "AppQuotationSampleIndicators");

            migrationBuilder.DropIndex(
                name: "IX_AppQuotations_BranchId_QuotationNumber",
                table: "AppQuotations");

            migrationBuilder.DropIndex(
                name: "IX_AppQualityManagementTasks_BranchId",
                table: "AppQualityManagementTasks");

            migrationBuilder.DropIndex(
                name: "IX_AppQualityManagementIndicators_BranchId",
                table: "AppQualityManagementIndicators");

            migrationBuilder.DropIndex(
                name: "IX_AppQualityIndicatorStatusHistories_BranchId",
                table: "AppQualityIndicatorStatusHistories");

            migrationBuilder.DropIndex(
                name: "IX_AppPublishedReports_BranchId",
                table: "AppPublishedReports");

            migrationBuilder.DropIndex(
                name: "IX_AppPaymentHistories_BranchId",
                table: "AppPaymentHistories");

            migrationBuilder.DropIndex(
                name: "IX_AppOrganizations_BranchId",
                table: "AppOrganizations");

            migrationBuilder.DropIndex(
                name: "IX_AppNotes_BranchId_Code",
                table: "AppNotes");

            migrationBuilder.DropIndex(
                name: "IX_AppNCRs_BranchId_NCRNumber",
                table: "AppNCRs");

            migrationBuilder.DropIndex(
                name: "IX_AppMethodChangeHistories_BranchId",
                table: "AppMethodChangeHistories");

            migrationBuilder.DropIndex(
                name: "IX_AppLaboratoryTaskSupporters_BranchId",
                table: "AppLaboratoryTaskSupporters");

            migrationBuilder.DropIndex(
                name: "IX_AppLaboratoryTaskSampleReceiveds_BranchId",
                table: "AppLaboratoryTaskSampleReceiveds");

            migrationBuilder.DropIndex(
                name: "IX_AppLaboratoryTasks_BranchId",
                table: "AppLaboratoryTasks");

            migrationBuilder.DropIndex(
                name: "IX_AppLaboratoryTaskIndicators_BranchId",
                table: "AppLaboratoryTaskIndicators");

            migrationBuilder.DropIndex(
                name: "IX_AppLaboratoryDepartmentSupporters_BranchId",
                table: "AppLaboratoryDepartmentSupporters");

            migrationBuilder.DropIndex(
                name: "IX_AppLaboratories_BranchId_Code",
                table: "AppLaboratories");

            migrationBuilder.DropIndex(
                name: "IX_AppIndicators_BranchId_Code",
                table: "AppIndicators");

            migrationBuilder.DropIndex(
                name: "IX_AppIndicatorRejectionHistories_BranchId",
                table: "AppIndicatorRejectionHistories");

            migrationBuilder.DropIndex(
                name: "IX_AppIndicatorNameChangeHistories_BranchId",
                table: "AppIndicatorNameChangeHistories");

            migrationBuilder.DropIndex(
                name: "IX_AppIndicatorImages_BranchId",
                table: "AppIndicatorImages");

            migrationBuilder.DropIndex(
                name: "IX_AppIndicatorGroups_BranchId_Name",
                table: "AppIndicatorGroups");

            migrationBuilder.DropIndex(
                name: "IX_AppDepartments_BranchId_Code",
                table: "AppDepartments");

            migrationBuilder.DropIndex(
                name: "IX_AppCustomers_BranchId_Code",
                table: "AppCustomers");

            migrationBuilder.DropIndex(
                name: "IX_AppCostChangeHistories_BranchId",
                table: "AppCostChangeHistories");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "SampleIndicatorNotes");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppTests");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppTestResultValues");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppTestResultValueIndicators");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppTestResults");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppTestRequestSamples");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppTestRequestSampleIndicators");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppTestRequestSampleAttachments");

            migrationBuilder.DropColumn(
                name: "BranchCode",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "BranchName",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppTestRequestIndicators");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppTestRequestDeliveryHistories");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppTestRequestChangeHistories");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppTestRequestAttachments");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppTestMethods");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppTestMethodIndicators");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppTaskAssignments");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppSupplementaryTasks");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppSupplementaryTaskLogs");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppSubcontractors");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppSubcontractorCertifications");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppStorageLocations");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppStandards");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppStandardIndicators");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppSpecimenTypes");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppSpecimenTypeIndicators");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppSpecimens");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppSpecimenHistories");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppSampleTypeCategories");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppSampleTestingImages");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppSampleConditions");

            migrationBuilder.DropColumn(
                name: "BranchCode",
                table: "AppReports");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppReports");

            migrationBuilder.DropColumn(
                name: "BranchName",
                table: "AppReports");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppRejectionHistoryImages");

            migrationBuilder.DropColumn(
                name: "BranchCode",
                table: "AppReceipts");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppReceipts");

            migrationBuilder.DropColumn(
                name: "BranchName",
                table: "AppReceipts");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppQuotationSamples");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppQuotationSampleIndicators");

            migrationBuilder.DropColumn(
                name: "BranchCode",
                table: "AppQuotations");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppQuotations");

            migrationBuilder.DropColumn(
                name: "BranchName",
                table: "AppQuotations");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppQualityManagementTasks");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppQualityManagementIndicators");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppQualityIndicatorStatusHistories");

            migrationBuilder.DropColumn(
                name: "BranchCode",
                table: "AppPublishedReports");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppPublishedReports");

            migrationBuilder.DropColumn(
                name: "BranchName",
                table: "AppPublishedReports");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppPaymentHistories");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppOrganizations");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppNotes");

            migrationBuilder.DropColumn(
                name: "BranchCode",
                table: "AppNCRs");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppNCRs");

            migrationBuilder.DropColumn(
                name: "BranchName",
                table: "AppNCRs");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppMethodChangeHistories");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppLaboratoryTaskSupporters");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppLaboratoryTaskSampleReceiveds");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppLaboratoryTasks");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppLaboratoryTaskIndicators");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppLaboratoryDepartmentSupporters");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppLaboratories");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppIndicators");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppIndicatorRejectionHistories");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppIndicatorNameChangeHistories");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppIndicatorImages");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppIndicatorGroups");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppDepartments");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppCustomers");

            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "AppCostChangeHistories");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestResultValues_Code",
                table: "AppTestResultValues",
                column: "Code",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestMethods_Code",
                table: "AppTestMethods",
                column: "Code",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_AppTaskAssignments_TaskNumber",
                table: "AppTaskAssignments",
                column: "TaskNumber",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_AppSubcontractors_Code",
                table: "AppSubcontractors",
                column: "Code",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_AppStorageLocations_Code",
                table: "AppStorageLocations",
                column: "Code",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_AppStandards_Code",
                table: "AppStandards",
                column: "Code",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_AppSpecimenTypes_Code",
                table: "AppSpecimenTypes",
                column: "Code",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_AppReports_ReportNumber",
                table: "AppReports",
                column: "ReportNumber",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_AppQuotations_QuotationNumber",
                table: "AppQuotations",
                column: "QuotationNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppNotes_Code",
                table: "AppNotes",
                column: "Code",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_AppNCRs_NCRNumber",
                table: "AppNCRs",
                column: "NCRNumber",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_AppLaboratories_Code",
                table: "AppLaboratories",
                column: "Code",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_AppIndicators_Code",
                table: "AppIndicators",
                column: "Code",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_AppIndicatorGroups_Name",
                table: "AppIndicatorGroups",
                column: "Name",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_AppDepartments_Code",
                table: "AppDepartments",
                column: "Code",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_AppCustomers_Code",
                table: "AppCustomers",
                column: "Code",
                unique: true,
                filter: "\"IsDeleted\" = false");
        }
    }
}
