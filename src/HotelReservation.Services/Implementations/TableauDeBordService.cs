using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Services.Implementations;

public class TableauDeBordService(HotelDbContext db, TimeProvider horloge) : ITableauDeBordService
{
    public async Task<TableauDeBord> ObtenirTableauDeBordAsync(int joursAVenir = 14)
    {
        joursAVenir = Math.Clamp(joursAVenir, 1, 90);
        var aujourdhui = horloge.GetLocalNow().Date;
        var finPeriode = aujourdhui.AddDays(joursAVenir);

        await RequetesReservation.AnnulerExpireesAsync(db, horloge.GetUtcNow().UtcDateTime);
        var nombreChambres = await db.Chambres.CountAsync();
        var chambresEnService = await db.Chambres.CountAsync(c => c.EstDisponible);

        // Réservations actives (en attente ou confirmées) qui touchent la période affichée.
        var reservationsActives = await db.Reservations.AsNoTracking()
            .Include(r => r.Client)
            .Include(r => r.Chambre).ThenInclude(c => c.TypeChambre)
            .Where(r => (r.Statut == StatutReservation.EnAttente || r.Statut == StatutReservation.Confirmee)
                        && r.DateDebut < finPeriode && r.DateFin >= aujourdhui)
            .OrderBy(r => r.Chambre.Numero)
            .ToListAsync();

        // Une chambre est occupée la nuit N si un séjour actif couvre [N, N+1[.
        static bool OccupeLaNuit(Reservation r, DateTime nuit) => r.DateDebut <= nuit && nuit < r.DateFin;

        var occupation = Enumerable.Range(0, joursAVenir)
            .Select(i => aujourdhui.AddDays(i))
            .Select(nuit => new OccupationJour(
                nuit,
                reservationsActives.Where(r => OccupeLaNuit(r, nuit)).Select(r => r.ChambreId).Distinct().Count(),
                chambresEnService))
            .ToList();

        var confirmees = reservationsActives.Where(r => r.Statut == StatutReservation.Confirmee).ToList();
        var sejoursEnCours = confirmees.Where(r => OccupeLaNuit(r, aujourdhui)).ToList();

        var debutMois = new DateTime(aujourdhui.Year, aujourdhui.Month, 1);
        var debutMoisUtc = TimeZoneInfo.ConvertTimeToUtc(debutMois, horloge.LocalTimeZone);
        var debutMoisSuivantUtc = TimeZoneInfo.ConvertTimeToUtc(debutMois.AddMonths(1), horloge.LocalTimeZone);
        // SUM sur des decimal : calculé en mémoire, car SQLite (tests) ne sait pas additionner des decimal.
        var montantsDuMois = await db.Paiements
            .Where(p => p.Statut == StatutPaiement.Paye && p.DatePaiement >= debutMoisUtc && p.DatePaiement < debutMoisSuivantUtc)
            .Select(p => p.Montant)
            .ToListAsync();

        return new TableauDeBord(
            Date: aujourdhui,
            NombreChambres: nombreChambres,
            ChambresEnService: chambresEnService,
            ChambresOccupees: occupation[0].ChambresOccupees,
            TauxOccupation: occupation[0].Taux,
            ReservationsEnAttente: await db.Reservations.CountAsync(r => r.Statut == StatutReservation.EnAttente),
            AlertesNonLues: await db.Alertes.CountAsync(a => !a.EstLue),
            ChiffreAffairesDuMois: montantsDuMois.Sum(),
            ArriveesDuJour: reservationsActives.Where(r => r.DateDebut == aujourdhui).ToList(),
            DepartsDuJour: confirmees.Where(r => r.DateFin == aujourdhui).ToList(),
            SejoursEnCours: sejoursEnCours,
            OccupationAVenir: occupation);
    }
}
