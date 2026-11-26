using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcoLogistics.Migrations
{
    /// <inheritdoc />
    public partial class AddCataloguesProduitRelations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Produits_users_Id_user",
                table: "Produits");

            migrationBuilder.DropIndex(
                name: "IX_Produits_Id_user",
                table: "Produits");

            migrationBuilder.DropColumn(
                name: "Id_user",
                table: "Produits");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "Id_user",
                table: "Produits",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.CreateIndex(
                name: "IX_Produits_Id_user",
                table: "Produits",
                column: "Id_user");

            migrationBuilder.AddForeignKey(
                name: "FK_Produits_users_Id_user",
                table: "Produits",
                column: "Id_user",
                principalTable: "users",
                principalColumn: "Id_user");
        }
    }
}
