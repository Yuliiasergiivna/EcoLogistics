
using EcoLogistics.Data;
using EcoLogistics.Models.Produits;
using EcoLogistics.ViewModels;
using EcoLogistics.ViewModels.Produits;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text.RegularExpressions;

namespace EcoLogistics.Controllers
{
    [Authorize]
    public class ProduitController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProduitController(ApplicationDbContext context)
        {
            _context = context;
        }
        // GET: Index
        [HttpGet]
        public async Task<IActionResult> Index(
           string? searchString,
           Guid? idClient,
           int? idMarque,
           int? idCodeEural,
           int? year,
           bool includeDeleted = false)
        {
            var baseQuery = _context.Produits
                .AsNoTracking()
                .Where(p => includeDeleted || !p.Is_deleted);

            var yearsFromDb = await baseQuery
                .Where(p => p.Created_at.HasValue)
                .Select(p => p.Created_at!.Value.Year)
                .Distinct()
                .ToListAsync();

            foreach (var defaultYear in new[] { 2024, 2025, 2026, 2027 })
            {
                if (!yearsFromDb.Contains(defaultYear))
                {
                    yearsFromDb.Add(defaultYear);
                }
            }

            yearsFromDb = yearsFromDb.OrderBy(y => y).ToList();
            int selectedYear = year ?? DateTime.Now.Year;
            ViewBag.AvailableYears = yearsFromDb;
            ViewBag.SelectedYear = selectedYear;

            var clients = await _context.Clients
                .AsNoTracking()
                .Where(c => !c.Is_deleted)
                .OrderBy(c => c.Nom_entreprise)
                .Select(c => new { c.Id_client, c.Nom_entreprise })
                .ToListAsync();

            ViewBag.ClientList = clients.Select(c => new SelectListItem
            {
                Value = c.Id_client.ToString(),
                Text = c.Nom_entreprise ?? string.Empty,
                Selected = idClient.HasValue && c.Id_client == idClient.Value
            }).ToList();

            var query = baseQuery
                .Where(p => p.Created_at.HasValue && p.Created_at.Value.Year == selectedYear);

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();
                query = query.Where(p =>
                    (p.Modele != null && p.Modele.Contains(searchString)) ||
                    (p.N_serie != null && p.N_serie.Contains(searchString)) ||
                    (p.Notes != null && p.Notes.Contains(searchString))
                );
            }

            if (idClient.HasValue)
            {
                query = query.Where(p => p.Id_client == idClient.Value);
            }

            if (idMarque.HasValue)
            {
                query = query.Where(p => p.Id_marque == idMarque.Value);
            }

            if (idCodeEural.HasValue)
            {
                query = query.Where(p => p.Id_code_EURAL == idCodeEural.Value);
            }

            var clientNamesDict = clients.ToDictionary(c => c.Id_client, c => c.Nom_entreprise ?? "Client inconnu");

            var rawItems = await query
                .Select(p => new
                {
                    p.Id_produit,
                    p.Quantite,
                    p.Notes,
                    p.Created_at,
                    p.Id_client
                })
                .ToListAsync();

            var enlevementSummaries = rawItems
                .Select(p =>
                {
                    var meta = ParseMetaBlock(p.Notes);
                    var tag = !string.IsNullOrWhiteSpace(meta.Enl)
                        ? meta.Enl
                        : (p.Created_at.HasValue ? $"Collecte ({p.Created_at.Value:dd-MM-yyyy})" : "Sans référence");

                    string clientNom = (p.Id_client.HasValue && clientNamesDict.TryGetValue(p.Id_client.Value, out var name))
                        ? name
                        : "Client inconnu";

                    return new
                    {
                        Tag = tag,
                        ClientNom = clientNom,
                        Quantite = p.Quantite ?? 0
                    };
                })
                .GroupBy(x => x.Tag.ToUpperInvariant())
                .Select(g => new EnlevementSummaryItem
                {
                    Tag = g.First().Tag,
                    ClientNom = g.Select(x => x.ClientNom).FirstOrDefault(c => c != "Client inconnu") ?? "Client inconnu",
                    NbLignes = g.Count(),
                    TotalQuantite = g.Sum(x => x.Quantite)
                })
                .OrderBy(x => x.Tag)
                .ToList();

            ViewBag.EnlevementSummaries = enlevementSummaries;

