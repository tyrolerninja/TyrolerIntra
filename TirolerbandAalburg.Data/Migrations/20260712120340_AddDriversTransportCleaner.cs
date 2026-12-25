using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TirolerbandAalburg.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDriversTransportCleaner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CleanerId",
                table: "Gigs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Transport",
                table: "Gigs",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "GigDrivers",
                columns: table => new
                {
                    GigId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GigDrivers", x => new { x.GigId, x.UserId });
                    table.ForeignKey(
                        name: "FK_GigDrivers_Gigs_GigId",
                        column: x => x.GigId,
                        principalTable: "Gigs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GigDrivers_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Gigs_CleanerId",
                table: "Gigs",
                column: "CleanerId");

            migrationBuilder.CreateIndex(
                name: "IX_GigDrivers_UserId",
                table: "GigDrivers",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Gigs_Users_CleanerId",
                table: "Gigs",
                column: "CleanerId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Gigs_Users_CleanerId",
                table: "Gigs");

            migrationBuilder.DropTable(
                name: "GigDrivers");

            migrationBuilder.DropIndex(
                name: "IX_Gigs_CleanerId",
                table: "Gigs");

            migrationBuilder.DropColumn(
                name: "CleanerId",
                table: "Gigs");

            migrationBuilder.DropColumn(
                name: "Transport",
                table: "Gigs");
        }
    }
}
