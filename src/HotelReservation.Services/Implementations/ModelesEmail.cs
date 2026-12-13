using System.Net;
using HotelReservation.Data.Entities;

namespace HotelReservation.Services.Implementations;

/// <summary>Contenu HTML des e-mails envoyés aux clients.</summary>
internal static class ModelesEmail
{
    /// <summary>E-mail « Envoyer confirmation e-mail » : la réservation doit être chargée avec son client et sa chambre (et son type).</summary>
    public static (string Sujet, string CorpsHtml) Confirmation(Reservation reservation, decimal prixTotal)
    {
        var sujet = $"Confirmation de votre réservation n°{reservation.Id}";
        var corps = $"""
            <p>Bonjour {Html(reservation.Client.Prenom)} {Html(reservation.Client.Nom)},</p>
            <p>Votre réservation est confirmée. Voici son récapitulatif :</p>
            <ul>
              <li><strong>Réservation :</strong> n°{reservation.Id}</li>
              <li><strong>Chambre :</strong> {Html(reservation.Chambre.Numero)} ({Html(reservation.Chambre.TypeChambre.Nom)})</li>
              <li><strong>Arrivée :</strong> {Formats.Date(reservation.DateDebut)}</li>
              <li><strong>Départ :</strong> {Formats.Date(reservation.DateFin)}</li>
              <li><strong>Nuits :</strong> {CalculSejour.NombreNuits(reservation.DateDebut, reservation.DateFin)}</li>
              <li><strong>Prix total :</strong> {Formats.Prix(prixTotal)}</li>
            </ul>
            <p>Présentez le QR code de votre bon de réservation à la réception le jour de votre arrivée.</p>
            <p>À bientôt,<br/>L'équipe de l'hôtel</p>
            """;
        return (sujet, corps);
    }

    public static (string Sujet, string CorpsHtml) Annulation(Reservation reservation, decimal montantRembourse)
    {
        var sujet = $"Annulation de votre réservation n°{reservation.Id}";
        var remboursement = montantRembourse > 0
            ? $"<p>Un remboursement de {Formats.Prix(montantRembourse)} a été enregistré.</p>"
            : string.Empty;
        var corps = $"""
            <p>Bonjour {Html(reservation.Client.Prenom)} {Html(reservation.Client.Nom)},</p>
            <p>Votre réservation n°{reservation.Id} (chambre {Html(reservation.Chambre.Numero)},
            du {Formats.Date(reservation.DateDebut)} au {Formats.Date(reservation.DateFin)}) a bien été annulée.</p>
            {remboursement}
            <p>L'équipe de l'hôtel</p>
            """;
        return (sujet, corps);
    }

    private static string Html(string texte) => WebUtility.HtmlEncode(texte);
}
