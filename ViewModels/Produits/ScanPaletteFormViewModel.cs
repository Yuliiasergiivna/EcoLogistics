using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace EcoLogistics.ViewModels.Produits
{
    public class ScanPaletteFormViewModel
    {
        [ScaffoldColumn(false)]
        public int Id_scan { get; set; }

        [DisplayName("Code / Article scanné : ")]
        [MaxLength(100, ErrorMessage = "Le code scanné ne peut pas dépasser 100 caractères.")]
        public string? Code_scanne { get; set; }

        [DisplayName("Opérateur : ")]
        [MaxLength(100, ErrorMessage = "Le nom d'opérateur ne peut pas dépasser 100 caractères.")]
        public string? Operateur { get; set; }

        [DisplayName("Poids scanné : ")]
        [Range(0, 999999.99, ErrorMessage = "Le poids scanné doit être positif.")]
        public decimal? Poids_scanne { get; set; }

        [DisplayName("Remarque : ")]
        [MaxLength(100, ErrorMessage = "La remarque ne peut pas dépasser 100 caractères.")]
        public string? Remarque { get; set; }

        [DisplayName("Date de début de scanne : ")]
        [DataType(DataType.Date)]
        public DateTime? Date_debut { get; set; }

        [DisplayName("Date de fin de scanne : ")]
        [DataType(DataType.Date)]
        public DateTime? Date_fin { get; set; }

        // --- Liaisons ---
        [ScaffoldColumn(false)]
        public Guid? Id_user { get; set; }

        [ScaffoldColumn(false)]
        public int? Id_produit { get; set; }

        [ScaffoldColumn(false)]
        public int? Id_colis { get; set; }

        // --- Listes déroulantes ---
        [DisplayName("Utilisateur : ")]
        public IEnumerable<SelectListItem>? UserList { get; set; }

        [DisplayName("Produit : ")]
        public IEnumerable<SelectListItem>? ProduitList { get; set; }

        [DisplayName("Colis : ")]
        public IEnumerable<SelectListItem>? ColisList { get; set; }
    }
}
