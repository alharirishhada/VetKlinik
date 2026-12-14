using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Data.Migrations
{
    /// <inheritdoc />
    public partial class VeterinerHesabiEklendi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "KullaniciId",
                table: "Veterinerler",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Veterinerler_KullaniciId",
                table: "Veterinerler",
                column: "KullaniciId");

            migrationBuilder.AddForeignKey(
                name: "FK_Veterinerler_AspNetUsers_KullaniciId",
                table: "Veterinerler",
                column: "KullaniciId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Veterinerler_AspNetUsers_KullaniciId",
                table: "Veterinerler");

            migrationBuilder.DropIndex(
                name: "IX_Veterinerler_KullaniciId",
                table: "Veterinerler");

            migrationBuilder.DropColumn(
                name: "KullaniciId",
                table: "Veterinerler");
        }
    }
}