            return View(new List<ProduitListViewModel>());
        }

        // GET: DetailEnlevement
        [HttpGet]
        public async Task<IActionResult> DetailEnlevement(
            string? enlevement,
            int? year,
            string? searchString,
            Guid? idClient,
            bool includeDeleted = false)
        {
            if (string.IsNullOrWhiteSpace(enlevement))
            {
                return RedirectToAction(nameof(Index), new { year });
            }

            int selectedYear = year ?? DateTime.Now.Year;
            ViewBag.SelectedYear = selectedYear;
            ViewBag.SelectedEnlevement = enlevement;

            var clients = await _context.Clients
                .AsNoTracking()
                .Where(c => !c.Is_deleted)
                .OrderBy(c => c.Nom_entreprise)
                .Select(c => new { c.Id_client, c.Nom_entreprise })
                .ToListAsync();

            ViewBag.ClientList = clients.Select(c => new SelectListItem
            {
                Value = c.Id_client.ToString(),
                Text = c.Nom_entreprise ?? string.Empty,
                Selected = idClient.HasValue && c.Id_client == idClient.Value
            }).ToList();

            var query = _context.Produits
                .AsNoTracking()
                .Include(p => p.Client)
                .Include(p => p.Colis)
                .Include(p => p.CodeEURAL)
                .Include(p => p.CodeDR)
                .Include(p => p.Marques)
                .Include(p => p.Poids)
                .Include(p => p.Divers)
                .Where(p => includeDeleted || !p.Is_deleted)
                .Where(p => p.Created_at.HasValue && p.Created_at.Value.Year == selectedYear);

            if (idClient.HasValue)
            {
                query = query.Where(p => p.Id_client == idClient.Value);
            }

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();
                query = query.Where(p =>
                    (p.Modele != null && p.Modele.Contains(searchString)) ||
                    (p.N_serie != null && p.N_serie.Contains(searchString)) ||
                    (p.Notes != null && p.Notes.Contains(searchString)) ||
                    (p.Marques != null && p.Marques.Nom_marque != null && p.Marques.Nom_marque.Contains(searchString)) ||
                    (p.CodeEURAL != null && p.CodeEURAL.Code_EURAL != null && p.CodeEURAL.Code_EURAL.Contains(searchString))
                );
            }

            var rawItems = await query
                .OrderBy(p => p.N_palette)
                .ThenBy(p => p.Id_produit)
                .Select(p => new
                {
                    p.Id_produit,
                    p.Modele,
                    p.N_serie,
                    p.Quantite,
                    p.N_palette,
                    p.Notes,
                    p.Created_at,
                    p.Updated_at,
                    p.Is_deleted,
                    p.Id_client,
                    Client_nom = p.Client != null ? p.Client.Nom_entreprise : null,
                    p.Id_colis,
                    Colis_contenant = p.Colis != null ? p.Colis.Contenant : null,
                    Colis_contenu = p.Colis != null ? p.Colis.Contenu : null,
                    p.Id_code_EURAL,
                    Code_EURAL = p.CodeEURAL != null ? p.CodeEURAL.Code_EURAL : null,
                    p.Id_code_DR,
                    Code_DR = p.CodeDR != null ? p.CodeDR.Code_DR : null,
                    p.Id_marque,
                    Marque_nom = p.Marques != null ? p.Marques.Nom_marque : null,
                    p.Id_poids,
                    Poids_designation = p.Poids != null ? p.Poids.Designation : null,
                    Poids_valeur = p.Poids != null ? (decimal?)p.Poids.Poids_valeur : null,
                    p.Id_divers,
                    Divers_nom = p.Divers != null ? p.Divers.Nom : null
                })
                .ToListAsync();

            var matched = rawItems
                .Select(p => new { Row = p, Meta = ParseMetaBlock(p.Notes) })
                .Where(x =>
                {
                    var tag = !string.IsNullOrWhiteSpace(x.Meta.Enl)
                        ? x.Meta.Enl
                        : (x.Row.Created_at.HasValue ? $"Collecte ({x.Row.Created_at.Value:dd-MM-yyyy})" : "Sans référence");
                    return string.Equals(tag, enlevement, StringComparison.OrdinalIgnoreCase);
                })
                .ToList();

            // Собираем правила форматирования/HDD для шапки листа
            var formattingBadges = matched
                .Select(x => x.Meta.Fmt)
                .Where(f => !string.IsNullOrWhiteSpace(f))
                .SelectMany(f => f!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            ViewBag.FormattingBadges = formattingBadges;

            // Реальный итоговый вес из Excel
            decimal totalRealWeightKg = matched.Sum(x => x.Meta.Kg ?? 0m);
            ViewBag.TotalRealWeightKg = totalRealWeightKg;

            // Короткий номер enlèvement для колонки Colis (если Colis_label пустой)
            var shortEnlNum = Regex.Replace(enlevement, @"\s*\([^)]*\)", "").Trim();

            var items = matched
                .Select(x =>
                {
                    var p = x.Row;
                    var meta = x.Meta;

                    string? poidsDisplay = meta.Kg.HasValue
                        ? $"{meta.Kg.Value:0.##} kg"
                        : (p.Poids_valeur.HasValue
                            ? (!string.IsNullOrWhiteSpace(p.Poids_designation)
                                ? $"{p.Poids_designation} ({p.Poids_valeur.Value:0.##} kg)"
                                : $"{p.Poids_valeur.Value:0.##} kg")
                            : p.Poids_designation);

                    string? colisDisplay = (p.Colis_contenant != null || p.Colis_contenu != null)
                        ? $"{p.Colis_contenant}/{p.Colis_contenu}".Trim(' ', '/')
                        : shortEnlNum;

                    return new ProduitListViewModel
                    {
                        Id_produit = p.Id_produit,
                        Modele = p.Modele,
                        N_serie = p.N_serie,
                        Quantite = p.Quantite,
                        N_palette = p.N_palette,
                        Notes = meta.CleanNotes, // Пусто, если в Excel в Notes ничего не было
                        Created_at = p.Created_at,
                        Updated_at = p.Updated_at,
                        Is_deleted = p.Is_deleted,
                        Id_client = p.Id_client,
                        Client_nom = p.Client_nom,
                        Id_colis = p.Id_colis,
                        Colis_label = colisDisplay,
                        Id_code_EURAL = p.Id_code_EURAL,
                        Code_EURAL = p.Code_EURAL,
                        Id_code_DR = p.Id_code_DR,
                        Code_DR = p.Code_DR,
                        Id_marque = p.Id_marque,
                        Marque_nom = p.Marque_nom,
                        Id_poids = p.Id_poids,
                        Poids_label = poidsDisplay,
                        Id_divers = p.Id_divers,
                        Divers_nom = p.Divers_nom
                    };
                })
                .ToList();

            return View(items);
        }

        private static (string? Enl, decimal? Kg, string? Fmt, string? CleanNotes) ParseMetaBlock(string? notes)
        {
            if (string.IsNullOrWhiteSpace(notes))
                return (null, null, null, null);

            var match = Regex.Match(notes, @"\[META:([^\]]+)\]");
            if (!match.Success)
                return (null, null, null, notes.Trim());

            string? enl = null;
            decimal? kg = null;
            string? fmt = null;

            foreach (var part in match.Groups[1].Value.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split('=', 2);
                if (kv.Length != 2) continue;
                var k = kv[0].Trim();
                var v = kv[1].Trim();

                if (k.Equals("ENL", StringComparison.OrdinalIgnoreCase))
                    enl = v;
                else if (k.Equals("KG", StringComparison.OrdinalIgnoreCase) &&
                         decimal.TryParse(v.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedKg))
                    kg = parsedKg;
                else if (k.Equals("FMT", StringComparison.OrdinalIgnoreCase))
                    fmt = v;
            }

            var clean = Regex.Replace(notes, @"\s*\[META:[^\]]+\]\s*", " ").Trim();
            return (enl, kg, fmt, string.IsNullOrWhiteSpace(clean) ? null : clean);
        }
        //// GET: Index
        //[HttpGet]
        //public async Task<IActionResult> Index(
        //    string? searchString, 
        //    Guid? idClient, 
        //    int? idMarque, 
        //    int? idCodeEural, 
        //    int? year,
        //    string? enlevement, 
        //    bool includeDeleted = false)
        //{
        //    var baseQuery = _context.Produits
        //    .AsNoTracking()
        //    .Where(p => includeDeleted || !p.Is_deleted);

        //    var yearsFromDb = await baseQuery
        //        .Where(p => p.Created_at.HasValue)
        //        .Select(p => p.Created_at!.Value.Year)
        //        .Distinct()
        //        .ToListAsync();

        //    foreach (var defaultYear in new[] { 2024, 2025, 2026, 2027 })
        //    {
        //        if (!yearsFromDb.Contains(defaultYear))
        //        {
        //            yearsFromDb.Add(defaultYear);
        //        }
        //    }

        //    yearsFromDb = yearsFromDb.OrderBy(y => y).ToList();
        //    int selectedYear = year ?? DateTime.Now.Year;
        //    ViewBag.AvailableYears = yearsFromDb;
        //    ViewBag.SelectedYear = selectedYear;
        //    ViewBag.SelectedEnlevement = enlevement;

        //    var query = baseQuery
        //        .Include(p => p.Client)
        //        .Include(p => p.Colis)
        //        .Include(p => p.CodeEURAL)
        //        .Include(p => p.CodeDR)
        //        .Include(p => p.Marques)
        //        .Include(p => p.Poids)
        //        .Include(p => p.Divers)
        //        .Where(p => p.Created_at.HasValue && p.Created_at.Value.Year == selectedYear);

        //            var clients = await _context.Clients
        //    .AsNoTracking()
        //    .Where(c => !c.Is_deleted)
        //    .OrderBy(c => c.Nom_entreprise)
        //    .Select(c => new { c.Id_client, c.Nom_entreprise })
        //    .ToListAsync();

        //    ViewBag.ClientList = clients.Select(c => new SelectListItem
        //    {
        //        Value = c.Id_client.ToString(),
        //        Text = c.Nom_entreprise ?? string.Empty,
        //        Selected = idClient.HasValue && c.Id_client == idClient.Value
        //    }).ToList();

        //    if (!includeDeleted)
        //    {
        //        query = query.Where(p => !p.Is_deleted);
        //    }

        //    if (!string.IsNullOrWhiteSpace(searchString))
        //    {
        //        searchString = searchString.Trim();
        //        query = query.Where(p =>
        //            (p.Modele != null && p.Modele.Contains(searchString)) ||
        //            (p.N_serie != null && p.N_serie.Contains(searchString)) ||
        //            (p.Notes != null && p.Notes.Contains(searchString)) ||
        //            (p.Marques != null && p.Marques.Nom_marque != null && p.Marques.Nom_marque.Contains(searchString)) ||
        //            (p.CodeEURAL != null && p.CodeEURAL.Code_EURAL != null && p.CodeEURAL.Code_EURAL.Contains(searchString))
        //        );
        //    }

        //    if (idClient.HasValue)
        //    {
        //        query = query.Where(p => p.Id_client == idClient.Value);
        //    }

        //    if (idMarque.HasValue)
        //    {
        //        query = query.Where(p => p.Id_marque == idMarque.Value);
        //    }

        //    if (idCodeEural.HasValue)
        //    {
        //        query = query.Where(p => p.Id_code_EURAL == idCodeEural.Value);
        //    }
        //    var rawItems = await query
        //    .OrderByDescending(p => p.Id_produit)
        //    .Select(p => new
        //    {
        //        p.Id_produit,
        //        p.Modele,
        //        p.N_serie,
        //        p.Quantite,
        //        p.N_palette,
        //        p.Notes,
        //        p.Created_at,
        //        p.Updated_at,
        //        p.Is_deleted,
        //        p.Id_client,
        //        Client_nom = p.Client != null ? p.Client.Nom_entreprise : null,
        //        p.Id_colis,
        //        Colis_contenant = p.Colis != null ? p.Colis.Contenant : null,
        //        Colis_contenu = p.Colis != null ? p.Colis.Contenu : null,
        //        p.Id_code_EURAL,
        //        Code_EURAL = p.CodeEURAL != null ? p.CodeEURAL.Code_EURAL : null,
        //        p.Id_code_DR,
        //        Code_DR = p.CodeDR != null ? p.CodeDR.Code_DR : null,
        //        p.Id_marque,
        //        Marque_nom = p.Marques != null ? p.Marques.Nom_marque : null,
        //        p.Id_poids,
        //        Poids_designation = p.Poids != null ? p.Poids.Designation : null,
        //        Poids_valeur = p.Poids != null ? (decimal?)p.Poids.Poids_valeur : null,
        //        p.Id_divers,
        //        Divers_nom = p.Divers != null ? p.Divers.Nom : null
        //    })
        //    .ToListAsync();

        //        var enlevementSummaries = rawItems
        //        .Select(p => new
        //        {
        //            Tag = ExtractEnlevementTag(p.Colis_contenu) ?? ExtractEnlevementTag(p.Notes),
        //            Client = p.Client_nom ?? "Client inconnu",
        //            Quantite = p.Quantite ?? 0
        //        })
        //        .Where(x => !string.IsNullOrWhiteSpace(x.Tag))
        //        .GroupBy(x => x.Tag!, StringComparer.OrdinalIgnoreCase)
        //        .Select(g => new EcoLogistics.ViewModels.Produits.EnlevementSummaryItem
        //        {
        //            Tag = g.Key,
        //            ClientNom = g.Select(x => x.Client).FirstOrDefault(c => !string.IsNullOrWhiteSpace(c)) ?? "—",
        //            NbLignes = g.Count(),
        //            TotalQuantite = g.Sum(x => x.Quantite)
        //        })
        //        .OrderBy(x => x.Tag)
        //        .ToList();

        //        ViewBag.EnlevementSummaries = enlevementSummaries;

        //    var enlevementsInYear = rawItems
        //.Select(p => ExtractEnlevementTag(p.Colis_contenu) ?? ExtractEnlevementTag(p.Notes))
        //.Where(x => !string.IsNullOrWhiteSpace(x))
        //.Distinct(StringComparer.OrdinalIgnoreCase)
        //.OrderBy(x => x)
        //.ToList();

        //    ViewBag.EnlevementList = enlevementsInYear.Select(e => new SelectListItem
        //    {
        //        Value = e,
        //        Text = e,
        //        Selected = !string.IsNullOrWhiteSpace(enlevement) &&
        //                   string.Equals(e, enlevement, StringComparison.OrdinalIgnoreCase)
        //    }).ToList();

        //    if (!string.IsNullOrWhiteSpace(enlevement))
        //    {
        //        rawItems = rawItems
        //            .Where(p => string.Equals(
        //                ExtractEnlevementTag(p.Colis_contenu) ?? ExtractEnlevementTag(p.Notes),
        //                enlevement,
        //                StringComparison.OrdinalIgnoreCase))
        //            .ToList();
        //    }

        //    var items = rawItems
        //        .Select(p => new ProduitListViewModel
        //        {
        //            Id_produit = p.Id_produit,
        //            Modele = p.Modele,
        //            N_serie = p.N_serie,
        //            Quantite = p.Quantite,
        //            N_palette = p.N_palette,
        //            Notes = p.Notes,
        //            Created_at = p.Created_at,
        //            Updated_at = p.Updated_at,
        //            Is_deleted = p.Is_deleted,
        //            Id_client = p.Id_client,
        //            Client_nom = p.Client_nom,
        //            Id_colis = p.Id_colis,
        //            Colis_label = (p.Colis_contenant != null || p.Colis_contenu != null) 
        //                    ? $"{p.Colis_contenant}/{p.Colis_contenu}".Trim(' ', '/') : null,
        //            Id_code_EURAL = p.Id_code_EURAL,
        //            Code_EURAL = p.Code_EURAL,
        //            Id_code_DR = p.Id_code_DR,
        //            Code_DR = p.Code_DR,
        //            Id_marque = p.Id_marque,
        //            Marque_nom = p.Marque_nom,
        //            Id_poids = p.Id_poids,
        //            Poids_label = p.Poids_valeur.HasValue 
        //                    ?(!string.IsNullOrWhiteSpace(p.Poids_designation)) 
        //                        ? $"{p.Poids_designation} ({p.Poids_valeur.Value:0.##} kg)" 
        //                        : $"{p.Poids_valeur.Value:0.##} kg" 
        //                        : p.Poids_designation,
        //            Id_divers = p.Id_divers,
        //            Divers_nom = p.Divers_nom
        //        })
        //        .ToList();

        //    return View(items);
        //}
        //// GET: DetailEnlevement
        //[HttpGet]
        //public async Task<IActionResult> DetailEnlevement(
        //    string? enlevement,
        //    int? year,
        //    string? searchString,
        //    Guid? idClient,
        //    bool includeDeleted = false)
        //{
        //    if (string.IsNullOrWhiteSpace(enlevement))
        //    {
        //        return RedirectToAction(nameof(Index), new { year });
        //    }

        //    int selectedYear = year ?? DateTime.Now.Year;
        //    ViewBag.SelectedYear = selectedYear;
        //    ViewBag.SelectedEnlevement = enlevement;

        //    var clients = await _context.Clients
        //        .AsNoTracking()
        //        .Where(c => !c.Is_deleted)
        //        .OrderBy(c => c.Nom_entreprise)
        //        .Select(c => new { c.Id_client, c.Nom_entreprise })
        //        .ToListAsync();

        //    ViewBag.ClientList = clients.Select(c => new SelectListItem
        //    {
        //        Value = c.Id_client.ToString(),
        //        Text = c.Nom_entreprise ?? string.Empty,
        //        Selected = idClient.HasValue && c.Id_client == idClient.Value
        //    }).ToList();

        //    var query = _context.Produits
        //        .AsNoTracking()
        //        .Include(p => p.Client)
        //        .Include(p => p.Colis)
        //        .Include(p => p.CodeEURAL)
        //        .Include(p => p.CodeDR)
        //        .Include(p => p.Marques)
        //        .Include(p => p.Poids)
        //        .Include(p => p.Divers)
        //        .Where(p => includeDeleted || !p.Is_deleted)
        //        .Where(p => p.Created_at.HasValue && p.Created_at.Value.Year == selectedYear);

        //    if (idClient.HasValue)
        //    {
        //        query = query.Where(p => p.Id_client == idClient.Value);
        //    }

        //    if (!string.IsNullOrWhiteSpace(searchString))
        //    {
        //        searchString = searchString.Trim();
        //        query = query.Where(p =>
        //            (p.Modele != null && p.Modele.Contains(searchString)) ||
        //            (p.N_serie != null && p.N_serie.Contains(searchString)) ||
        //            (p.Notes != null && p.Notes.Contains(searchString)) ||
        //            (p.Marques != null && p.Marques.Nom_marque != null && p.Marques.Nom_marque.Contains(searchString)) ||
        //            (p.CodeEURAL != null && p.CodeEURAL.Code_EURAL != null && p.CodeEURAL.Code_EURAL.Contains(searchString))
        //        );
        //    }

        //    var rawItems = await query
        //        .OrderBy(p => p.N_palette)
        //        .ThenBy(p => p.Id_produit)
        //        .Select(p => new
        //        {
        //            p.Id_produit,
        //            p.Modele,
        //            p.N_serie,
        //            p.Quantite,
        //            p.N_palette,
        //            p.Notes,
        //            p.Created_at,
        //            p.Updated_at,
        //            p.Is_deleted,
        //            p.Id_client,
        //            Client_nom = p.Client != null ? p.Client.Nom_entreprise : null,
        //            p.Id_colis,
        //            Colis_contenant = p.Colis != null ? p.Colis.Contenant : null,
        //            Colis_contenu = p.Colis != null ? p.Colis.Contenu : null,
        //            p.Id_code_EURAL,
        //            Code_EURAL = p.CodeEURAL != null ? p.CodeEURAL.Code_EURAL : null,
        //            p.Id_code_DR,
        //            Code_DR = p.CodeDR != null ? p.CodeDR.Code_DR : null,
        //            p.Id_marque,
        //            Marque_nom = p.Marques != null ? p.Marques.Nom_marque : null,
        //            p.Id_poids,
        //            Poids_designation = p.Poids != null ? p.Poids.Designation : null,
        //            Poids_valeur = p.Poids != null ? (decimal?)p.Poids.Poids_valeur : null,
        //            p.Id_divers,
        //            Divers_nom = p.Divers != null ? p.Divers.Nom : null
        //        })
        //        .ToListAsync();

        //    var items = rawItems
        //        .Where(p => string.Equals(
        //            ExtractEnlevementTag(p.Colis_contenu) ?? ExtractEnlevementTag(p.Notes),
        //            enlevement,
        //            StringComparison.OrdinalIgnoreCase))
        //        .Select(p => new ProduitListViewModel
        //        {
        //            Id_produit = p.Id_produit,
        //            Modele = p.Modele,
        //            N_serie = p.N_serie,
        //            Quantite = p.Quantite,
        //            N_palette = p.N_palette,
        //            Notes = p.Notes,
        //            Created_at = p.Created_at,
        //            Updated_at = p.Updated_at,
        //            Is_deleted = p.Is_deleted,
        //            Id_client = p.Id_client,
        //            Client_nom = p.Client_nom,
        //            Id_colis = p.Id_colis,
        //            Colis_label = (p.Colis_contenant != null || p.Colis_contenu != null)
        //                ? $"{p.Colis_contenant}/{p.Colis_contenu}".Trim(' ', '/')
        //                : null,
        //            Id_code_EURAL = p.Id_code_EURAL,
        //            Code_EURAL = p.Code_EURAL,
        //            Id_code_DR = p.Id_code_DR,
        //            Code_DR = p.Code_DR,
        //            Id_marque = p.Id_marque,
        //            Marque_nom = p.Marque_nom,
        //            Id_poids = p.Id_poids,
        //            Poids_label = p.Poids_valeur.HasValue
        //                ? (!string.IsNullOrWhiteSpace(p.Poids_designation)
        //                    ? $"{p.Poids_designation} ({p.Poids_valeur.Value:0.##} kg)"
        //                    : $"{p.Poids_valeur.Value:0.##} kg")
        //                : p.Poids_designation,
        //            Id_divers = p.Id_divers,
        //            Divers_nom = p.Divers_nom
        //        })
        //        .ToList();

        //    return View(items);
        //}
        // GET: Details
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var produit = await _context.Produits
                .AsNoTracking()
                .Include(p => p.Client)
                .Include(p => p.Colis)
                .Include(p => p.CodeEURAL)
                .Include(p => p.CodeDR)
                .Include(p => p.Marques)
                .Include(p => p.Poids)
                .Include(p => p.Divers)
                .FirstOrDefaultAsync(m => m.Id_produit == id);

            if (produit == null)
            {
                return NotFound();
            }

            var vm = new ProduitListViewModel
            {
                Id_produit = produit.Id_produit,
                Modele = produit.Modele,
                N_serie = produit.N_serie,
                Quantite = produit.Quantite,
                N_palette = produit.N_palette,
                Notes = produit.Notes,
                Created_at = produit.Created_at,
                Updated_at = produit.Updated_at,
                Is_deleted = produit.Is_deleted,
                Id_client = produit.Id_client,
                Client_nom = produit.Client?.Nom_entreprise,
                Id_colis = produit.Id_colis,
                Colis_label = produit.Colis != null ? $"{produit.Colis.Contenant}/{produit.Colis.Contenu}".Trim(' ', '/') : null,
                Id_code_EURAL = produit.Id_code_EURAL,
                Code_EURAL = produit.CodeEURAL?.Code_EURAL,
                Id_code_DR = produit.Id_code_DR,
                Code_DR = produit.CodeDR?.Code_DR,
                Id_marque = produit.Id_marque,
                Marque_nom = produit.Marques?.Nom_marque,
                Id_poids = produit.Id_poids,
                Poids_label = produit.Poids != null ? $"{produit.Poids.Designation} ({produit.Poids.Poids_valeur:0.##} kg)" : null,
                Id_divers = produit.Id_divers,
                Divers_nom = produit.Divers?.Nom
            };
            return View(vm);
        }
        // GET: Create
        [HttpGet]
        [Authorize(Roles = "Admin, Manager")]
        public async Task<IActionResult> Create()
        {
            var vm = new ProduitFormViewModel();
            await PopulateSelectListsAsync(vm);
            return View(vm);
        }

        // POST: Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin, Manager")]
        public async Task<IActionResult> Create(ProduitFormViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                await PopulateSelectListsAsync(vm);
                return View(vm);
            }

            var now = DateTime.Now;
            var produit = new Produit
            {
                Modele = vm.Modele,
                N_serie = vm.N_serie,
                Quantite = vm.Quantite,
                N_palette = vm.N_palette,
                Notes = vm.Notes,
                Created_at = now,
                Updated_at = now,
                Is_deleted = false,
                Id_client = vm.Id_client,
                Id_colis = vm.Id_colis,
                Id_code_EURAL = vm.Id_code_EURAL,
                Id_code_DR = vm.Id_code_DR,
                Id_marque = vm.Id_marque,
                Id_poids = vm.Id_poids,
                Id_divers = vm.Id_divers
            };
            _context.Produits.Add(produit);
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

            var produit = await _context.Produits.FindAsync(id);
            if (produit == null)
            {
                return NotFound();
            }

            var vm = new ProduitFormViewModel
            {
                Id_produit = produit.Id_produit,
                Modele = produit.Modele,
                N_serie = produit.N_serie,
                Quantite = produit.Quantite,
                N_palette = produit.N_palette,
                Notes = produit.Notes,
                Id_client = produit.Id_client,
                Id_colis = produit.Id_colis,
                Id_code_EURAL = produit.Id_code_EURAL,
                Id_code_DR = produit.Id_code_DR,
                Id_marque = produit.Id_marque,
                Id_poids = produit.Id_poids,
                Id_divers = produit.Id_divers
            };

            await PopulateSelectListsAsync(vm);
            return View(vm);
        }

        // POST: Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin, Manager")]

        public async Task<IActionResult> Edit(int id, ProduitFormViewModel vm)
        {
            if (id != vm.Id_produit)
            {
                return NotFound();
            }
            if (!ModelState.IsValid)
            {
                await PopulateSelectListsAsync(vm);
                return View(vm);
            }

            var produit = await _context.Produits.FindAsync(id);
            if (produit == null)
            {
                return NotFound();
            }
            produit.Modele = vm.Modele;
            produit.N_serie = vm.N_serie;
            produit.Quantite = vm.Quantite;
            produit.N_palette = vm.N_palette;
            produit.Notes = vm.Notes;
            produit.Updated_at = DateTime.Now;
            produit.Id_client = vm.Id_client;
            produit.Id_colis = vm.Id_colis;
            produit.Id_code_EURAL = vm.Id_code_EURAL;
            produit.Id_code_DR = vm.Id_code_DR;
            produit.Id_marque = vm.Id_marque;
            produit.Id_poids = vm.Id_poids;
            produit.Id_divers = vm.Id_divers;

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

            var produit = await _context.Produits
                .AsNoTracking()
                .Include(p => p.Client)
                .Include(p => p.Marques)
                .Include(p => p.CodeEURAL)
                .FirstOrDefaultAsync(m => m.Id_produit == id);

            if (produit == null)
            {
                return NotFound();
            }

            var vm = new ProduitListViewModel
            {
                Id_produit = produit.Id_produit,
                Modele = produit.Modele,
                N_serie = produit.N_serie,
                Quantite = produit.Quantite,
                N_palette = produit.N_palette,
                Notes = produit.Notes,
                Is_deleted = produit.Is_deleted,
                Client_nom = produit.Client?.Nom_entreprise,
                Marque_nom = produit.Marques?.Nom_marque,
                Code_EURAL = produit.CodeEURAL?.Code_EURAL
            };

            return View(vm);
        }

        // POST: Delete 
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin, Manager")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var produit = await _context.Produits.FindAsync(id);
            if (produit != null && !produit.Is_deleted)
            {
                produit.Is_deleted = true;
                produit.Updated_at = DateTime.Now;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }


        private static string? ExtractEnlevementTag(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var match = System.Text.RegularExpressions.Regex.Match(text, @"Enl\.\s*[^|—\r\n]+", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return match.Success ? match.Value.Trim() : null;
        }
        private async Task PopulateSelectListsAsync(ProduitFormViewModel vm)
        {
            vm.ClientList = await _context.Clients
                .AsNoTracking()
                .Where(c => !c.Is_deleted)
                .OrderBy(c => c.Nom_entreprise)
                .Select(c => new SelectListItem
                {
                    Value = c.Id_client.ToString(),
                    Text = c.Nom_entreprise ?? string.Empty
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
                    Text = $"{c.Contenant} / {c.Contenu}".Trim(' ', '/')
                })
                .ToList();

            vm.CodeDRList = await _context.CodeDRs
                .AsNoTracking()
                .OrderBy(c => c.Code_DR)
                .Select(c => new SelectListItem
                {
                    Value = c.Id_code_DR.ToString(),
                    Text = c.Code_DR ?? string.Empty
                })
                .ToListAsync();

            vm.CodeEURALList = await _context.CodeEURALs
                .AsNoTracking()
                .OrderBy(c => c.Code_EURAL)
                .Select(c => new SelectListItem
                {
                    Value = c.Id_code_EURAL.ToString(),
                    Text = c.Code_EURAL ?? string.Empty
                })
                .ToListAsync();

            vm.MarqueList = await _context.Marques
                .AsNoTracking()
                .OrderBy(m => m.Nom_marque)
                .Select(m => new SelectListItem
                {
                    Value = m.Id_marque.ToString(),
                    Text = m.Nom_marque ?? string.Empty
                })
                .ToListAsync();

            var poidsList = await _context.Poids
                .AsNoTracking()
                .OrderBy(p => p.Designation)
                .Select(p => new
                {
                    p.Id_poids,
                    p.Designation,
                    p.Poids_valeur
                })
                .ToListAsync();

            vm.PoidsList = poidsList
                .Select(p => new SelectListItem
                {
                    Value = p.Id_poids.ToString(),
                    Text = !string.IsNullOrWhiteSpace(p.Designation) ? $"{p.Designation} ({p.Poids_valeur:0.##} kg)" : $"{p.Poids_valeur:0.##} kg"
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
        public class EnlevementSummaryItem
        {
            public string Tag { get; set; } = string.Empty;
            public string ClientNom { get; set; } = string.Empty;
            public int NbLignes { get; set; }
            public int TotalQuantite { get; set; }
        }
    }
}
