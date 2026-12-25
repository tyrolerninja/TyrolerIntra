using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TirolerbandAalburg.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSoundCheckTime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeOnly>(
                name: "SoundCheckTime",
                table: "Gigs",
                type: "time(6)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SoundCheckTime",
                table: "Gigs");
        }
    }
}
