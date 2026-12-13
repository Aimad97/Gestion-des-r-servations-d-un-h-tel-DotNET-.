namespace HotelReservation.Services.Interfaces;

/// <summary>Documents PDF remis au client (QuestPDF).</summary>
public interface IDocumentPdfService
{
    /// <summary>Reçu d'un paiement réussi (ou remboursé). Lève une RegleMetierException pour un paiement en attente ou échoué.</summary>
    Task<byte[]> GenererRecuPaiementAsync(int paiementId);

    /// <summary>Bon de réservation avec le QR code à présenter à l'arrivée. La réservation doit être confirmée ou terminée.</summary>
    Task<byte[]> GenererBonReservationAsync(int reservationId);
}
