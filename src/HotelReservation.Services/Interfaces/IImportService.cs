namespace HotelReservation.Services.Interfaces;

/// <summary>Résultat d'un import : lignes ajoutées, lignes ignorées (déjà en base) et erreurs par ligne.</summary>
public record ResultatImport(int Ajoutes, int Ignores, List<string> Erreurs)
{
    public string Resume()
    {
        var texte = $"{Ajoutes} ligne(s) ajoutée(s), {Ignores} ignorée(s) car déjà présente(s).";
        if (Erreurs.Count > 0)
            texte += $"\n\n{Erreurs.Count} erreur(s) :\n" + string.Join("\n", Erreurs.Take(15)) + (Erreurs.Count > 15 ? "\n..." : string.Empty);
        return texte;
    }
}

/// <summary>Import de données depuis un fichier Excel (.xlsx) ou CSV (.csv).</summary>
public interface IImportService
{
    /// <summary>Colonnes : Nom, Prénom, E-mail, Téléphone (facultatif). Un mot de passe provisoire est créé pour chaque client.</summary>
    Task<ResultatImport> ImporterClientsAsync(Stream fichier, string nomFichier);

    /// <summary>Colonnes : Nom, Description, Prix / nuit, Capacité, Image (facultatif).</summary>
    Task<ResultatImport> ImporterTypesChambreAsync(Stream fichier, string nomFichier);
}
