using ClosedXML.Excel;
using EcoLogistics.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using EcoLogistics.Models.Produits;
using Microsoft.EntityFrameworkCore;
using EcoLogistics.Models.Catalogues;
using System.Text;

namespace EcoLogistics.ExcelImportService
{
    public class ProduitImportService
    {
            private const int BlueTableMaxCol = 10; // Kolonka J
            private const int BlueTableHeaderRow = 28;
            private record FormattingRules(
                bool EnleverHdd,
                bool SimpleFormatage,
                bool Formatage1Passe,
                bool Formatage3Passes,
                bool DestructionPhysique
                );

            private record EnlevementInfo(
                string? NumeroEnlevement,
                string? DateCollecte
                );
        private readonly ApplicationDbContext _dbContext;

        public ProduitImportService(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<(int ImportedCount, List<string> Warnings)> ImportProduitsAsync(Stream fileStream)
        {
            var warnings = new List<string>();
            int importedCount = 0;

            using var workbook = new XLWorkbook(fileStream);

            var ws = workbook.Worksheets.FirstOrDefault(w => w.Visibility == XLWorksheetVisibility.Visible)
                ?? workbook.Worksheet(1);

            int lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
            int lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;

            if (lastRow == 0 || lastCol == 0)
            {
                warnings.Add("Le fichier Excel est vide ou ne contient pas de données valides.");
                return (0, warnings);
            }

            int maxScanCol = Math.Min(lastCol, BlueTableMaxCol);
            //1 Recherche d'un client via l'en-tête (N° Entreprise / E-mail / Lieu)
            var clientId = await ResolveClientIdAsync(ws, lastRow, maxScanCol, warnings);

            if (!clientId.HasValue)
            {
                return (0, warnings);

            }
            // 1b. N° Enlèvement и Date de collecte
            var enlevementInfo = ExtractEnlevementInfo(ws, lastRow, maxScanCol);
            //2. Lisons les indicateurs de traitement depuis le bloc de droite("Enlever hdd", "Formatage trois passes").
            var formattingRules = DetectFormattingAndFormattingRules(ws, lastRow, maxScanCol);

            //3. Lisons la table de correspondance à partir de la table intermédiaire "Quantité et Poids".
            var categoryCodeMap = ParseSummaryCodesMap(ws, lastRow,Math.Min(lastCol, 8));

            //4. Lisons les produits à partir de la table principale "Produits".
            int headerRow = HasExpectedProductHeader(ws, BlueTableHeaderRow, maxScanCol)
            ? BlueTableHeaderRow
            : FindProductHeaderRow(ws, lastRow, maxScanCol);

            if (headerRow == 0)
            {
                warnings.Add("Impossible de localiser l'en-tête du tableau des produits (ligne 28, colonnes A à J).");
                return (0, warnings);
            }

            var colMap = MapProductColumns(ws, headerRow, maxScanCol);
            var marques = await _dbContext.Marques.AsNoTracking().ToListAsync();
            var diversList = await _dbContext.Divers.AsNoTracking().ToListAsync();
            var poidsList = await _dbContext.Poids.AsNoTracking().ToListAsync();
            var codesEural = await _dbContext.CodeEURALs.AsNoTracking().ToListAsync();
            var codesDr = await _dbContext.CodeDRs.AsNoTracking().ToListAsync();

            var paletteToColisId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var now = DateTime.Now;

            string enlevementTag = FormatEnlevementTag(enlevementInfo);
            DateTime recordDate = now;
            if (!string.IsNullOrWhiteSpace(enlevementInfo.DateCollecte) &&
                DateTime.TryParseExact(
                    enlevementInfo.DateCollecte.Trim(),
                    new[] { "dd-MM-yyyy", "dd/MM/yyyy", "yyyy-MM-dd", "d-M-yyyy", "d/M/yyyy", "dd.MM.yyyy" },
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsedCollecteDate))
            {
                recordDate = parsedCollecteDate;
            }

            for (int row = headerRow + 1; row <= lastRow; row++)
            {
                var typeVal = GetCol(ws, row, colMap, "type", maxScanCol);
                var marqueVal = GetCol(ws, row, colMap, "marque", maxScanCol);
                var modeleVal = GetCol(ws, row, colMap, "modele", maxScanCol);
                var diversVal = GetCol(ws, row, colMap, "divers", maxScanCol);
                var serieVal = GetCol(ws, row, colMap, "serie", maxScanCol);
                var quantiteRaw = GetCol(ws, row, colMap, "quantite", maxScanCol);
                var notesVal = GetCol(ws, row, colMap, "notes", maxScanCol);
                var poidsRaw = GetCol(ws, row, colMap, "poids", maxScanCol);
                var paletteRaw = GetCol(ws, row, colMap, "palette", maxScanCol);
                //var produit = ParseProduit(ws, row, colMap, formattingRules, categoryCodeMap, marques, diversList, poidsList, codesEural, codesDr, warnings);

                if (string.IsNullOrWhiteSpace(typeVal) &&
                    string.IsNullOrWhiteSpace(marqueVal) &&
                    string.IsNullOrWhiteSpace(modeleVal) &&
                    string.IsNullOrWhiteSpace(diversVal) &&
                    string.IsNullOrWhiteSpace(serieVal) &&
                    string.IsNullOrWhiteSpace(quantiteRaw))
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(typeVal) &&
                    typeVal.StartsWith("total", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                int? quantite = ParseNullableInt(quantiteRaw);
                int? nPalette = ParseNullableInt(paletteRaw);

                int? idDivers = ResolveDiversId(diversList, diversVal);

                int? colisId = null;

                if (nPalette.HasValue)
                {
                    int paletteKey = nPalette.Value;
                    string batchPaletteKey = $"{enlevementInfo.NumeroEnlevement ?? "default"}|{enlevementInfo.DateCollecte ?? "default"}|{paletteKey}";
                    if (!paletteToColisId.TryGetValue(batchPaletteKey, out var existingColisId))
                    {
                        var rawContent = diversVal ?? typeVal ?? modeleVal;
                        var contenuWithBatch = string.IsNullOrWhiteSpace(enlevementTag) ? rawContent :(string.IsNullOrWhiteSpace(rawContent) ? enlevementTag : $"{enlevementTag} - {rawContent} ");
                        var colis = new Colis
                        {
                            Contenant = $"Palette {paletteKey}",
                            Contenu = Truncate( contenuWithBatch,60),
                            HDD = formattingRules.EnleverHdd ? "Enlever HDD" : null,
                            Is_simple_formatage = formattingRules.SimpleFormatage,
                            Is_formatage1_passe = formattingRules.Formatage1Passe,
                            Is_formatage3_passes = formattingRules.Formatage3Passes,
                            Is_destruction_physique = formattingRules.DestructionPhysique,
                            Id_divers = idDivers
                        };
                        _dbContext.Colis.Add(colis);
                        await _dbContext.SaveChangesAsync();

                        existingColisId = colis.Id_colis;
                        paletteToColisId[batchPaletteKey] = existingColisId;
                    }
                    colisId = existingColisId;
                }

                int? idMarque = !string.IsNullOrWhiteSpace(marqueVal)
                    ? marques.FirstOrDefault(m => !string.IsNullOrWhiteSpace(m.Nom_marque) && 
                    NormalizeText(m.Nom_marque) == NormalizeText(marqueVal))?.Id_marque
                    : null;

                //int? idDivers = null;
                //    if(!string.IsNullOrWhiteSpace(diversVal))
                //{
                //    var cleanDivers = diversVal.Trim();
                //    var normDivers = NormalizeText(cleanDivers);

                //    var existingDivers = diversList.FirstOrDefault(d =>
                //        !string.IsNullOrWhiteSpace(d.Nom) &&
                //        NormalizeText(d.Nom) == normDivers);

                //    if (existingDivers == null)
                //    {
                //        var newDivers = new EcoLogistics.Models.Catalogues.Divers
                //        {
                //            Nom = Truncate(cleanDivers, 100)
                //        };
                //        _dbContext.Divers.Add(newDivers);
                //        await _dbContext.SaveChangesAsync();

                //        diversList.Add(newDivers);
                //        idDivers = newDivers.Id_divers;
                //    }
                //    else
                //    {
                //        idDivers = existingDivers.Id_divers;
                //    }
                //}

                int? idPoids = ResolvePoidsId(poidsList, diversVal, typeVal, poidsRaw);

                string? lookupCategory = !string.IsNullOrWhiteSpace(typeVal) ? typeVal.Trim() : diversVal?.Trim();
                int? idCodeEural = null;
                int? idCodeDr = null;

                if (!string.IsNullOrWhiteSpace(lookupCategory))
                {
                    var euralByDesc = codesEural.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c.Description) &&
                       NormalizeText( c.Description) == NormalizeText(lookupCategory));

                    if (euralByDesc != null)
                    {
                        idCodeEural = euralByDesc.Id_code_EURAL;
                    }
                    else if(categoryCodeMap.TryGetValue(lookupCategory, out var codePair)&& !string.IsNullOrWhiteSpace(codePair.CodeEuralNoSpace))
                    {
                            idCodeEural = codesEural.FirstOrDefault(c =>
                                !string.IsNullOrWhiteSpace(c.Code_EURAL) &&
                                c.Code_EURAL.Replace(" ", "").Equals(codePair.CodeEuralNoSpace.Replace(" ", ""), StringComparison.OrdinalIgnoreCase))?.Id_code_EURAL;
                    }
                    if (categoryCodeMap.TryGetValue(lookupCategory, out var drPair) && !string.IsNullOrWhiteSpace(drPair.CodeDr))
                    {
                        idCodeDr = codesDr.FirstOrDefault(c =>
                            !string.IsNullOrWhiteSpace(c.Code_DR) &&
                            c.Code_DR.Trim().Equals(drPair.CodeDr.Trim(), StringComparison.OrdinalIgnoreCase))?.Id_code_DR;
                    }
                }

                var finalModele = Truncate(!string.IsNullOrWhiteSpace(modeleVal) ? modeleVal : typeVal, 100);

                var noteParts = new List<string>();
                if (!string.IsNullOrWhiteSpace(typeVal))
                    noteParts.Add($"Type: {typeVal.Trim()}");
                if (!string.IsNullOrWhiteSpace(enlevementInfo.NumeroEnlevement))
                    noteParts.Add($"Enl. {enlevementInfo.NumeroEnlevement.Trim()}");
                if (!string.IsNullOrWhiteSpace(enlevementInfo.DateCollecte))
                    noteParts.Add(enlevementInfo.DateCollecte.Trim());
                if (!string.IsNullOrWhiteSpace(notesVal))
                    noteParts.Add(notesVal.Trim());

                var finalNotes = Truncate(string.Join(" | ", noteParts), 255);

                 var produit = new Produit
                {
                    Modele = finalModele,
                    N_serie = Truncate(serieVal, 64),
                    Quantite = quantite,
                    N_palette = nPalette,
                    Notes = finalNotes,
                    Created_at = recordDate,
                    Updated_at = now,
                    Is_deleted = false,
                    Id_client = clientId.Value,
                    Id_colis = colisId,
                    Id_marque = idMarque,
                    Id_divers = idDivers,
                    Id_poids = idPoids,
                    Id_code_EURAL = idCodeEural,
                    Id_code_DR = idCodeDr
                 };

                _dbContext.Produits.Add(produit);
                importedCount++;

            }
            if (importedCount > 0)
            {
                await _dbContext.SaveChangesAsync();
            }
            else
            {
                warnings.Add("Aucune ligne de produit valide n'a été trouvée dans le tableau.");
            }

            return (importedCount, warnings);
        }

