using HotelReservation.Data.Entities;

namespace HotelReservation.Services.Models;

/// <summary>Indicateurs affichés sur la page d'accueil du back office.</summary>
/// <param name="TauxOccupation">Chambres occupées / chambres en service, entre 0 et 1.</param>
/// <param name="ChiffreAffairesDuMois">Paiements réussis du mois en cours.</param>
public record TableauDeBord(
    DateTime Date,
    int NombreChambres,
    int ChambresEnService,
    int ChambresOccupees,
    double TauxOccupation,
    int ReservationsEnAttente,
    int AlertesNonLues,
    decimal ChiffreAffairesDuMois,
    IReadOnlyList<Reservation> ArriveesDuJour,
    IReadOnlyList<Reservation> DepartsDuJour,
    IReadOnlyList<Reservation> SejoursEnCours,
    IReadOnlyList<OccupationJour> OccupationAVenir);

/// <summary>Occupation d'une nuit : nombre de chambres réservées (réservations non annulées) sur le nombre de chambres en service.</summary>
public record OccupationJour(DateTime Date, int ChambresOccupees, int ChambresEnService)
{
    public double Taux => ChambresEnService == 0 ? 0 : Math.Min(1, (double)ChambresOccupees / ChambresEnService);
}
