using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bajkuj.Migrations
{
    /// <inheritdoc />
    public partial class ConversationMessaging : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Konverzacie",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    Nazov = table.Column<string>(type: "varchar(160)", maxLength: 160, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    UserId = table.Column<string>(type: "varchar(255)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    DatumVytvorenia = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Konverzacie", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Konverzacie_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "SpravyKonverzacie",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    KonverzaciaId = table.Column<int>(type: "int", nullable: false),
                    OdosielatelId = table.Column<string>(type: "varchar(255)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Text = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    DatumOdoslania = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpravyKonverzacie", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SpravyKonverzacie_AspNetUsers_OdosielatelId",
                        column: x => x.OdosielatelId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SpravyKonverzacie_Konverzacie_KonverzaciaId",
                        column: x => x.KonverzaciaId,
                        principalTable: "Konverzacie",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Konverzacie_UserId",
                table: "Konverzacie",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SpravyKonverzacie_KonverzaciaId_DatumOdoslania",
                table: "SpravyKonverzacie",
                columns: new[] { "KonverzaciaId", "DatumOdoslania" });

            migrationBuilder.CreateIndex(
                name: "IX_SpravyKonverzacie_OdosielatelId",
                table: "SpravyKonverzacie",
                column: "OdosielatelId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SpravyKonverzacie");

            migrationBuilder.DropTable(
                name: "Konverzacie");
        }
    }
}