        private async Task<Guid?> ResolveClientIdAsync(IXLWorksheet ws, int lastRow, int lastCol, List<string> warnings)
        {
            string? numeroClient = null;
            string? producteur = null;
            string? numeroEntreprise = null;
            string? email = null;

            for (int r = 1; r <= Math.Min(15, lastRow); r++)
            {
                for (int c = 1; c <= lastCol; c++)
                {
                    var label = GetCellValue(ws, r, c)?.ToLowerInvariant() ?? "";
                    if (label.Contains("numéro") && label.Contains("client"))
                        numeroClient ??= FindRightOrBelowValue(ws, r, c, lastCol);
                    else if (label.Contains("producteur"))
                        producteur ??= FindRightOrBelowValue(ws, r, c, lastCol);
                    else if (label.Contains("entreprise"))
                        numeroEntreprise ??= FindRightOrBelowValue(ws, r, c, lastCol);
                    else if (label.Contains("e-mail") || label.Contains("email"))
                        email ??= FindRightOrBelowValue(ws, r, c, lastCol);
                }
            }

            var clients = await _dbContext.Clients
                .AsNoTracking()
                .Where(x => !x.Is_deleted)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(numeroEntreprise))
            {
                var cleanNum = Regex.Replace(numeroEntreprise, @"[^0-9A-Za-z]", "");
                var byNum = clients.FirstOrDefault(x =>
                    !string.IsNullOrWhiteSpace(x.Numero_entreprise) &&
                    Regex.Replace(x.Numero_entreprise, @"[^0-9A-Za-z]", "")
                        .Equals(cleanNum, StringComparison.OrdinalIgnoreCase));
                if (byNum != null) return byNum.Id_client;
            }

