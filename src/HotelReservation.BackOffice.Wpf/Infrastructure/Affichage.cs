using System.Globalization;
using HotelReservation.Services.Implementations;

namespace HotelReservation.BackOffice.Wpf.Infrastructure;

/// <summary>Formats d'affichage à la française (dates jj/mm/aaaa, montants en dirhams).</summary>
public static class Affichage
{
    public static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    public static string Prix(decimal montant) => Monnaie.Formater(montant);

    public static string Date(DateTime date) => date.ToString("dd/MM/yyyy", Francais);

    /// <summary>Date enregistrée en UTC (création, paiement, alerte) affichée à l'heure locale du poste.</summary>
    public static string DateHeure(DateTime utc) => VersLocal(utc).ToString("dd/MM/yyyy HH:mm", Francais);

    public static DateTime VersLocal(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();

    /// <summary>« Yassine Ait El Gazzar » donne « YA ».</summary>
    public static string Initiales(string? nomComplet)
        => string.Concat((nomComplet ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(m => char.ToUpper(m[0], Francais)));

    /// <summary>Accepte « 12,50 », « 12.50 » ou « 1 250 » : renvoie null si le texte n'est pas un nombre.</summary>
    public static decimal? LireMontant(string? texte)
    {
        var nettoye = (texte ?? string.Empty).Trim().Replace(" ", string.Empty).Replace("\u00A0", string.Empty)
            .Replace("\u202F", string.Empty).Replace("DH", string.Empty, StringComparison.OrdinalIgnoreCase).Replace(',', '.');
        return decimal.TryParse(nettoye, NumberStyles.Number, CultureInfo.InvariantCulture, out var nombre) ? nombre : null;
    }

    public static string EcrireMontant(decimal? montant) => montant?.ToString("0.##", Francais) ?? string.Empty;
}

/// <summary>Élément d'une liste déroulante : libellé affiché et valeur (null = « Tous »).</summary>
public record Option<T>(string Libelle, T Valeur) : IOption
{
    object? IOption.ValeurObjet => Valeur;

    public override string ToString() => Libelle;
}

public interface IOption
{
    object? ValeurObjet { get; }
}
