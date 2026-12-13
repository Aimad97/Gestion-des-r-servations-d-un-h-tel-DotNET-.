using HotelReservation.Data.Enums;

namespace HotelReservation.Services.Models;

/// <summary>
/// Critères de recherche des réservations dans le back office. Tous les critères sont facultatifs.
/// </summary>
/// <param name="Recherche">Numéro de réservation, nom, prénom ou e-mail du client, ou numéro de chambre.</param>
/// <param name="Statut">Statut de la réservation.</param>
/// <param name="Du">Séjours qui se terminent après cette date (inclus).</param>
/// <param name="Au">Séjours qui commencent avant cette date (inclus).</param>
/// <param name="ClientId">Réservations d'un client.</param>
/// <param name="ChambreId">Réservations d'une chambre.</param>
public record FiltreReservations(
    string? Recherche = null,
    StatutReservation? Statut = null,
    DateTime? Du = null,
    DateTime? Au = null,
    int? ClientId = null,
    int? ChambreId = null);
