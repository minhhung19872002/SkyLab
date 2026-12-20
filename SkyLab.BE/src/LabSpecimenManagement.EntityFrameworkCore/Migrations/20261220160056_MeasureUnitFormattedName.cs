using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class MeasureUnitFormattedName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FormattedName",
                table: "AppMeasureUnits",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            // ĐVT cũ chưa có định dạng: tên định dạng = tên chữ thường thoát HTML (& trước để không thoát lặp)
            migrationBuilder.Sql(
                """
                UPDATE "AppMeasureUnits"
                SET "FormattedName" = replace(replace(replace("Name", '&', '&amp;'), '<', '&lt;'), '>', '&gt;');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FormattedName",
                table: "AppMeasureUnits");
        }
    }
}
