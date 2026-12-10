using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class AddSamplingTickets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SamplingMethod",
                table: "AppTestRequests",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "AppSamplingTicketLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    SamplingTicketId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<int>(type: "integer", nullable: false),
                    OldStatus = table.Column<int>(type: "integer", nullable: true),
                    NewStatus = table.Column<int>(type: "integer", nullable: true),
                    Note = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    ChangedById = table.Column<Guid>(type: "uuid", nullable: false),
                    ChangedByName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppSamplingTicketLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppSamplingTickets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    TicketNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TestRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    AppointmentDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ApprovedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ApprovedById = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedByName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    RejectedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    RejectedById = table.Column<Guid>(type: "uuid", nullable: true),
                    RejectedByName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    RejectionReason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    SamplerId = table.Column<Guid>(type: "uuid", nullable: true),
                    SamplerName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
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
                    table.PrimaryKey("PK_AppSamplingTickets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppSamplingTickets_AppTestRequests_TestRequestId",
                        column: x => x.TestRequestId,
                        principalTable: "AppTestRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AppSamplingTicketItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    SamplingTicketId = table.Column<Guid>(type: "uuid", nullable: false),
                    TestRequestSampleId = table.Column<Guid>(type: "uuid", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    SampleCode = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    SampleName = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    SpecimenTypeId = table.Column<Guid>(type: "uuid", nullable: true),
                    SpecimenTypeName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Quantity = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Condition = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    IsTaken = table.Column<bool>(type: "boolean", nullable: false),
                    TakenAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    TakenById = table.Column<Guid>(type: "uuid", nullable: true),
                    TakenByName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppSamplingTicketItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppSamplingTicketItems_AppSamplingTickets_SamplingTicketId",
                        column: x => x.SamplingTicketId,
                        principalTable: "AppSamplingTickets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AppSamplingTicketItemImages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    SamplingTicketItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppSamplingTicketItemImages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppSamplingTicketItemImages_AppSamplingTicketItems_Sampling~",
                        column: x => x.SamplingTicketItemId,
                        principalTable: "AppSamplingTicketItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppSamplingTicketItemImages_BranchId",
                table: "AppSamplingTicketItemImages",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSamplingTicketItemImages_SamplingTicketItemId",
                table: "AppSamplingTicketItemImages",
                column: "SamplingTicketItemId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSamplingTicketItems_BranchId",
                table: "AppSamplingTicketItems",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSamplingTicketItems_SamplingTicketId",
                table: "AppSamplingTicketItems",
                column: "SamplingTicketId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSamplingTicketItems_TestRequestSampleId",
                table: "AppSamplingTicketItems",
                column: "TestRequestSampleId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSamplingTicketLogs_BranchId",
                table: "AppSamplingTicketLogs",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSamplingTicketLogs_SamplingTicketId",
                table: "AppSamplingTicketLogs",
                column: "SamplingTicketId");

            migrationBuilder.CreateIndex(
                name: "IX_AppSamplingTickets_BranchId_TicketNumber",
                table: "AppSamplingTickets",
                columns: new[] { "BranchId", "TicketNumber" },
                unique: true,
                filter: "\"IsDeleted\" = false")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_AppSamplingTickets_Status_AppointmentDate",
                table: "AppSamplingTickets",
                columns: new[] { "Status", "AppointmentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_AppSamplingTickets_TestRequestId",
                table: "AppSamplingTickets",
                column: "TestRequestId",
                unique: true,
                filter: "\"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppSamplingTicketItemImages");

            migrationBuilder.DropTable(
                name: "AppSamplingTicketLogs");

            migrationBuilder.DropTable(
                name: "AppSamplingTicketItems");

            migrationBuilder.DropTable(
                name: "AppSamplingTickets");

            migrationBuilder.DropColumn(
                name: "SamplingMethod",
                table: "AppTestRequests");
        }
    }
}
