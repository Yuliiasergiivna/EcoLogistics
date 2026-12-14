namespace EcoLogistics.ViewModels.Produits
{
    public class EnlevementSummaryItem
    {
        public string Tag { get; set; } = string.Empty;
        public string ClientNom { get; set; } = string.Empty;
        public int NbLignes { get; set; }
        public int TotalQuantite { get; set; }
    }
}
