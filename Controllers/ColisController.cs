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
    public class ColisController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ColisController(ApplicationDbContext context)
        {
            _context = context;
        }

        //GET Index
        [HttpGet]
        public async Task<IActionResult> Index(string? searchString, Guid? idPerso, int? idDivers, bool? accord )
        {
            var query = _context.Colis
                .AsNoTracking()
                .Include(c => c.Donnees_Perso)
                .Include(c => c.Divers)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();
                query = query.Where(c => 
                    (c.Contenant != null && c.Contenant.Contains(searchString))||
                    (c.Contenu != null && c.Contenu.Contains(searchString)) ||
                    (c.HDD != null && c.HDD.Contains(searchString)) ||
                    (c.Type != null && c.Type.Contains(searchString)) ||
                    (c.Description_dechets != null && c.Description_dechets.Contains(searchString)) ||
                    (c.Materiel != null && c.Materiel.Contains(searchString)) ||
                    (c.S_n_machine != null && c.S_n_machine.Contains(searchString))
                );
            }

            if (idPerso.HasValue)
            {
                query = query.Where(c => c.Id_perso == idPerso.Value);
            }

            if (idDivers.HasValue)
            {
                query = query.Where(c => c.Id_divers == idDivers.Value);
            }

            if (accord.HasValue)
            {
                query = query.Where(c => c.Accord == accord.Value);
            }

            var items = await query
                .OrderByDescending(c => c.Id_colis)
                .ToListAsync();

            return View(items);
        }

        //GET Details
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }
            var colis = await _context.Colis
                .AsNoTracking()
                .Include(c => c.Donnees_Perso)
                .Include(c => c.Divers)
                .Include(c => c.Produits)
                .FirstOrDefaultAsync(c => c.Id_colis == id);
            if (colis == null)
            {
                return NotFound();
            }
            return View(colis);
        }
        //GET Create
        [HttpGet]
        [Authorize(Roles = "Admin, Manager")]
        public async Task<IActionResult> Create()
        {
            var vm = new ColisFormViewModel();
            await PopulateSelectListsAsync(vm);
            return View(vm);
        }

        //POST Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin, Manager")]
        public async Task<IActionResult> Create(ColisFormViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                await PopulateSelectListsAsync(vm);
                return View(vm);
            }
            var colis = new Colis
            {
                Contenant = vm.Contenant,
                Contenu = vm.Contenu,
                Accord = vm.Accord,
                HDD = vm.HDD,
                Type = vm.Type,
                Description_dechets = vm.Description_dechets,
                EtatHDD = vm.EtatHDD,
                TailleHDD = vm.TailleHDD,
                Cause_destruction = vm.Cause_destruction,
                Materiel = vm.Materiel,
                S_n_machine = vm.S_n_machine,
                Has_certificat_killdisk = vm.Has_certificat_killdisk,
                Is_simple_formatage = vm.Is_simple_formatage,
                Is_formatage1_passe = vm.Is_formatage1_passe,
                Is_formatage3_passes = vm.Is_formatage3_passes,
                Is_destruction_physique = vm.Is_destruction_physique,
                Id_perso = vm.Id_perso,
                Id_divers = vm.Id_divers
            };
            _context.Colis.Add(colis);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        //GET Edit
        [HttpGet]
        [Authorize(Roles = "Admin, Manager")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }
            var colis = await _context.Colis.FindAsync(id);
            if (colis == null)
            {
                return NotFound();
            }
            var vm = new ColisFormViewModel
            {
                Id_colis = colis.Id_colis,
                Contenant = colis.Contenant,
                Contenu = colis.Contenu,
                Accord = colis.Accord,
                HDD = colis.HDD,
                Type = colis.Type,
                Description_dechets = colis.Description_dechets,
                EtatHDD = colis.EtatHDD,
                TailleHDD = colis.TailleHDD,
                Cause_destruction = colis.Cause_destruction,
                Materiel = colis.Materiel,
                S_n_machine = colis.S_n_machine,
                Has_certificat_killdisk = colis.Has_certificat_killdisk,
                Is_simple_formatage = colis.Is_simple_formatage,
                Is_formatage1_passe = colis.Is_formatage1_passe,
                Is_formatage3_passes = colis.Is_formatage3_passes,
                Is_destruction_physique = colis.Is_destruction_physique,
                Id_perso = colis.Id_perso,
                Id_divers = colis.Id_divers
            };
            await PopulateSelectListsAsync(vm);
            return View(vm);
        }
        //POST Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin, Manager")]
        public async Task<IActionResult> Edit(int id, ColisFormViewModel vm)
        {
            if (id != vm.Id_colis)
            {
                return NotFound();
            }
            if (!ModelState.IsValid)
            {
                await PopulateSelectListsAsync(vm);
                return View(vm);
            }
            var colis = await _context.Colis.FindAsync(id);
            if (colis == null)
            {
                return NotFound();
            }
            colis.Contenant = vm.Contenant;
            colis.Contenu = vm.Contenu;
            colis.Accord = vm.Accord;
            colis.HDD = vm.HDD;
            colis.Type = vm.Type;
            colis.Description_dechets = vm.Description_dechets;
            colis.EtatHDD = vm.EtatHDD;
            colis.TailleHDD = vm.TailleHDD;
            colis.Cause_destruction = vm.Cause_destruction;
            colis.Materiel = vm.Materiel;
            colis.S_n_machine = vm.S_n_machine;
            colis.Has_certificat_killdisk = vm.Has_certificat_killdisk;
            colis.Is_simple_formatage = vm.Is_simple_formatage;
            colis.Is_formatage1_passe = vm.Is_formatage1_passe;
            colis.Is_formatage3_passes = vm.Is_formatage3_passes;
            colis.Is_destruction_physique = vm.Is_destruction_physique;
            colis.Id_perso = vm.Id_perso;
            colis.Id_divers = vm.Id_divers;

            //_context.Update(colis);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "Admin, Manager")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var colis = await _context.Colis
                .AsNoTracking()
                .Include(c => c.Donnees_Perso)
                .Include(c => c.Divers)
                .FirstOrDefaultAsync(c => c.Id_colis == id);

            if (colis == null)
            {
                return NotFound();
            }

            return View(colis);
        }


        //POST Delete
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin, Manager")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var colis = await _context.Colis
                .Include(c => c.Produits)
                .FirstOrDefaultAsync(c => c.Id_colis == id);
            if (colis != null)
            {
                if(colis.Produits.Any())
                {
                    ModelState.AddModelError(string.Empty, "Impossible de supprimer ce colis car il est associé à des produits.");
                    return View("Delete", colis);
                }
                _context.Colis.Remove(colis);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
        private async Task PopulateSelectListsAsync(ColisFormViewModel vm)
        {
            var persos = await _context.Donnees_persos
                .AsNoTracking()
                .OrderBy(p => p.Nom)
                .ThenBy(p => p.Prenom)
                .Select(p => new
                {
                    p.Id_perso,
                    p.Nom,
                    p.Prenom
                })
                .ToListAsync();

            vm.PersoList = persos
                .Select(p => new SelectListItem
                {
                    Value = p.Id_perso.ToString(),
                    Text = $"{p.Nom} {p.Prenom}".Trim()
                })

                .ToList();

            vm.DiversList = await _context.Divers
                .AsNoTracking()
                .OrderBy(d => d.Nom)
                .Select(d => new SelectListItem
                {
                    Value = d.Id_divers.ToString(),
                    Text = d.Nom ?? string.Empty
                })
                .ToListAsync();
        }
    }
}