            if (!string.IsNullOrWhiteSpace(email))
            {
                var byEmail = clients.FirstOrDefault(x =>
                    !string.IsNullOrWhiteSpace(x.Email) &&
                    x.Email.Trim().Equals(email.Trim(), StringComparison.OrdinalIgnoreCase));
                if (byEmail != null) return byEmail.Id_client;
            }

            if (!string.IsNullOrWhiteSpace(producteur))
            {
                var byName = clients.FirstOrDefault(x =>
                    !string.IsNullOrWhiteSpace(x.Nom_entreprise) &&
                    x.Nom_entreprise.Trim().Equals(producteur.Trim(), StringComparison.OrdinalIgnoreCase));
                if (byName != null) return byName.Id_client;
            }

            warnings.Add($"Client introuvable (Numéro client : '{numeroClient ?? "—"}', Producteur : '{producteur ?? "—"}', N° Entreprise : '{numeroEntreprise ?? "—"}', E-mail : '{email ?? "—"}').");
            return null;
        }
        private static EnlevementInfo ExtractEnlevementInfo(IXLWorksheet ws, int lastRow, int lastCol)
        {
            string? numEnl = null;
            string? dateCollecte = null;

            for (int r = 1; r <= Math.Min(15, lastRow); r++)
            {
                for (int c = 1; c <= lastCol; c++)
                {
                    var label = NormalizeText(GetCellValue(ws, r, c) ?? "");
                    if (string.IsNullOrWhiteSpace(label)) continue;

                    if (label.Contains("enlèvement") || label.Contains("enlevement"))
                        numEnl ??= FindRightOrBelowValue(ws, r, c, lastCol);
                    else if (label.Contains("date de collecte") || label.Contains("collecte"))
                        dateCollecte ??= FindRightOrBelowValue(ws, r, c, lastCol);
                }
            }

            return new EnlevementInfo(numEnl, dateCollecte);
        }

