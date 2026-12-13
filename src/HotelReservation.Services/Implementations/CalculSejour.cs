using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Exceptions;

namespace HotelReservation.Services.Implementations;

/// <summary>Règles de calcul d'un séjour : nombre de nuits, prix total et validité des dates.</summary>
public static class CalculSejour
{
    /// <summary>Durée maximale d'un séjour.</summary>
    public const int NuitsMax = 90;

    /// <summary>On ne réserve pas plus de 2 ans à l'avance.</summary>
    public const int AnneesMaxALAvance = 2;

    /// <summary>Nombre de nuits entre l'arrivée et le départ (seule la date compte, pas l'heure).</summary>
    public static int NombreNuits(DateTime dateDebut, DateTime dateFin) => (dateFin.Date - dateDebut.Date).Days;

    /// <summary>Prix total = prix par nuit du type de chambre × nombre de nuits.</summary>
    public static decimal CalculerPrixTotal(decimal prixParNuit, DateTime dateDebut, DateTime dateFin)
        => prixParNuit * NombreNuits(dateDebut, dateFin);

    /// <summary>Prix total d'une réservation, avec le prix par nuit fixé quand elle a été créée.</summary>
    public static decimal CalculerPrixTotal(Reservation reservation)
        => CalculerPrixTotal(reservation.PrixParNuit, reservation.DateDebut, reservation.DateFin);

    /// <summary>Total des paiements remboursés (ou à rembourser) d'une réservation.</summary>
    public static decimal TotalRembourse(Reservation reservation)
        => reservation.Paiements.Where(p => p.Statut == StatutPaiement.Rembourse).Sum(p => p.Montant);

    /// <summary>
    /// Vérifie la période demandée et la ramène à des dates sans heure.
    /// Le départ doit être au moins un jour après l'arrivée, et l'arrivée ne peut pas être avant <paramref name="dateMin"/>.
    /// </summary>
    public static (DateTime DateDebut, DateTime DateFin) ValiderPeriode(DateTime dateDebut, DateTime dateFin, DateTime dateMin)
    {
        var debut = dateDebut.Date;
        var fin = dateFin.Date;

        if (fin <= debut)
            throw new RegleMetierException("La date de départ doit être postérieure à la date d'arrivée.");
        if (debut < dateMin.Date)
            throw new RegleMetierException("La date d'arrivée ne peut pas être dans le passé.");
        if (NombreNuits(debut, fin) > NuitsMax)
            throw new RegleMetierException($"Un séjour ne peut pas dépasser {NuitsMax} nuits.");
        if (debut > dateMin.Date.AddYears(AnneesMaxALAvance))
            throw new RegleMetierException($"Une réservation se fait au maximum {AnneesMaxALAvance} ans à l'avance.");

        return (debut, fin);
    }
}
