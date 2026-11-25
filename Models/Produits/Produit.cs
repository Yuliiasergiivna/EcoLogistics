using EcoLogistics.Models.Catalogues;
using EcoLogistics.Models.ClientBlock;
using EcoLogistics.Models.UserBlock;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EcoLogistics.Models.Produits
{
    public class Produit
    {
        [Key]
        [ScaffoldColumn(false)]
        public int Id_produit { get; set; }
        [DisplayName("Modèle")]
        [MaxLength(100, ErrorMessage ="Le nom de modèle ne peut pas dépasser 100 caractères")]
        public string? Modele { get; set; }
        [DisplayName("N° de série")]
        [MaxLength(64, ErrorMessage ="Le N° série ne peut pas dépasser 64 caractères")]
        public string? N_serie { get; set; }
        [DisplayName("Quantité")]
        public int? Quantite { get;set; }
        [DisplayName("Notes")]
        [MaxLength(255, ErrorMessage ="Les notes ne peut pas dépasser 255 caractères")]
        public string? Notes { get; set; }
        [DisplayName("N° de palette")]
        public int? N_palette { get; set; }
 
        [DisplayName("Date de création")]
        [DataType(DataType.Date)]
        public DateTime? Created_at { get; set; }
        [DisplayName("Date de dernière mise à jour")]
        [DataType(DataType.Date)]
        public DateTime? Updated_at { get; set; }
        [DisplayName("Est supprimé")]
        public bool Is_deleted { get; set; }

        //Clés étrangères et propriétés de navigation
        [ScaffoldColumn(false)]
        public Guid? Id_user { get; set; }
        [ForeignKey("Id_user")]
        public User? User {  get; set; }

        [ScaffoldColumn(false)]
        public Guid? Id_client { get; set; }
        [ForeignKey("Id_client")]
        public Client? Client { get; set; }

        [ScaffoldColumn(false)]
        public int? Id_code_EURAL { get; set; }
        [ForeignKey("Id_code_EURAL")]
        public CodeEURAL? CodeEURAL { get; set; }

        [ScaffoldColumn(false)]
        public int? Id_code_DR {  get; set; }
        [ForeignKey("Id_code_DR")]
        public CodeDR? CodeDR { get; set; }

        [ScaffoldColumn(false)]
        public int? Id_marque { get; set; }
        [ForeignKey("Id_marque")]
        public Marques? Marques { get; set; }

        [ScaffoldColumn(false)]
        public int? Id_colis {  get; set; }
        [ForeignKey("Id_colis")]
        public Colis? Colis { get; set; }

        [ScaffoldColumn(false)]
        public int? Id_poids { get; set; }
        [ForeignKey("Id_poids")]
        public Poids? Poids { get; set; }

        [ScaffoldColumn(false)]
        public int? Id_divers { get; set; }
        [ForeignKey("Id_divers")]
        public Divers? Divers { get; set; }


        public ICollection<ScanPalette> ScanPalettes { get; set; } = new List<ScanPalette>();

    }
}
