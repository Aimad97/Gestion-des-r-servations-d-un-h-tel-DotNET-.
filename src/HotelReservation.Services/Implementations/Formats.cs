using System.Globalization;

namespace HotelReservation.Services.Implementations;

/// <summary>Formats d'affichage communs aux messages, alertes et e-mails.</summary>
internal static class Formats
{
    public static string Date(DateTime date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    public static string Prix(decimal montant) => Monnaie.Formater(montant);
}