        private static string FormatEnlevementTag(EnlevementInfo info)
        {
            if (string.IsNullOrWhiteSpace(info.NumeroEnlevement) && string.IsNullOrWhiteSpace(info.DateCollecte))
                return "";

            if (!string.IsNullOrWhiteSpace(info.NumeroEnlevement) && !string.IsNullOrWhiteSpace(info.DateCollecte))
                return $"Enl. {info.NumeroEnlevement.Trim()} ({info.DateCollecte.Trim()})";

            return !string.IsNullOrWhiteSpace(info.NumeroEnlevement)
                ? $"Enl. {info.NumeroEnlevement.Trim()}"
                : $"Collecte {info.DateCollecte!.Trim()}";
        }
        private static FormattingRules DetectFormattingAndFormattingRules(IXLWorksheet ws, int lastRow, int lastCol)
        {
            bool hdd = false;
            bool simpleFmt = false;
            bool fmt1 = false;
            bool fmt3 = false;
            bool destruction = false;

            for (int r = 1; r <= Math.Min(35, lastRow); r++)
            {
                for (int c = 1; c <= lastCol; c++)
                {
                    var raw = GetCellValue(ws, r, c);
                    if (string.IsNullOrWhiteSpace(raw)) continue;

                    var txt = NormalizeText(raw);

                    if (txt.Contains("enlever hdd") || txt.Contains("enlever disque"))
                        hdd = true;

                    // Сначала проверяем более конкретные варианты (3 passes, 1 passe), затем simple
                    if (txt.Contains("trois passes") || txt.Contains("3 passes"))
                        fmt3 = true;
                    else if (txt.Contains("une passe") || txt.Contains("1 passe") || txt.Contains("1-passe"))
                        fmt1 = true;
                    else if (txt.Contains("simple formatage") || txt.Contains("formatage simple"))
                        simpleFmt = true;
                    if(txt.Contains("destruction")) 
                        destruction = true;
                }
            }

            return new FormattingRules(hdd, simpleFmt, fmt1, fmt3, destruction);
        }

