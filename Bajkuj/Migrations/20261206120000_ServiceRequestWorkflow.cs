using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bajkuj.Migrations
{
    public partial class ServiceRequestWorkflow : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DatumRozhodnutia",
                table: "Servisy",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SpravaAdmina",
                table: "Servisy",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "Servisy",
                type: "varchar(255)",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Servisy_UserId",
                table: "Servisy",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Servisy_AspNetUsers_UserId",
                table: "Servisy",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Servisy_AspNetUsers_UserId",
                table: "Servisy");

            migrationBuilder.DropIndex(
                name: "IX_Servisy_UserId",
                table: "Servisy");

            migrationBuilder.DropColumn(
                name: "DatumRozhodnutia",
                table: "Servisy");

            migrationBuilder.DropColumn(
                name: "SpravaAdmina",
                table: "Servisy");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "Servisy");
        }
    }
}
