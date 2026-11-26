using EcoLogistics.Models.Produits;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;


namespace EcoLogistics.Models.Catalogues
{
    public class Divers
    {
        [Key]
        [ScaffoldColumn(false)]
        public int? Id_divers { get; set; }
        [DisplayName("Divers")]
        [MaxLength(100, ErrorMessage ="Le nom de divers ne peut pas dépasser 100 caractères")]
        public string? Nom { get; set; }

        public ICollection<Produit> Produits { get; set; } = new List<Produit>();
    }
}
