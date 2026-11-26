using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcoLogistics.Migrations
{
    /// <inheritdoc />
    public partial class FixClientSiegeSocialeRelation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SiegeSociales_Clients_Id_client",
                table: "SiegeSociales");

            migrationBuilder.DropIndex(
                name: "IX_SiegeSociales_Id_client",
                table: "SiegeSociales");

            migrationBuilder.DropIndex(
                name: "IX_Clients_Id_siege",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "Id_siege",
                table: "Clients");

            migrationBuilder.CreateIndex(
                name: "IX_SiegeSociales_Id_client",
                table: "SiegeSociales",
                column: "Id_client",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_SiegeSociales_Clients_Id_client",
                table: "SiegeSociales",
                column: "Id_client",
                principalTable: "Clients",
                principalColumn: "Id_client",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SiegeSociales_Id_client",
                table: "SiegeSociales");

            migrationBuilder.AddColumn<int>(
                name: "Id_siege",
                table: "Clients",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SiegeSociales_Id_client",
                table: "SiegeSociales",
                column: "Id_client");

            migrationBuilder.CreateIndex(
                name: "IX_Clients_Id_siege",
                table: "Clients",
                column: "Id_siege");

            migrationBuilder.AddForeignKey(
                name: "FK_Clients_SiegeSociales_Id_siege",
                table: "Clients",
                column: "Id_siege",
                principalTable: "SiegeSociales",
                principalColumn: "Id_siege");
        }
    }
}
