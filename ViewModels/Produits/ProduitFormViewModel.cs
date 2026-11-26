using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace EcoLogistics.ViewModels.Produits
{
    public class ProduitFormViewModel
    {
        // --- 1. Identifiant (utilisé pour Edit) ---
        [ScaffoldColumn(false)]
        public int Id_produit { get; set; }

        // --- 2. Données principales du Produit ---
        [DisplayName("Modèle : ")]
        [MaxLength(100, ErrorMessage = "Le nom de modèle ne peut pas dépasser 100 caractères.")]
        public string? Modele { get; set; }

        [DisplayName("N° de série : ")]
        [MaxLength(64, ErrorMessage = "Le N° de série ne peut pas dépasser 64 caractères.")]
        public string? N_serie { get; set; }

        [DisplayName("Quantité : ")]
        [Range(0, int.MaxValue, ErrorMessage = "La quantité doit être un nombre positif.")]
        public int? Quantite { get; set; }

        [DisplayName("N° de palette : ")]
        [Range(0, int.MaxValue, ErrorMessage = "Le N° de palette doit être un nombre positif.")]
        public int? N_palette { get; set; }

        [DisplayName("Notes : ")]
        [MaxLength(255, ErrorMessage = "Les notes ne peuvent pas dépasser 255 caractères.")]
        public string? Notes { get; set; }

        // --- 3. Clés étrangères sélectionnées ---
        [ScaffoldColumn(false)]
        public Guid? Id_client { get; set; }
        [ScaffoldColumn(false)]
        public int? Id_colis { get; set; }
        [ScaffoldColumn(false)]
        public int? Id_code_EURAL { get; set; }
        [ScaffoldColumn(false)]
        public int? Id_code_DR { get; set; }
        [ScaffoldColumn(false)]
        public int? Id_marque { get; set; }
        [ScaffoldColumn(false)]
        public int? Id_poids { get; set; }
        [ScaffoldColumn(false)]
        public int? Id_divers { get; set; }

        // --- 4. Listes déroulantes (SelectLists pour Razor Views) ---
        [DisplayName("Client / Producteur : ")]
        public IEnumerable<SelectListItem>? ClientList { get; set; }
        [DisplayName("Colis associé : ")]
        public IEnumerable<SelectListItem>? ColisList { get; set; }
        [DisplayName("Code EURAL : ")]
        public IEnumerable<SelectListItem>? CodeEURALList { get; set; }
        [DisplayName("Code DR : ")]
        public IEnumerable<SelectListItem>? CodeDRList { get; set; }
        [DisplayName("Marque : ")]
        public IEnumerable<SelectListItem>? MarqueList { get; set; }
        [DisplayName("Poids / Désignation : ")]
        public IEnumerable<SelectListItem>? PoidsList { get; set; }
        [DisplayName("Divers : ")]
        public IEnumerable<SelectListItem>? DiversList { get; set; }
    }
}
