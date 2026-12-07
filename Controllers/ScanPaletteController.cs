using EcoLogistics.Data;
using EcoLogistics.Models.Produits;
using EcoLogistics.ViewModels.Produits;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EcoLogistics.Controllers
{
    [Authorize]
    public class ScanPaletteController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ScanPaletteController(ApplicationDbContext context)
        {
            _context = context;
        }
        // GET: Index
        [HttpGet]
        public async Task<IActionResult> Index(string? searchString, Guid? idUser, int? idProduit, int? idColis)
        {
            var query = _context.ScanPalettes
                .AsNoTracking()
                .Include(s => s.User)
                    .ThenInclude(u => u!.Donnees_perso)
                .Include(s => s.Produit)
                .Include(s => s.Colis)
                .AsQueryable();

            if(!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();
                query = query.Where(s => 
                    (s.Operateur != null && s.Operateur.Contains(searchString)) ||
                    (s.Remarque != null && s.Remarque.Contains(searchString)) ||
                    (s.Produit != null && ((s.Produit.Modele != null && s.Produit.Modele.Contains(searchString)) || 
                                            (s.Produit.N_serie != null && s.Produit.N_serie.Contains(searchString)))) ||
                    (s.Colis != null && ((s.Colis.Contenant != null && s.Colis.Contenant.Contains(searchString)) || 
                                           (s.Colis.Contenu != null && s.Colis.Contenu.Contains(searchString))))
                    );
            }

            if(idUser.HasValue)
            {
                query = query.Where(s => s.Id_user == idUser.Value);
            }

            if(idProduit.HasValue)
            {
                query = query.Where(s => s.Id_produit == idProduit.Value);
            }

            if(idColis.HasValue)
            {
                query = query.Where(s => s.Id_colis == idColis.Value);
            }

            var items = await query
                .OrderByDescending(s => s.Id_scan)
                .ToListAsync();

            return View(items);
        }
        // GET: Details
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var scan = await _context.ScanPalettes
                .AsNoTracking()
                .Include(s => s.User)
                    .ThenInclude(u => u!.Donnees_perso)
                .Include(s => s.Produit)
                .Include(s => s.Colis)
                .FirstOrDefaultAsync(s => s.Id_scan == id);

            if (scan == null)
            {
                return NotFound();
            }

            return View(scan);
        }
        // GET: ScanPalette/LookupCode?code=...
        [HttpGet]
        [Authorize(Roles = "Admin, Manager")]
        public async Task<IActionResult> LookupCode(string? code)
        {
            var trimmed = code?.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                return Json(new { found = false, isNew = false, message = "Code vide." });
            }

            var produit = await _context.Produits
                .AsNoTracking()
                .Include(p => p.Colis)
                .Where(p => !p.Is_deleted &&
                            ((p.N_serie != null && p.N_serie == trimmed) ||
                             (p.Modele != null && p.Modele == trimmed)))
                .FirstOrDefaultAsync();

            if (produit != null)
            {
                var colisLabel = produit.Colis != null
                    ? $"{produit.Colis.Contenant} - {produit.Colis.Contenu}".Trim(' ', '-')
                    : null;

                return Json(new
                {
                    found = true,
                    isNew = false,
                    idProduit = produit.Id_produit,
                    idColis = produit.Id_colis,
                    modele = produit.Modele,
                    nSerie = produit.N_serie,
                    colisLabel,
                    message = $"Produit trouvé : {produit.Modele} ({produit.N_serie ?? "sans N° série"})"
                });
            }

            var colis = await _context.Colis
                .AsNoTracking()
                .Where(c => (c.S_n_machine != null && c.S_n_machine == trimmed) ||
                            (c.Contenant != null && c.Contenant == trimmed))
                .FirstOrDefaultAsync();

            if (colis != null)
            {
                return Json(new
                {
                    found = true,
                    isNew = false,
                    idProduit = (int?)null,
                    idColis = colis.Id_colis,
                    modele = (string?)null,
                    nSerie = colis.S_n_machine,
                    colisLabel = $"{colis.Contenant} - {colis.Contenu}".Trim(' ', '-'),
                    message = $"Colis trouvé : {colis.Contenant} - {colis.Contenu}"
                });
            }

            return Json(new
            {
                found = false,
                isNew = true,
                idProduit = (int?)null,
                idColis = (int?)null,
                message = $"Nouveau code détecté (« {trimmed} ») : sera enregistré avec le scanne."
            });
        }
        // GET: Create
        [HttpGet]
        [Authorize(Roles = "Admin, Manager")]
        public async Task<IActionResult> Create()
        {
            var vm = new ScanPaletteFormViewModel
            {
                Date_debut = DateTime.Today,
            };
            await PopulateSelectListsAsync(vm);
            return View(vm);
        }

        // POST: Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin, Manager")]

        public async Task<IActionResult> Create(ScanPaletteFormViewModel vm)
        {
            ValidateDates(vm);

            if (!ModelState.IsValid)
            {
                await PopulateSelectListsAsync(vm);
                return View(vm);
            }
                var scan = new ScanPalette
                {
                    Code_scanne = vm.Code_scanne,
                    Operateur = vm.Operateur,
                    Poids_scanne = vm.Poids_scanne,
                    Remarque = vm.Remarque,
                    Date_debut = vm.Date_debut,
                    Date_fin = vm.Date_fin,
                    Id_user = vm.Id_user,
                    Id_produit = vm.Id_produit,
                    Id_colis = vm.Id_colis,
                };
                _context.ScanPalettes.Add(scan);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            
        }

        // GET: Edit
        [HttpGet]
        [Authorize(Roles = "Admin, Manager")]

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }
            var scan = await _context.ScanPalettes.FindAsync(id);
            if (scan == null)
            {
                return NotFound();
            }
            var vm = new ScanPaletteFormViewModel
            {
                Id_scan = scan.Id_scan,
                Code_scanne = scan.Code_scanne,
                Operateur = scan.Operateur,
                Poids_scanne = scan.Poids_scanne,
                Remarque = scan.Remarque,
                Date_debut = scan.Date_debut,
                Date_fin = scan.Date_fin,
                Id_user = scan.Id_user,
                Id_produit = scan.Id_produit,
                Id_colis = scan.Id_colis
            };
            await PopulateSelectListsAsync(vm);
            return View(vm);
        }

        // POST: Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin, Manager")]
        public async Task<IActionResult> Edit(int id, ScanPaletteFormViewModel vm)
        {
            if (id != vm.Id_scan)
            {
                return NotFound();
            }

            ValidateDates(vm);

            if (!ModelState.IsValid)
            {
                await PopulateSelectListsAsync(vm);
                return View(vm);
            }

            var scan = await _context.ScanPalettes.FindAsync(id);

            if (scan == null)
            {
                return NotFound();
            }

            scan.Code_scanne = vm.Code_scanne;
            scan.Operateur = vm.Operateur;
            scan.Poids_scanne = vm.Poids_scanne;
            scan.Remarque = vm.Remarque;
            scan.Date_debut = vm.Date_debut;
            scan.Date_fin = vm.Date_fin;
            scan.Id_user = vm.Id_user;
            scan.Id_produit = vm.Id_produit;
            scan.Id_colis = vm.Id_colis;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: Delete
        [HttpGet]
        [Authorize(Roles = "Admin, Manager")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }
            var scan = await _context.ScanPalettes
                .AsNoTracking()
                .Include(s => s.User)
                    .ThenInclude(u => u!.Donnees_perso)
                .Include(s => s.Produit)
                .Include(s => s.Colis)
                .FirstOrDefaultAsync(s => s.Id_scan == id);
            if (scan == null)
            {
                return NotFound();
            }
            return View(scan);
        }

        // POST: Delete
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin, Manager")]

        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var scan = await _context.ScanPalettes.FindAsync(id);
            if (scan != null)
            {
                _context.ScanPalettes.Remove(scan);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private void ValidateDates(ScanPaletteFormViewModel vm)
        {
            if(vm.Date_debut.HasValue && vm.Date_fin.HasValue && vm.Date_debut > vm.Date_fin)
            {
                ModelState.AddModelError("Date_fin", "La date de fin doit être postérieure à la date de début.");
            }
        }

        private async Task PopulateSelectListsAsync(ScanPaletteFormViewModel vm)
        {
            var users = await _context.Users
                .AsNoTracking()
                .Include(u => u.Donnees_perso)
                .OrderBy(u => u.Donnees_perso !=null ? u.Donnees_perso.Nom : u.Email)
                .ThenBy(u => u.Donnees_perso != null ? u.Donnees_perso.Prenom : u.Nickname)
                .Select(u => new
                {
                    u.Id_user,
                    u.Nickname,
                    Nom = u.Donnees_perso != null ? u.Donnees_perso.Nom : null,
                    Prenom = u.Donnees_perso != null ? u.Donnees_perso.Prenom : null
                })
                .ToListAsync();

            vm.UserList = users
                .Select(u => 
                {
                    var fullName = $"{u.Nom} {u.Prenom}".Trim();
                    var display = !string.IsNullOrWhiteSpace(fullName) ? fullName : (u.Nickname ?? string.Empty);

                    return new SelectListItem
                    {
                        Value = u.Id_user.ToString(),
                        Text = display
                    };
                })
                .ToList();

            var produits = await _context.Produits
                .AsNoTracking()
                .Where(p => !p.Is_deleted)
                .OrderBy(p => p.Modele)
                .ThenBy(p => p.N_serie)
                .Select(p => new
                {
                    p.Id_produit,
                    p.Modele,
                    p.N_serie
                })
                .ToListAsync();

            vm.ProduitList = await _context.Produits
                .Select(p => new SelectListItem
                {
                    Value = p.Id_produit.ToString(),
                    Text = string.IsNullOrWhiteSpace(p.N_serie) ? (p.Modele?? string.Empty) : $"{p.Modele} - {p.N_serie}".Trim()
                })
                .ToListAsync();

            var colisList = await _context.Colis
                .AsNoTracking()
                .OrderBy(c => c.Contenant)
                .ThenBy(c => c.Contenu)
                .Select(c => new 
                {
                    c.Id_colis,
                    c.Contenant,
                    c.Contenu
                })
                .ToListAsync();

            vm.ColisList = colisList
                .Select(c => new SelectListItem
                {
                    Value = c.Id_colis.ToString(),
                    Text = $"{c.Contenant} - {c.Contenu}".Trim(' ', '/')
                })
                .ToList();
        }
    }
}
