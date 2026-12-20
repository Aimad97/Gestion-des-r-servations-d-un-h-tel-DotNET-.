using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ClosedXML.Excel;
using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Services.Implementations;

public class ImportService(HotelDbContext db, IClientService clients, ITypeChambreService typesChambre) : IImportService
{
    public async Task<ResultatImport> ImporterClientsAsync(Stream fichier, string nomFichier)
    {
        var lignes = FichierTableau.Lire(fichier, nomFichier);
        FichierTableau.VerifierColonnes(lignes, "nom", "prenom", "email");

        int ajoutes = 0, ignores = 0;
        var erreurs = new List<string>();
        foreach (var (numero, ligne) in lignes)
        {
            var email = ligne.GetValueOrDefault("email")?.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(email))
            {
                erreurs.Add($"Ligne {numero} : l'e-mail est vide.");
                continue;
            }
            if (await db.Clients.AnyAsync(c => c.Email == email))
            {
                ignores++;
                continue;
            }
            try
            {
                await clients.CreerCompteAsync(new InscriptionClient(
                    ligne.GetValueOrDefault("nom") ?? string.Empty, ligne.GetValueOrDefault("prenom") ?? string.Empty,
                    email, ligne.GetValueOrDefault("telephone"), MotDePasseProvisoire()));
                ajoutes++;
            }
            catch (RegleMetierException ex)
            {
                erreurs.Add($"Ligne {numero} : {ex.Message}");
            }
        }
        return new ResultatImport(ajoutes, ignores, erreurs);
    }

    public async Task<ResultatImport> ImporterTypesChambreAsync(Stream fichier, string nomFichier)
    {
        var lignes = FichierTableau.Lire(fichier, nomFichier);
        FichierTableau.VerifierColonnes(lignes, "nom", "prix", "capacite");

        var existants = (await typesChambre.ConsulterTypesAsync()).Select(t => t.Nom.Trim().ToLowerInvariant()).ToHashSet();
        int ajoutes = 0, ignores = 0;
        var erreurs = new List<string>();
        foreach (var (numero, ligne) in lignes)
        {
            var nom = ligne.GetValueOrDefault("nom")?.Trim();
            if (string.IsNullOrEmpty(nom))
            {
                erreurs.Add($"Ligne {numero} : le nom est vide.");
                continue;
            }
            if (existants.Contains(nom.ToLowerInvariant()))
            {
                ignores++;
                continue;
            }
            if (FichierTableau.LireMontant(ligne.GetValueOrDefault("prix")) is not decimal prix)
            {
                erreurs.Add($"Ligne {numero} : le prix « {ligne.GetValueOrDefault("prix")} » n'est pas valide.");
                continue;
            }
            if (!int.TryParse(ligne.GetValueOrDefault("capacite")?.Trim(), out var capacite))
            {
                erreurs.Add($"Ligne {numero} : la capacité « {ligne.GetValueOrDefault("capacite")} » n'est pas valide.");
                continue;
            }
            try
            {
                var image = ligne.GetValueOrDefault("image")?.Trim();
                await typesChambre.AjouterTypeAsync(new TypeChambre
                {
                    Nom = nom,
                    Description = ligne.GetValueOrDefault("description")?.Trim(),
                    PrixParNuit = prix,
                    Capacite = capacite,
                    ImageUrl = string.IsNullOrEmpty(image) ? null : image,
                });
                existants.Add(nom.ToLowerInvariant());
                ajoutes++;
            }
            catch (RegleMetierException ex)
            {
                erreurs.Add($"Ligne {numero} : {ex.Message}");
            }
        }
        return new ResultatImport(ajoutes, ignores, erreurs);
    }

    /// <summary>Même règle que la création au guichet : 10 caractères avec au moins une lettre et un chiffre.</summary>
    private static string MotDePasseProvisoire()
    {
        const string lettres = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ";
        const string chiffres = "23456789";
        var caracteres = RandomNumberGenerator.GetItems<char>(lettres + chiffres, 8).ToList();
        caracteres.Add(RandomNumberGenerator.GetItems<char>(lettres, 1)[0]);
        caracteres.Add(RandomNumberGenerator.GetItems<char>(chiffres, 1)[0]);
        return new string(caracteres.ToArray());
    }
}

/// <summary>Lecture d'un tableau (première feuille Excel ou fichier CSV) : une ligne = dictionnaire colonne → valeur.</summary>
public static class FichierTableau
{
    /// <summary>Noms de colonnes acceptés, ramenés à une clé simple (sans accents ni majuscules).</summary>
    private static readonly Dictionary<string, string> Alias = new()
    {
        ["nom"] = "nom", ["prenom"] = "prenom", ["email"] = "email", ["e-mail"] = "email", ["mail"] = "email",
        ["telephone"] = "telephone", ["tel"] = "telephone", ["description"] = "description",
        ["prix"] = "prix", ["prix / nuit"] = "prix", ["prix/nuit"] = "prix", ["prix par nuit"] = "prix",
        ["capacite"] = "capacite", ["personnes"] = "capacite", ["image"] = "image", ["image url"] = "image",
    };

