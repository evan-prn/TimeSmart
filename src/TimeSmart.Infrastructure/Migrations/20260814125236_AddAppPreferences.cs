using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeSmart.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAppPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AppPreferences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Email = table.Column<string>(type: "TEXT", maxLength: 320, nullable: false),
                    JobTitle = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    TimeZoneId = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    RoundingMinutes = table.Column<int>(type: "INTEGER", nullable: false),
                    DefaultBreakDuration = table.Column<TimeSpan>(type: "TEXT", nullable: false),
                    CarryOverBalanceMonthly = table.Column<bool>(type: "INTEGER", nullable: false),
                    DailyReminderEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    WeeklySummaryEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    NegativeBalanceAlertEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    ForgottenDayAlertEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    Theme = table.Column<int>(type: "INTEGER", nullable: false),
                    Accent = table.Column<int>(type: "INTEGER", nullable: false),
                    Density = table.Column<int>(type: "INTEGER", nullable: false),
                    DurationFormat = table.Column<int>(type: "INTEGER", nullable: false),
                    AutoBackupEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    ExportDirectory = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppPreferences", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "AppPreferences",
                columns: new[] { "Id", "Accent", "AutoBackupEnabled", "CarryOverBalanceMonthly", "DailyReminderEnabled", "DefaultBreakDuration", "Density", "DurationFormat", "Email", "ExportDirectory", "ForgottenDayAlertEnabled", "JobTitle", "NegativeBalanceAlertEnabled", "RoundingMinutes", "Theme", "TimeZoneId", "WeeklySummaryEnabled" },
                values: new object[] { 1, 0, true, true, true, new TimeSpan(0, 1, 0, 0, 0), 0, 0, "", "", true, "", true, 1, 1, "Romance Standard Time", false });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppPreferences");
        }
    }
}
