using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class AddTestRequestCustomerRequirements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "DeliveryEmail",
                table: "AppTestRequests",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "DeliveryFax",
                table: "AppTestRequests",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "InvoiceCompanyName",
                table: "AppTestRequests",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InvoiceContactPerson",
                table: "AppTestRequests",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InvoiceEmail",
                table: "AppTestRequests",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "InvoiceIsOther",
                table: "AppTestRequests",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "InvoicePhone",
                table: "AppTestRequests",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InvoiceTaxCode",
                table: "AppTestRequests",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "OtherServiceCost",
                table: "AppTestRequests",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "PublicResultViaQr",
                table: "AppTestRequests",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ReportRecipientAddress",
                table: "AppTestRequests",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReportRecipientContactPerson",
                table: "AppTestRequests",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReportRecipientEmail",
                table: "AppTestRequests",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ReportRecipientIsOther",
                table: "AppTestRequests",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ReportRecipientName",
                table: "AppTestRequests",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReportRecipientPhone",
                table: "AppTestRequests",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SampleStorageDays",
                table: "AppTestRequests",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AppTestRequestComparisonStandards",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    TestRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    StandardId = table.Column<Guid>(type: "uuid", nullable: true),
                    Name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppTestRequestComparisonStandards", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppTestRequestComparisonStandards_AppTestRequests_TestReque~",
                        column: x => x.TestRequestId,
                        principalTable: "AppTestRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AppTestRequestOtherServices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    TestRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppTestRequestOtherServices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppTestRequestOtherServices_AppTestRequests_TestRequestId",
                        column: x => x.TestRequestId,
                        principalTable: "AppTestRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppTestRequestComparisonStandards_BranchId",
                table: "AppTestRequestComparisonStandards",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestRequestComparisonStandards_TestRequestId",
                table: "AppTestRequestComparisonStandards",
                column: "TestRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestRequestOtherServices_BranchId",
                table: "AppTestRequestOtherServices",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppTestRequestOtherServices_TestRequestId",
                table: "AppTestRequestOtherServices",
                column: "TestRequestId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppTestRequestComparisonStandards");

            migrationBuilder.DropTable(
                name: "AppTestRequestOtherServices");

            migrationBuilder.DropColumn(
                name: "DeliveryEmail",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "DeliveryFax",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "InvoiceCompanyName",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "InvoiceContactPerson",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "InvoiceEmail",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "InvoiceIsOther",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "InvoicePhone",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "InvoiceTaxCode",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "OtherServiceCost",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "PublicResultViaQr",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "ReportRecipientAddress",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "ReportRecipientContactPerson",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "ReportRecipientEmail",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "ReportRecipientIsOther",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "ReportRecipientName",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "ReportRecipientPhone",
                table: "AppTestRequests");

            migrationBuilder.DropColumn(
                name: "SampleStorageDays",
                table: "AppTestRequests");
        }
    }
}
