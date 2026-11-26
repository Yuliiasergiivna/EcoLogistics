using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace EcoLogistics.ViewModels.Produits
{
    public class ProduitListViewModel
    {
        // --- 1. Données principales du Produit ---
        [ScaffoldColumn(false)]
        public int Id_produit { get; set; }

        [DisplayName("Modèle : ")]
        public string? Modele { get; set; }

        [DisplayName("N° de série : ")]
        public string? N_serie { get; set; }

        [DisplayName("Quantité : ")]
        public int? Quantite { get; set; }

        [DisplayName("N° de palette : ")]
        public int? N_palette { get; set; }

        [DisplayName("Notes : ")]
        public string? Notes { get; set; }

        [DisplayName("Date de création : ")]
        public DateTime? Created_at { get; set; }

        [DisplayName("Dernière mise à jour : ")]
        public DateTime? Updated_at { get; set; }

        [DisplayName("Statut supprimé : ")]
        public bool Is_deleted { get; set; }

        // --- 2. Client ---
        [ScaffoldColumn(false)]
        public Guid? Id_client { get; set; }
        [DisplayName("Client / Producteur : ")]
        public string? Client_nom { get; set; }

        // --- 3. Catalogues (Valeurs textuelles pour l'affichage) ---
        [ScaffoldColumn(false)]
        public int? Id_code_EURAL { get; set; }
        [DisplayName("Code EURAL : ")]
        public string? Code_EURAL { get; set; }
        [ScaffoldColumn(false)]
        public int? Id_code_DR { get; set; }
        [DisplayName("Code DR : ")]
        public string? Code_DR { get; set; }
        [ScaffoldColumn(false)]
        public int? Id_marque { get; set; }
        [DisplayName("Marque : ")]
        public string? Marque_nom { get; set; }
        [ScaffoldColumn(false)]
        public int? Id_poids { get; set; }
        [DisplayName("Poids / Désignation : ")]
        public string? Poids_label { get; set; }
        [ScaffoldColumn(false)]
        public int? Id_divers { get; set; }
        [DisplayName("Divers : ")]
        public string? Divers_nom { get; set; }

        // --- 4. Colis associé ---
        [ScaffoldColumn(false)]
        public int? Id_colis { get; set; }
        [DisplayName("Colis (Contenant / Contenu) : ")]
        public string? Colis_label { get; set; }
    }
}
