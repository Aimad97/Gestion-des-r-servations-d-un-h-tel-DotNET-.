namespace HotelReservation.Services.Models;

/// <summary>Données nécessaires pour créer une réservation.</summary>
/// <param name="EmployeId">Employé qui saisit la réservation au guichet (nul pour une réservation en ligne).</param>
/// <param name="EnLigne">Vrai depuis le site : la réservation expire si le client ne choisit pas son règlement.</param>
public record DemandeReservation(
    int ClientId,
    int ChambreId,
    DateTime DateDebut,
    DateTime DateFin,
    int? EmployeId = null,
    bool EnLigne = false);
