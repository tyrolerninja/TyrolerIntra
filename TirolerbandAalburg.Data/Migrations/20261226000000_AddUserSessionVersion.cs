using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using TirolerbandAalburg.Data;

#nullable disable

namespace TirolerbandAalburg.Data.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261226000000_AddUserSessionVersion")]
    public partial class AddUserSessionVersion : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SessionVersion",
                table: "Users",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("UPDATE Users SET SessionVersion = REPLACE(UUID(), '-', '')");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "SessionVersion", table: "Users");
        }
    }
}
