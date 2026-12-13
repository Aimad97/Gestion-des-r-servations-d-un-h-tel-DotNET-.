using System.Linq.Expressions;
using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Services.Implementations;

internal static class RequetesReservation
{
    /// <summary>
    /// Réservations actives (en attente ou confirmées) qui occupent une partie de la période [début, fin[.
    /// Un séjour terminé n'occupe plus la chambre : après un départ anticipé, les nuits restantes sont libres.
    /// Deux séjours se chevauchent si chacun commence avant la fin de l'autre :
    /// un client peut donc arriver le jour où le précédent part.
    /// </summary>
    public static Expression<Func<Reservation, bool>> Chevauche(DateTime dateDebut, DateTime dateFin)
        => r => (r.Statut == StatutReservation.EnAttente || r.Statut == StatutReservation.Confirmee)
                && r.DateDebut < dateFin
                && dateDebut < r.DateFin;

    // Verrous : un UPDATE qui ne change rien bloque la ligne jusqu'à la fin de la transaction (MySQL et SQLite).
    // Deux opérations sur la même ligne passent donc l'une après l'autre, sans interblocage ni double enregistrement.
    // Ordre à respecter quand il en faut plusieurs : réservation ou client d'abord, chambre ensuite.

    public static Task VerrouillerReservationAsync(HotelDbContext db, int reservationId)
        => db.Reservations.Where(r => r.Id == reservationId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.DateCreation, r => r.DateCreation));

    public static Task VerrouillerChambreAsync(HotelDbContext db, int chambreId)
        => db.Chambres.Where(c => c.Id == chambreId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Etage, c => c.Etage));

    public static Task VerrouillerClientAsync(HotelDbContext db, int clientId)
        => db.Clients.Where(c => c.Id == clientId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.DateInscription, c => c.DateInscription));

    /// <summary>Relit en base la réservation et ses paiements déjà chargés dans ce contexte.</summary>
    public static async Task RafraichirAsync(HotelDbContext db, int reservationId)
    {
        foreach (var paiement in db.Paiements.Local.Where(p => p.ReservationId == reservationId).ToList())
            await db.Entry(paiement).ReloadAsync();
        if (db.Reservations.Local.FirstOrDefault(r => r.Id == reservationId) is { } reservation)
            await db.Entry(reservation).ReloadAsync();
    }

    /// <summary>
    /// Annule les réservations en ligne abandonnées avant le règlement, pour libérer leurs chambres.
    /// La recherche se fait sans verrou, puis seules les lignes trouvées sont modifiées.
    /// </summary>
    public static async Task AnnulerExpireesAsync(HotelDbContext db, DateTime maintenantUtc)
    {
        var expirees = await db.Reservations
            .Where(r => r.Statut == StatutReservation.EnAttente && r.ExpireLe != null && r.ExpireLe <= maintenantUtc)
            .Select(r => r.Id)
            .ToListAsync();
        foreach (var id in expirees)
            await db.Reservations
                .Where(r => r.Id == id && r.Statut == StatutReservation.EnAttente && r.ExpireLe != null && r.ExpireLe <= maintenantUtc)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Statut, StatutReservation.Annulee));
    }
}