        private static Dictionary<string, (string? CodeEuralNoSpace, string? CodeDr)> ParseSummaryCodesMap(IXLWorksheet ws, int lastRow, int lastCol)
        {
            var map = new Dictionary<string, (string? CodeEuralNoSpace, string? CodeDr)>(StringComparer.OrdinalIgnoreCase);
            for (int r = 1; r <= Math.Min(lastRow, BlueTableHeaderRow -1); r++)
            {
                var colA = GetCellValue(ws, r, 1);

                if(string.IsNullOrWhiteSpace(colA)) continue;

                string? foundEural = null;
                string? foundDr = null;

                for (int c = 2; c <= lastCol; c++)
                {
                    var val = GetCellValue(ws, r, c);

                    if (string.IsNullOrWhiteSpace(val)) continue;

                    var trimmed = val.Trim();

                    if (Regex.IsMatch(trimmed, @"^[RD]\d{1,2}$", RegexOptions.IgnoreCase))
                    {

                        foundDr = trimmed.ToUpperInvariant();
                    }
                    else if (Regex.IsMatch(trimmed, @"^\d{2}\s*\d{2}\s*\d{2}\*?$"))
                    {
                        foundEural = Regex.Replace(trimmed, @"\s+", "");
                    }
                    //else if (Regex.IsMatch(trimmed, @"^\d{2}\s*\d{2}\s*\d{2}\*?$"))
                    //{
                    //    foundEural = Regex.Replace(trimmed, @"\s+", "");
                    //}
                }
                if (!string.IsNullOrWhiteSpace(foundEural) || !string.IsNullOrWhiteSpace(foundDr))
                {
                    map[colA.Trim()] = (foundEural, foundDr);
                }
            }
            return map;
        }
        private static bool HasExpectedProductHeader(IXLWorksheet ws, int row, int maxCol)
        {
            if (row > (ws.LastRowUsed()?.RowNumber() ?? 0)) return false;
            int hits = 0;
            for (int c = 1; c <= maxCol; c++)
            {
                var h = GetCellValue(ws, row, c)?.ToLowerInvariant() ?? "";
                if (h.Contains("modèle") || h.Contains("modele") ||
                    h.Contains("série") || h.Contains("serie") ||
                    h.Contains("quantité") || h.Contains("quantite") ||
                    h.Contains("marque") || h.Contains("palette"))
                {
                    hits++;
                }
            }
            return hits >= 2;
        }
        private static int FindProductHeaderRow(IXLWorksheet ws, int lastRow, int maxCol)
        {
            for (int r = 1; r <= lastRow; r++)
            {
                if (HasExpectedProductHeader(ws, r, maxCol))
                    return r;
            }
            return 0;
        }
        private static Dictionary<string, int> MapProductColumns(IXLWorksheet ws, int headerRow, int maxCol)
        {
            var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            for (int c = 1; c <= maxCol; c++)
            {
                var h = GetCellValue(ws, headerRow, c)?.ToLowerInvariant() ?? "";
                if (string.IsNullOrWhiteSpace(h)) continue;

                if (h.StartsWith("type")) map["type"] = c;
                else if (h.Contains("marque")) map["marque"] = c;
                else if (h.Contains("modèle") || h.Contains("modele")) map["modele"] = c;
                else if (h.Contains("divers")) map["divers"] = c;
                else if (h.Contains("série") || h.Contains("serie") || h.Contains("s/n")) map["serie"] = c;
                else if (h.Contains("quantit") || h.Contains("qté") || h.Contains("qte")) map["quantite"] = c;
                else if (h.Contains("note")) map["notes"] = c;
                else if (h.Contains("poids") || h == "kg") map["poids"] = c;
                else if (h.Contains("palette")) map["palette"] = c;
            }

            return map;
        }
        private static int? ResolveDiversId(List<Divers> diversList, string? diversVal)
        {
            if (string.IsNullOrWhiteSpace(diversVal))
                return null;

            var normDivers = NormalizeText(diversVal);
            return diversList.FirstOrDefault(d =>
                !string.IsNullOrWhiteSpace(d.Nom) &&
                NormalizeText(d.Nom) == normDivers)?.Id_divers;
        }
        private static int? ResolvePoidsId(
            List<Poids> poidsList,
            string? diversVal,
            string? typeVal,
            string? poidsRaw)
        {
            //var targetName = !string.IsNullOrWhiteSpace(diversVal) ? diversVal : typeVal;
            //if (!string.IsNullOrWhiteSpace(diversVal))
            //{
            //    var byDiversVal = poidsList.FirstOrDefault(p =>
            //        !string.IsNullOrWhiteSpace(p.Designation) &&
            //        NormalizeText(p.Designation) == NormalizeText(diversVal)
            //        //p.Designation.Trim().Equals(diversVal.Trim(), StringComparison.OrdinalIgnoreCaseµ
            //        );
            //    if (byDiversVal != null) return byDiversVal.Id_poids;
            //}

            //if (!string.IsNullOrWhiteSpace(typeVal))
            //{
            //    var cleaned = typeVal.Replace("kg", "", StringComparison.OrdinalIgnoreCase).Replace(',', '.').Trim();
            //    if (decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out var val))
            //    {
            //        var byWeight = poidsList.FirstOrDefault(p =>
            //            p.Poids_valeur.HasValue && Math.Abs(p.Poids_valeur.Value - val) < 0.001m);
            //        if (byWeight != null) return byWeight.Id_poids;
            //    }
            //}
            foreach (var candidate in new[] { diversVal, typeVal })
            {
                if (string.IsNullOrWhiteSpace(candidate)) continue;
                var normCand = NormalizeText(candidate);

                var exact = poidsList.FirstOrDefault(p =>
                    !string.IsNullOrWhiteSpace(p.Designation) &&
                    NormalizeText(p.Designation) == normCand);
                if (exact != null) return exact.Id_poids;
            }

            foreach (var candidate in new[] { diversVal, typeVal })
            {
                if (string.IsNullOrWhiteSpace(candidate)) continue;
                var normCand = NormalizeText(candidate);

                var partial = poidsList.FirstOrDefault(p =>
                    !string.IsNullOrWhiteSpace(p.Designation) &&
                    (NormalizeText(p.Designation).Contains(normCand) || normCand.Contains(NormalizeText(p.Designation))));
                if (partial != null) return partial.Id_poids;
            }

            if (!string.IsNullOrWhiteSpace(poidsRaw))
            {
                var cleaned = poidsRaw.Replace("kg", "", StringComparison.OrdinalIgnoreCase)
                    .Replace(',', '.')
                    .Trim();
                if (decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out var val))
                {
                    var byWeight = poidsList.FirstOrDefault(p =>
                        p.Poids_valeur.HasValue && Math.Abs(p.Poids_valeur.Value - val) < 0.001m);
                    if (byWeight != null) return byWeight.Id_poids;
                }
            }
            return null;
        }
        private static string NormalizeText(string value)
        {
            var trimmed = value.Trim();
            var normalized = trimmed.Normalize(System.Text.NormalizationForm.FormD);
            var sb = new StringBuilder(normalized.Length);

            foreach (var ch in normalized)
            {
                var category = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (category != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(char.ToLowerInvariant(ch));
                }
            }

            return Regex.Replace(sb.ToString(), @"\s+", " ");
        }
        private static string? FindRightOrBelowValue(IXLWorksheet ws, int row, int col, int lastCol)
        {
            for (int c = col + 1; c <= Math.Min(col + 3, lastCol); c++)
            {
                var v = GetCellValue(ws, row, c);
                if (!string.IsNullOrWhiteSpace(v)) return v;
            }
            return GetCellValue(ws, row + 1, col);
        }
        private static string? GetCol(IXLWorksheet ws, int row, Dictionary<string, int> colMap, string key, int maxCol)
        {
            if (!colMap.TryGetValue(key, out var col) || col > maxCol) return null;
            return GetCellValue(ws, row, col);
        }
        private static string? GetCellValue(IXLWorksheet ws, int row, int col)
        {
            var cell = ws.Cell(row, col);
            if (cell.IsEmpty()) return null;
            var val = cell.GetFormattedString()?.Trim();

            return string.IsNullOrWhiteSpace(val) ? null : val;
        }
        private static int? ParseNullableInt(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            var digitsOnly = Regex.Match(raw.Trim(), @"-?\d+");
            return digitsOnly.Success && int.TryParse(digitsOnly.Value, out var n) ? n : null;
        }
        private static string? Truncate(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            var trimmed = value.Trim();
            return trimmed.Length > maxLength ? trimmed.Substring(0, maxLength) : trimmed;
        }

    }
}
