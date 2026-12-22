using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LabSpecimenManagement.Migrations
{
    /// <inheritdoc />
    public partial class ReminderIntervalMinutes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Tần suất popup nhắc việc đổi đơn vị giờ → phút: đổi tên cài đặt và nhân 60 giá trị đã lưu.
            // Giá trị hỏng (không phải số nguyên dương) thì bỏ, để về mặc định 60 phút.
            migrationBuilder.Sql(
                """
                UPDATE "AbpSettings"
                SET "Name" = 'LabSpecimenManagement.Notification.ReminderIntervalMinutes',
                    "Value" = ("Value"::bigint * 60)::text
                WHERE "Name" = 'LabSpecimenManagement.Notification.ReminderIntervalHours'
                  AND "Value" ~ '^[1-9][0-9]{0,5}$';

                DELETE FROM "AbpSettings"
                WHERE "Name" = 'LabSpecimenManagement.Notification.ReminderIntervalHours';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Phút → giờ, làm tròn lên (tối thiểu 1 giờ)
            migrationBuilder.Sql(
                """
                UPDATE "AbpSettings"
                SET "Name" = 'LabSpecimenManagement.Notification.ReminderIntervalHours',
                    "Value" = GREATEST(1, CEIL("Value"::bigint / 60.0))::bigint::text
                WHERE "Name" = 'LabSpecimenManagement.Notification.ReminderIntervalMinutes'
                  AND "Value" ~ '^[0-9]{1,9}$';

                DELETE FROM "AbpSettings"
                WHERE "Name" = 'LabSpecimenManagement.Notification.ReminderIntervalMinutes';
                """);
        }
    }
}
