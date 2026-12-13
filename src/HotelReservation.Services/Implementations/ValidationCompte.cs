using System.ComponentModel.DataAnnotations;
using System.Text;
using HotelReservation.Services.Exceptions;

namespace HotelReservation.Services.Implementations;

/// <summary>Contrôles communs aux comptes clients et aux comptes du personnel.</summary>
internal static class ValidationCompte
{
    public const int LongueurMinMotDePasse = 8;

    /// <summary>BCrypt ne prend en compte que les 72 premiers octets du mot de passe.</summary>
    public const int OctetsMaxMotDePasse = 72;

    /// <summary>Supprime les espaces et met l'e-mail en minuscules pour garantir l'unicité.</summary>
    public static string NormaliserEmail(string? email)
    {
        var normalise = (email ?? string.Empty).Trim().ToLowerInvariant();
        if (normalise.Length == 0 || normalise.Length > 256 || !new EmailAddressAttribute().IsValid(normalise))
            throw new RegleMetierException("L'adresse e-mail n'est pas valide.");
        return normalise;
    }

    public static void ValiderMotDePasse(string? motDePasse)
    {
        if (string.IsNullOrEmpty(motDePasse)
            || motDePasse.Length < LongueurMinMotDePasse
            || !motDePasse.Any(char.IsLetter)
            || !motDePasse.Any(char.IsDigit))
        {
            throw new RegleMetierException(
                $"Le mot de passe doit contenir au moins {LongueurMinMotDePasse} caractères, dont une lettre et un chiffre.");
        }

        if (Encoding.UTF8.GetByteCount(motDePasse) > OctetsMaxMotDePasse)
            throw new RegleMetierException("Le mot de passe est trop long (72 caractères maximum).");
    }

    public static string Obligatoire(string? valeur, string champ, int longueurMax)
    {
        var texte = valeur?.Trim() ?? string.Empty;
        if (texte.Length == 0)
            throw new RegleMetierException($"Le champ « {champ} » est obligatoire.");
        if (texte.Length > longueurMax)
            throw new RegleMetierException($"Le champ « {champ} » ne doit pas dépasser {longueurMax} caractères.");
        return texte;
    }

    public static string? Facultatif(string? valeur, string champ, int longueurMax)
    {
        var texte = valeur?.Trim();
        if (string.IsNullOrEmpty(texte))
            return null;
        if (texte.Length > longueurMax)
            throw new RegleMetierException($"Le champ « {champ} » ne doit pas dépasser {longueurMax} caractères.");
        return texte;
    }
}
