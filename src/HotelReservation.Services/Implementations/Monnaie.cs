using System.Globalization;

namespace HotelReservation.Services.Implementations;

/// <summary>Monnaie de l'hôtel : le seul endroit à changer pour afficher les prix dans une autre monnaie.</summary>
public static class Monnaie
{
    public const string Symbole = "DH";

    private static readonly CultureInfo Culture = CreerCulture();

    /// <summary>« 1 250,00 DH ».</summary>
    public static string Formater(decimal montant) => montant.ToString("C2", Culture);

    /// <summary>« 90 DH » quand il n'y a pas de centimes, sinon « 90,50 DH ».</summary>
    public static string FormaterCourt(decimal montant)
        => montant == decimal.Truncate(montant) ? montant.ToString("C0", Culture) : Formater(montant);

    private static CultureInfo CreerCulture()
    {
        var culture = (CultureInfo)CultureInfo.GetCultureInfo("fr-FR").Clone();
        culture.NumberFormat.CurrencySymbol = Symbole;
        return culture;
    }
}
