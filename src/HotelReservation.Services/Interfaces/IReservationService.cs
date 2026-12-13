using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Models;

namespace HotelReservation.Services.Interfaces;

/// <summary>Cycle de vie d'une réservation : création, modification, confirmation, annulation, fin de séjour.</summary>
public interface IReservationService
{
    /// <summary>Crée une réservation « EnAttente » après avoir vérifié les dates, l'état de la chambre et le chevauchement.</summary>
    Task<Reservation> CreerReservationAsync(DemandeReservation demande);

    /// <summary>Change les dates (et éventuellement la chambre) d'une réservation en attente ou confirmée.</summary>
    Task<Reservation> ModifierReservationAsync(int reservationId, DateTime nouvelleDateDebut, DateTime nouvelleDateFin, int? nouvelleChambreId = null);

    /// <summary>
    /// Annule une réservation et rembourse ses paiements. Si <paramref name="clientId"/> est fourni (annulation depuis le site),
    /// la réservation doit appartenir à ce client et ne pas avoir commencé.
    /// </summary>
    Task<Reservation> AnnulerReservationAsync(int reservationId, int? clientId = null);

    /// <summary>Le client choisit de payer à la réception : la réservation reste en attente mais n'expire plus.</summary>
    Task<Reservation> ChoisirReglementSurPlaceAsync(int reservationId, int clientId);

    /// <summary>Confirme une réservation en attente (paiement complet ou validation manuelle), génère le QR code et envoie l'e-mail.</summary>
    Task<Reservation> ConfirmerReservationAsync(int reservationId, int? employeId = null);

    /// <summary>Clôture le séjour (départ du client).</summary>
    Task<Reservation> TerminerReservationAsync(int reservationId);

    /// <summary>Vrai si une autre réservation active occupe déjà la chambre sur une partie de la période.</summary>
    Task<bool> VerifierChevauchementAsync(int chambreId, DateTime dateDebut, DateTime dateFin, int? reservationIdExclue = null);

    Task<decimal> CalculerPrixTotalAsync(int reservationId);

    /// <summary>Réservation avec son client, sa chambre, son type de chambre, ses paiements et l'employé qui la suit.</summary>
    Task<Reservation?> ConsulterReservationAsync(int reservationId);

    Task<List<Reservation>> ListerReservationsAsync(StatutReservation? statut = null);

    /// <summary>Recherche multicritère du back office (texte, statut, période, client, chambre).</summary>
    Task<List<Reservation>> RechercherReservationsAsync(FiltreReservations filtre);

    /// <summary>
    /// Retrouve une réservation à partir du contenu de son QR code (scanné à la réception) ou de son numéro
    /// (« 42 » ou « RES-000042 »). Renvoie null si aucune réservation ne correspond.
    /// </summary>
    Task<Reservation?> TrouverParCodeAsync(string code);

    /// <summary>
    /// Enregistre l'arrivée du client (check-in) : la réservation doit être confirmée et le séjour doit couvrir aujourd'hui.
    /// L'arrivée est tracée par une alerte et l'employé est associé à la réservation s'il n'y en avait pas.
    /// </summary>
    Task<Reservation> EnregistrerArriveeAsync(int reservationId, int? employeId = null);
}