    public static List<(int Numero, Dictionary<string, string> Valeurs)> Lire(Stream fichier, string nomFichier)
    {
        var extension = Path.GetExtension(nomFichier).ToLowerInvariant();
        var tableau = extension switch
        {
            ".xlsx" => LireExcel(fichier),
            ".csv" or ".txt" => LireCsv(fichier),
            _ => throw new RegleMetierException("Format non pris en charge : choisissez un fichier Excel (.xlsx) ou CSV (.csv)."),
        };
        if (tableau.Count == 0)
            throw new RegleMetierException("Le fichier est vide.");

        var entetes = tableau[0].Select(Cle).ToList();
        var resultat = new List<(int, Dictionary<string, string>)>();
        for (var i = 1; i < tableau.Count; i++)
        {
            if (tableau[i].All(string.IsNullOrWhiteSpace))
                continue;
            var valeurs = new Dictionary<string, string>();
            for (var j = 0; j < entetes.Count && j < tableau[i].Count; j++)
                if (entetes[j] is { } cle && !valeurs.ContainsKey(cle))
                    valeurs[cle] = tableau[i][j];
            resultat.Add((i + 1, valeurs));
        }
        return resultat;
    }

    public static void VerifierColonnes(List<(int Numero, Dictionary<string, string> Valeurs)> lignes, params string[] obligatoires)
    {
        var presentes = lignes.SelectMany(l => l.Valeurs.Keys).ToHashSet();
        var manquantes = obligatoires.Where(c => !presentes.Contains(c)).ToList();
        if (lignes.Count > 0 && manquantes.Count > 0)
            throw new RegleMetierException($"Colonne(s) manquante(s) dans le fichier : {string.Join(", ", manquantes)}.");
    }

    /// <summary>« 650 », « 650,00 DH », « 1 500 » ou « 1500.5 ».</summary>
    public static decimal? LireMontant(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
            return null;
        var nettoye = new string(texte.Where(c => char.IsDigit(c) || c is ',' or '.' or '-').ToArray()).Replace(',', '.');
        return decimal.TryParse(nettoye, NumberStyles.Number, CultureInfo.InvariantCulture, out var montant) ? montant : null;
    }

    private static string? Cle(string entete)
    {
        var sansAccents = new string(entete.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
        return Alias.GetValueOrDefault(sansAccents);
    }

    private static List<List<string>> LireExcel(Stream fichier)
    {
        using var classeur = new XLWorkbook(fichier);
        var feuille = classeur.Worksheets.First();
        var plage = feuille.RangeUsed();
        if (plage is null)
            return [];
        return plage.Rows().Select(r => r.Cells(1, plage.ColumnCount()).Select(c => c.GetFormattedString().Trim()).ToList()).ToList();
    }

    /// <summary>CSV avec « ; » ou « , » comme séparateur (détecté sur la première ligne) et valeurs entre guillemets.</summary>
    private static List<List<string>> LireCsv(Stream fichier)
    {
        using var lecteur = new StreamReader(fichier, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var texte = lecteur.ReadToEnd();
        var premiereLigne = texte.Split('\n')[0];
        var separateur = premiereLigne.Count(c => c == ';') >= premiereLigne.Count(c => c == ',') ? ';' : ',';

        var lignes = new List<List<string>>();
        var ligne = new List<string>();
        var champ = new StringBuilder();
        var entreGuillemets = false;
        for (var i = 0; i < texte.Length; i++)
        {
            var c = texte[i];
            if (entreGuillemets)
            {
                if (c == '"' && i + 1 < texte.Length && texte[i + 1] == '"') { champ.Append('"'); i++; }
                else if (c == '"') entreGuillemets = false;
                else champ.Append(c);
            }
            else if (c == '"') entreGuillemets = true;
            else if (c == separateur) { ligne.Add(champ.ToString().Trim()); champ.Clear(); }
            else if (c == '\n')
            {
                ligne.Add(champ.ToString().Trim()); champ.Clear();
                lignes.Add(ligne); ligne = [];
            }
            else if (c != '\r') champ.Append(c);
        }
        if (champ.Length > 0 || ligne.Count > 0)
        {
            ligne.Add(champ.ToString().Trim());
            lignes.Add(ligne);
        }
        return lignes;
    }
}

/// <summary>Version CSV d'un export Excel : même contenu, séparateur « ; » et UTF-8 pour qu'Excel l'ouvre correctement en français.</summary>
public static class ExportCsv
{
    public static byte[] DepuisExcel(byte[] classeurExcel)
    {
        using var flux = new MemoryStream(classeurExcel);
        using var classeur = new XLWorkbook(flux);
        var feuille = classeur.Worksheets.First();
        var plage = feuille.RangeUsed();
        var texte = new StringBuilder();
        if (plage is not null)
        {
            foreach (var ligne in plage.Rows())
            {
                var cellules = ligne.Cells(1, plage.ColumnCount()).Select(c =>
                {
                    string valeur;
                    try { valeur = c.GetFormattedString(); }
                    catch { valeur = string.Empty; } // formule qui ne peut pas être calculée (ligne de total)
                    return valeur.Contains(';') || valeur.Contains('"') || valeur.Contains('\n')
                        ? "\"" + valeur.Replace("\"", "\"\"") + "\""
                        : valeur;
                });
                texte.Append(string.Join(";", cellules)).Append("\r\n");
            }
        }
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(texte.ToString())];
    }
}
