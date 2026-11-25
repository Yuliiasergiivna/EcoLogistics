using EcoLogistics.Models.Catalogues;
using EcoLogistics.Models.UserBlock;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EcoLogistics.Models.Produits
{
    public class Colis
    {
        [Key]
        [ScaffoldColumn(false)]
        public int Id_colis { get; set; }
        [DisplayName("Contenant ")]
        [MaxLength(60, ErrorMessage ="Le contenu maximal ne peut pas dépasser 60 caractères")]
        public string? Contenant {  get; set; }
        [DisplayName("Contenu")]
        [MaxLength(60, ErrorMessage = "Le contenu maximal ne peut pas dépasser 60 caractères")]
        public string? Contenu { get; set; }
        [DisplayName("Accord")]
        public bool Accord {  get; set; }
        [DisplayName("HDD")]
        [MaxLength(60, ErrorMessage = "Le contenu maximal ne peut pas dépasser 60 caractères")]
        public string? HDD { get; set; }
        [DisplayName("Type")]
        [MaxLength(60, ErrorMessage = "Le contenu maximal ne peut pas dépasser 60 caractères")]
        public string? Type { get; set; }
        [DisplayName("Description des déchets")]
        [MaxLength(60, ErrorMessage = "Le contenu maximal ne peut pas dépasser 60 caractères")]
        public string? Description_dechets { get; set; }
        [DisplayName("État HDD")]
        [MaxLength(60, ErrorMessage = "Le contenu maximal ne peut pas dépasser 60 caractères")]
        public string? EtatHDD { get; set; }
        [DisplayName("Taille HDD")]
        [MaxLength(60, ErrorMessage = "Le contenu maximal ne peut pas dépasser 60 caractères")]
        public string? TailleHDD { get; set; }
        [DisplayName("Cause destruction physique")]
        [MaxLength( 100, ErrorMessage = "Le contenu maximal ne peut pas dépasser 100 caractères")]
        public string? Cause_destruction { get; set; }
        [DisplayName("Matériel")]
        [MaxLength(60, ErrorMessage = "Le contenu maximal ne peut pas dépasser 60 caractères")]
        public string? Materiel {  get; set; }
        [DisplayName("S/N Machine")]
        [MaxLength(60, ErrorMessage = "Le contenu maximal ne peut pas dépasser 60 caractères")]
        public string? S_n_machine { get; set; }
        [DisplayName("Certificat Killdisk")]
        public bool Has_certificat_killdisk { get; set; }
        [DisplayName("Simple formatage")]
        public bool Is_simple_formatage { get; set; }
        [DisplayName("Formatage 1 passe")]
        public bool Is_formatage1_passe {  get; set; }
        [DisplayName("Formatage 3 passes")]
        public bool Is_formatage3_passes { get; set; }
        [DisplayName("Destruction physique")]
        public bool Is_destruction_physique { get; set; }

        //Clés étrangères et propriétés de navigation
        [ScaffoldColumn(false)]
        public Guid? Id_perso { get; set; }
        [ForeignKey("Id_perso")]
        public Donnees_perso? Donnees_Perso { get; set; }
        [ScaffoldColumn(false)]
        public int? Id_divers { get; set; }
        [ForeignKey("Id_divers")]
        public Divers? Divers { get; set; }

        //[ScaffoldColumn(false)]
        //public int? Id_enlevement { get; set; }
        //[ForeignKey("Id_enlevement")]
        //public Enlevement? Enlevement { get; set; }
        //[ScaffoldColumn(false)]
        //public int? Id_fiche { get; set; }
        // [ForeignKey("Id_fiche")]
        //public Fiche? Fiche { get; set; }

        public ICollection<Produit> Produits { get; set; } = new List<Produit>();
    }
}
