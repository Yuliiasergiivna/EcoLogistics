using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcoLogistics.Migrations
{
    /// <inheritdoc />
    public partial class AddProduitsBlock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Colis",
                columns: table => new
                {
                    Id_colis = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    Contenant = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Contenu = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Accord = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    HDD = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Type = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Description_dechets = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    EtatHDD = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    TailleHDD = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Cause_destruction = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Materiel = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    S_n_machine = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Has_certificat_killdisk = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Is_simple_formatage = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Is_formatage1_passe = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Is_formatage3_passes = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Is_destruction_physique = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Id_perso = table.Column<Guid>(type: "char(36)", nullable: true, collation: "ascii_general_ci"),
                    Id_divers = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Colis", x => x.Id_colis);
                    table.ForeignKey(
                        name: "FK_Colis_Divers_Id_divers",
                        column: x => x.Id_divers,
                        principalTable: "Divers",
                        principalColumn: "Id_divers");
                    table.ForeignKey(
                        name: "FK_Colis_Donnees_persos_Id_perso",
                        column: x => x.Id_perso,
                        principalTable: "Donnees_persos",
                        principalColumn: "Id_perso");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Produits",
                columns: table => new
                {
                    Id_produit = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    Modele = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    N_serie = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Quantite = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    N_palette = table.Column<int>(type: "int", nullable: true),
                    Created_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Is_deleted = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    Id_user = table.Column<Guid>(type: "char(36)", nullable: true, collation: "ascii_general_ci"),
                    Id_client = table.Column<Guid>(type: "char(36)", nullable: true, collation: "ascii_general_ci"),
                    Id_code_EURAL = table.Column<int>(type: "int", nullable: true),
                    Id_code_DR = table.Column<int>(type: "int", nullable: true),
                    Id_marque = table.Column<int>(type: "int", nullable: true),
                    Id_colis = table.Column<int>(type: "int", nullable: true),
                    Id_poids = table.Column<int>(type: "int", nullable: true),
                    Id_divers = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Produits", x => x.Id_produit);
                    table.ForeignKey(
                        name: "FK_Produits_Clients_Id_client",
                        column: x => x.Id_client,
                        principalTable: "Clients",
                        principalColumn: "Id_client");
                    table.ForeignKey(
                        name: "FK_Produits_CodeDRs_Id_code_DR",
                        column: x => x.Id_code_DR,
                        principalTable: "CodeDRs",
                        principalColumn: "Id_code_DR");
                    table.ForeignKey(
                        name: "FK_Produits_CodeEURALs_Id_code_EURAL",
                        column: x => x.Id_code_EURAL,
                        principalTable: "CodeEURALs",
                        principalColumn: "Id_code_EURAL");
                    table.ForeignKey(
                        name: "FK_Produits_Colis_Id_colis",
                        column: x => x.Id_colis,
                        principalTable: "Colis",
                        principalColumn: "Id_colis");
                    table.ForeignKey(
                        name: "FK_Produits_Divers_Id_divers",
                        column: x => x.Id_divers,
                        principalTable: "Divers",
                        principalColumn: "Id_divers");
                    table.ForeignKey(
                        name: "FK_Produits_Marques_Id_marque",
                        column: x => x.Id_marque,
                        principalTable: "Marques",
                        principalColumn: "Id_marque");
                    table.ForeignKey(
                        name: "FK_Produits_Poids_Id_poids",
                        column: x => x.Id_poids,
                        principalTable: "Poids",
                        principalColumn: "Id_poids");
                    table.ForeignKey(
                        name: "FK_Produits_users_Id_user",
                        column: x => x.Id_user,
                        principalTable: "users",
                        principalColumn: "Id_user");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ScanPalettes",
                columns: table => new
                {
                    Id_scan = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    Operateur = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Poids_scanne = table.Column<decimal>(type: "decimal(8,2)", nullable: true),
                    Remarque = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Date_debut = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Date_fin = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Id_user = table.Column<Guid>(type: "char(36)", nullable: true, collation: "ascii_general_ci"),
                    Id_produit = table.Column<int>(type: "int", nullable: true),
                    Id_colis = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScanPalettes", x => x.Id_scan);
                    table.ForeignKey(
                        name: "FK_ScanPalettes_Colis_Id_colis",
                        column: x => x.Id_colis,
                        principalTable: "Colis",
                        principalColumn: "Id_colis");
                    table.ForeignKey(
                        name: "FK_ScanPalettes_Produits_Id_produit",
                        column: x => x.Id_produit,
                        principalTable: "Produits",
                        principalColumn: "Id_produit");
                    table.ForeignKey(
                        name: "FK_ScanPalettes_users_Id_user",
                        column: x => x.Id_user,
                        principalTable: "users",
                        principalColumn: "Id_user");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Colis_Id_divers",
                table: "Colis",
                column: "Id_divers");

            migrationBuilder.CreateIndex(
                name: "IX_Colis_Id_perso",
                table: "Colis",
                column: "Id_perso");

            migrationBuilder.CreateIndex(
                name: "IX_Produits_Id_client",
                table: "Produits",
                column: "Id_client");

            migrationBuilder.CreateIndex(
                name: "IX_Produits_Id_code_DR",
                table: "Produits",
                column: "Id_code_DR");

            migrationBuilder.CreateIndex(
                name: "IX_Produits_Id_code_EURAL",
                table: "Produits",
                column: "Id_code_EURAL");

            migrationBuilder.CreateIndex(
                name: "IX_Produits_Id_colis",
                table: "Produits",
                column: "Id_colis");

            migrationBuilder.CreateIndex(
                name: "IX_Produits_Id_divers",
                table: "Produits",
                column: "Id_divers");

            migrationBuilder.CreateIndex(
                name: "IX_Produits_Id_marque",
                table: "Produits",
                column: "Id_marque");

            migrationBuilder.CreateIndex(
                name: "IX_Produits_Id_poids",
                table: "Produits",
                column: "Id_poids");

            migrationBuilder.CreateIndex(
                name: "IX_Produits_Id_user",
                table: "Produits",
                column: "Id_user");

            migrationBuilder.CreateIndex(
                name: "IX_ScanPalettes_Id_colis",
                table: "ScanPalettes",
                column: "Id_colis");

            migrationBuilder.CreateIndex(
                name: "IX_ScanPalettes_Id_produit",
                table: "ScanPalettes",
                column: "Id_produit");

            migrationBuilder.CreateIndex(
                name: "IX_ScanPalettes_Id_user",
                table: "ScanPalettes",
                column: "Id_user");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ScanPalettes");

            migrationBuilder.DropTable(
                name: "Produits");

            migrationBuilder.DropTable(
                name: "Colis");
        }
    }
}
