using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TirolerbandAalburg.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMeetingFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateOnly>(
                name: "RsvpDeadline",
                table: "Gigs",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MeetingLocation",
                table: "Gigs",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<TimeOnly>(
                name: "MeetingTime",
                table: "Gigs",
                type: "time(6)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MeetingLocation",
                table: "Gigs");

            migrationBuilder.DropColumn(
                name: "MeetingTime",
                table: "Gigs");

            migrationBuilder.AlterColumn<DateTime>(
                name: "RsvpDeadline",
                table: "Gigs",
                type: "datetime(6)",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);
        }
    }
}
