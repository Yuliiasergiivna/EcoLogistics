using EcoLogistics.ExcelImportService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoLogistics.Controllers
{
    [Authorize]
    public class ProduitImportController : Controller
    {
        private readonly ProduitImportService _produitImportService;
        private static readonly HashSet<string> _allowedExtentions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".xls", ".xlsx", ".xlsm"
        };

        public ProduitImportController(ProduitImportService produitImportService)
        {
            _produitImportService = produitImportService;
        }
        //GET
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }
        //POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin, Manager")]

        public async Task<IActionResult> Upload(IFormFile? excelFile)
        {
            if (excelFile == null || excelFile.Length == 0)
            {
                ViewBag.Error = "Veuillez sélectionner un fichier Excel.";
                return View("Index");
            }
            var extension = Path.GetExtension(excelFile.FileName);
            if (string.IsNullOrWhiteSpace(extension) || !_allowedExtentions.Contains(extension))
            {
                ViewBag.Error = "Le format du fichier doit être .xlsx, .xls ou .xlsm";
                return View("Index");
            }
            try
            {
                using var stream = excelFile.OpenReadStream();
                var (importedCount, warnings) = await _produitImportService.ImportProduitsAsync(stream);

                if (warnings.Count > 0)
                {
                    ViewBag.Warnings = warnings;
                }

                if (importedCount > 0)
                {
                    ViewBag.Success = $"Importation réussie : {importedCount} produit(s) ajouté(s).";
                }
                else if (warnings.Count == 0)
                {
                    ViewBag.Error = "Aucun produit n'a été importé.";
                }
            }
            catch (Exception ex)
            {
                var innerMessage = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                ViewBag.Error = $"Erreur lors de l'importation : {innerMessage}";
            }

            return View("Index");
        }
    }
}
