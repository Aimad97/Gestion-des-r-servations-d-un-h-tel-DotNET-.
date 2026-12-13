using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;

namespace HotelReservation.Services.Interfaces;

public interface IPaiementService
{
    /// <summary>
    /// Enregistre un paiement. Quand la réservation est entièrement payée, elle passe automatiquement en « Confirmee ».
    /// </summary>
    Task<Paiement> EnregistrerPaiementAsync(int reservationId, decimal montant, ModePaiement mode, StatutPaiement statut = StatutPaiement.Paye);

    /// <summary>Valide un paiement en attente (virement reçu...).</summary>
    Task<Paiement> ValiderPaiementAsync(int paiementId);

    /// <summary>Marque un paiement en attente comme échoué et crée une alerte.</summary>
    Task<Paiement> MarquerPaiementEchoueAsync(int paiementId);

    /// <summary>Vrai si la réservation est entièrement payée.</summary>
    Task<bool> VerifierPaiementAsync(int reservationId);

    /// <summary>Prix total du séjour moins les paiements réussis.</summary>
    Task<decimal> CalculerSoldeRestantAsync(int reservationId);

    Task<List<Paiement>> ListerPaiementsAsync(int? reservationId = null);
}
