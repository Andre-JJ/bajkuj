using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bajkuj.Migrations
{
    /// <inheritdoc />
    public partial class BicykelUpdate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CisloBicykla",
                table: "Bicykle",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "CisloKluca",
                table: "Bicykle",
                type: "varchar(20)",
                maxLength: 20,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "Poznamka",
                table: "Bicykle",
                type: "varchar(500)",
                maxLength: 500,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "VyrobneCislo",
                table: "Bicykle",
                type: "varchar(20)",
                maxLength: 20,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Bicykle_CisloBicykla",
                table: "Bicykle",
                column: "CisloBicykla",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bicykle_CisloKluca",
                table: "Bicykle",
                column: "CisloKluca");

            migrationBuilder.CreateIndex(
                name: "IX_Bicykle_VyrobneCislo",
                table: "Bicykle",
                column: "VyrobneCislo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Bicykle_CisloBicykla",
                table: "Bicykle");

            migrationBuilder.DropIndex(
                name: "IX_Bicykle_CisloKluca",
                table: "Bicykle");

            migrationBuilder.DropIndex(
                name: "IX_Bicykle_VyrobneCislo",
                table: "Bicykle");

            migrationBuilder.DropColumn(
                name: "CisloBicykla",
                table: "Bicykle");

            migrationBuilder.DropColumn(
                name: "CisloKluca",
                table: "Bicykle");

            migrationBuilder.DropColumn(
                name: "Poznamka",
                table: "Bicykle");

            migrationBuilder.DropColumn(
                name: "VyrobneCislo",
                table: "Bicykle");
        }
    }
}
