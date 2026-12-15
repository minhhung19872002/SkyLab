using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class AddTestRequestSampleExtraInfo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContainerNumber",
                table: "AppTestRequestSamples",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrchardCode",
                table: "AppTestRequestSamples",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PackingHouseCode",
                table: "AppTestRequestSamples",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TakenSampleCount",
                table: "AppTestRequestSamples",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TrailerNumber",
                table: "AppTestRequestSamples",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TruckPlateNumber",
                table: "AppTestRequestSamples",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContainerNumber",
                table: "AppTestRequestSamples");

            migrationBuilder.DropColumn(
                name: "OrchardCode",
                table: "AppTestRequestSamples");

            migrationBuilder.DropColumn(
                name: "PackingHouseCode",
                table: "AppTestRequestSamples");

            migrationBuilder.DropColumn(
                name: "TakenSampleCount",
                table: "AppTestRequestSamples");

            migrationBuilder.DropColumn(
                name: "TrailerNumber",
                table: "AppTestRequestSamples");

            migrationBuilder.DropColumn(
                name: "TruckPlateNumber",
                table: "AppTestRequestSamples");
        }
    }
}
