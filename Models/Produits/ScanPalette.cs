using EcoLogistics.Models.UserBlock;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace EcoLogistics.Models.Produits
{
    public class ScanPalette
    {
        [Key]
        [ScaffoldColumn(false)]
        public int Id_scan {  get; set; }

        [DisplayName("Code / Article scanné")]
        [MaxLength(100, ErrorMessage = "Le code scanné ne peut pas dépasser 100 caractères.")]
        public string? Code_scanne { get; set; }

        [DisplayName("Opérateur")]
        [MaxLength(100, ErrorMessage = "Le nom d'operateur ne peut pas dépasser 100 caractères")]
        public string? Operateur { get; set; }

        [DisplayName("Poids scanné")]
        [Column( TypeName = "decimal(8,2)")]
        public decimal? Poids_scanne { get; set; }

        [DisplayName("Remarque")]
        [MaxLength(100, ErrorMessage ="Le remarque ne peut pas dépasser 100 caractères")]
        public string? Remarque { get; set; }

        [DisplayName("Date de début de scanne")]
        [DataType(DataType.Date)]
        public DateTime? Date_debut { get; set; }
        [DisplayName("Date de fin de scanne")]
        [DataType(DataType.Date)]
        public DateTime? Date_fin { get; set; }

        //Clés étrangères et propriétés de navigation
        [ScaffoldColumn(false)]
        public Guid? Id_user { get; set; }
        [ForeignKey("Id_user")]
        public User? User { get; set; }

        [ScaffoldColumn(false)]
        public int? Id_produit { get; set; }
        [ForeignKey("Id_produit")]
        public Produit? Produit { get; set; }

        [ScaffoldColumn(false)]
        public int? Id_colis { get; set; }
        [ForeignKey("Id_colis")]
        public Colis? Colis { get; set; }

        //[ScaffoldColumn(false)]
        //public int? Id_fiche { get; set; }
        //[ForeignKey("Id_fiche")]
        //public Fiche? Fiche { get; set; }



    }
}
