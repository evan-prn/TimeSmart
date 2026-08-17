using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeSmart.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WeeklySchedules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Monday = table.Column<TimeSpan>(type: "TEXT", nullable: false),
                    Tuesday = table.Column<TimeSpan>(type: "TEXT", nullable: false),
                    Wednesday = table.Column<TimeSpan>(type: "TEXT", nullable: false),
                    Thursday = table.Column<TimeSpan>(type: "TEXT", nullable: false),
                    Friday = table.Column<TimeSpan>(type: "TEXT", nullable: false),
                    Saturday = table.Column<TimeSpan>(type: "TEXT", nullable: false),
                    Sunday = table.Column<TimeSpan>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeeklySchedules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WorkDays",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    BreakDuration = table.Column<TimeSpan>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkDays", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "WeeklySchedules",
                columns: new[] { "Id", "Friday", "Monday", "Saturday", "Sunday", "Thursday", "Tuesday", "Wednesday" },
                values: new object[] { 1, new TimeSpan(0, 7, 0, 0, 0), new TimeSpan(0, 7, 0, 0, 0), new TimeSpan(0, 0, 0, 0, 0), new TimeSpan(0, 0, 0, 0, 0), new TimeSpan(0, 7, 0, 0, 0), new TimeSpan(0, 7, 0, 0, 0), new TimeSpan(0, 7, 0, 0, 0) });

            migrationBuilder.CreateIndex(
                name: "IX_WorkDays_Date",
                table: "WorkDays",
                column: "Date",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WeeklySchedules");

            migrationBuilder.DropTable(
                name: "WorkDays");
        }
    }
}
