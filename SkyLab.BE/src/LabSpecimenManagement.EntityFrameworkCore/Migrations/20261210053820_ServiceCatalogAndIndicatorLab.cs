using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class ServiceCatalogAndIndicatorLab : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Index gốc (20260201100000) tạo bằng tên đầy đủ → Postgres cắt 63 ký tự thành "...SpecimenTyp",
            // khác tên EF cắt "...SpecimenTy~" → drop cả 2 kiểu tên, IF EXISTS.
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_AppTestMethodIndicators_TestMethodId_IndicatorId_SpecimenTyp\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_AppTestMethodIndicators_TestMethodId_IndicatorId_SpecimenTy~\";");

            migrationBuilder.CreateSequence(
                name: "AppServiceCodeSeq");

            migrationBuilder.CreateSequence(
                name: "AppServiceGroupCodeSeq");

            // Mã tự sinh DV0001 / NDV0001 — quá 9999 thì không cắt số (lpad sẽ truncate)
            migrationBuilder.Sql(@"
CREATE OR REPLACE FUNCTION app_pad_code(n bigint) RETURNS text
LANGUAGE sql IMMUTABLE AS $$
    SELECT CASE WHEN n < 10000 THEN lpad(n::text, 4, '0') ELSE n::text END
$$;");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitPrice",
                table: "AppTestMethodIndicators",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "AppTestMethodIndicators",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ServiceCode",
                table: "AppTestMethodIndicators",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                defaultValueSql: "'DV' || app_pad_code(nextval('\"AppServiceCodeSeq\"'))");

            migrationBuilder.AddColumn<Guid>(
                name: "ServiceGroupId",
                table: "AppTestMethodIndicators",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SubcontractorId",
                table: "AppTestMethodIndicators",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TurnaroundDays",
                table: "AppTestMethodIndicators",
                type: "integer",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "IndicatorGroupId",
                table: "AppIndicators",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "LaboratoryId",
                table: "AppIndicators",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            // Khoa phòng chuyển từ nhóm chỉ tiêu xuống từng chỉ tiêu (nhóm thành tuỳ chọn)
            migrationBuilder.Sql(@"
UPDATE ""AppIndicators"" i
SET ""LaboratoryId"" = g.""LaboratoryId""
FROM ""AppIndicatorGroups"" g
WHERE i.""IndicatorGroupId"" = g.""Id""
  AND g.""LaboratoryId"" IS NOT NULL;");

            migrationBuilder.Sql(@"
UPDATE ""AppIndicators"" SET ""IndicatorGroupId"" = NULL
WHERE ""IndicatorGroupId"" = '00000000-0000-0000-0000-000000000000';");

            migrationBuilder.DropColumn(
                name: "LaboratoryId",
                table: "AppIndicatorGroups");

            migrationBuilder.CreateTable(
                name: "AppServiceGroups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'NDV' || app_pad_code(nextval('\"AppServiceGroupCodeSeq\"'))"),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    ExtraProperties = table.Column<string>(type: "text", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppServiceGroups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppServicePriceVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    TestMethodIndicatorId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TurnaroundDays = table.Column<int>(type: "integer", nullable: true),
                    EffectiveDate = table.Column<DateTime>(type: "date", nullable: true),
                    Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppServicePriceVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppServicePriceVersions_AppTestMethodIndicators_TestMethodI~",
                        column: x => x.TestMethodIndicatorId,
                        principalTable: "AppTestMethodIndicators",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AppServiceGroupLinks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    TestMethodIndicatorId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppServiceGroupLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppServiceGroupLinks_AppServiceGroups_ServiceGroupId",
                        column: x => x.ServiceGroupId,
                        principalTable: "AppServiceGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AppServiceGroupLinks_AppTestMethodIndicators_TestMethodIndi~",
                        column: x => x.TestMethodIndicatorId,
                        principalTable: "AppTestMethodIndicators",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppTestMethodIndicators_ServiceCode",
                table: "AppTestMethodIndicators",
                column: "ServiceCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppTestMethodIndicators_ServiceGroupId",
                table: "AppTestMethodIndicators",
                column: "ServiceGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestMethodIndicators_SubcontractorId",
                table: "AppTestMethodIndicators",
                column: "SubcontractorId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestMethodIndicators_TestMethodId_IndicatorId_SpecimenTy~",
                table: "AppTestMethodIndicators",
                columns: new[] { "TestMethodId", "IndicatorId", "SpecimenTypeId" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_AppIndicators_LaboratoryId",
                table: "AppIndicators",
                column: "LaboratoryId");

            migrationBuilder.CreateIndex(
                name: "IX_AppServiceGroupLinks_BranchId",
                table: "AppServiceGroupLinks",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppServiceGroupLinks_ServiceGroupId",
                table: "AppServiceGroupLinks",
                column: "ServiceGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_AppServiceGroupLinks_TestMethodIndicatorId_ServiceGroupId",
                table: "AppServiceGroupLinks",
                columns: new[] { "TestMethodIndicatorId", "ServiceGroupId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppServiceGroups_BranchId_Name",
                table: "AppServiceGroups",
                columns: new[] { "BranchId", "Name" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppServiceGroups_Code",
                table: "AppServiceGroups",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppServicePriceVersions_BranchId",
                table: "AppServicePriceVersions",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppServicePriceVersions_TestMethodIndicatorId",
                table: "AppServicePriceVersions",
                column: "TestMethodIndicatorId");

            migrationBuilder.CreateIndex(
                name: "IX_AppServicePriceVersions_TestMethodIndicatorId_EffectiveDate",
                table: "AppServicePriceVersions",
                columns: new[] { "TestMethodIndicatorId", "EffectiveDate" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.AddForeignKey(
                name: "FK_AppTestMethodIndicators_AppServiceGroups_ServiceGroupId",
                table: "AppTestMethodIndicators",
                column: "ServiceGroupId",
                principalTable: "AppServiceGroups",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            // Mỗi dịch vụ hiện có → 1 phiên bản giá gốc (EffectiveDate NULL) = đơn giá hiện tại
            migrationBuilder.Sql(@"
INSERT INTO ""AppServicePriceVersions""
    (""Id"", ""BranchId"", ""TestMethodIndicatorId"", ""UnitPrice"", ""TurnaroundDays"", ""EffectiveDate"", ""Note"", ""CreationTime"", ""IsDeleted"")
SELECT gen_random_uuid(), tmi.""BranchId"", tmi.""Id"", COALESCE(tmi.""UnitPrice"", 0), NULL, NULL, 'Giá gốc', now(), false
FROM ""AppTestMethodIndicators"" tmi;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AppTestMethodIndicators_AppServiceGroups_ServiceGroupId",
                table: "AppTestMethodIndicators");

            migrationBuilder.DropTable(
                name: "AppServiceGroupLinks");

            migrationBuilder.DropTable(
                name: "AppServicePriceVersions");

            migrationBuilder.DropTable(
                name: "AppServiceGroups");

            migrationBuilder.DropIndex(
                name: "IX_AppTestMethodIndicators_ServiceCode",
                table: "AppTestMethodIndicators");

            migrationBuilder.DropIndex(
                name: "IX_AppTestMethodIndicators_ServiceGroupId",
                table: "AppTestMethodIndicators");

            migrationBuilder.DropIndex(
                name: "IX_AppTestMethodIndicators_SubcontractorId",
                table: "AppTestMethodIndicators");

            migrationBuilder.DropIndex(
                name: "IX_AppTestMethodIndicators_TestMethodId_IndicatorId_SpecimenTy~",
                table: "AppTestMethodIndicators");

            migrationBuilder.DropIndex(
                name: "IX_AppIndicators_LaboratoryId",
                table: "AppIndicators");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "AppTestMethodIndicators");

            migrationBuilder.DropColumn(
                name: "ServiceCode",
                table: "AppTestMethodIndicators");

            migrationBuilder.DropColumn(
                name: "ServiceGroupId",
                table: "AppTestMethodIndicators");

            migrationBuilder.DropColumn(
                name: "SubcontractorId",
                table: "AppTestMethodIndicators");

            migrationBuilder.DropColumn(
                name: "TurnaroundDays",
                table: "AppTestMethodIndicators");

            migrationBuilder.DropColumn(
                name: "LaboratoryId",
                table: "AppIndicators");

            migrationBuilder.DropSequence(
                name: "AppServiceCodeSeq");

            migrationBuilder.DropSequence(
                name: "AppServiceGroupCodeSeq");

            migrationBuilder.Sql("DROP FUNCTION IF EXISTS app_pad_code(bigint);");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitPrice",
                table: "AppTestMethodIndicators",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "IndicatorGroupId",
                table: "AppIndicators",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LaboratoryId",
                table: "AppIndicatorGroups",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppTestMethodIndicators_TestMethodId_IndicatorId_SpecimenTy~",
                table: "AppTestMethodIndicators",
                columns: new[] { "TestMethodId", "IndicatorId", "SpecimenTypeId" },
                unique: true);
        }
    }
}
