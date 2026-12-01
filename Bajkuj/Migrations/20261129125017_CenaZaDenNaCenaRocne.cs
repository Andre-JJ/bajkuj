using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bajkuj.Migrations
{
    /// <inheritdoc />
    public partial class CenaZaDenNaCenaRocne : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Bicykel_Cena",
                table: "Bicykle");

            migrationBuilder.RenameColumn(
                name: "CenaZaDen",
                table: "Bicykle",
                newName: "CenaRocne");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Bicykel_Cena",
                table: "Bicykle",
                sql: "CenaRocne >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Bicykel_Cena",
                table: "Bicykle");

            migrationBuilder.RenameColumn(
                name: "CenaRocne",
                table: "Bicykle",
                newName: "CenaZaDen");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Bicykel_Cena",
                table: "Bicykle",
                sql: "CenaZaDen >= 0");
        }
    }
}
