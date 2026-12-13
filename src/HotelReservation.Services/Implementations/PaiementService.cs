using System.Data;
using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace HotelReservation.Services.Implementations;

public class PaiementService(
    HotelDbContext db,
    IReservationService reservations,
    IAlerteService alertes,
    TimeProvider horloge) : IPaiementService
{
    public async Task<Paiement> EnregistrerPaiementAsync(
        int reservationId, decimal montant, ModePaiement mode, StatutPaiement statut = StatutPaiement.Paye)
    {
        if (montant <= 0)
            throw new RegleMetierException("Le montant du paiement doit être supérieur à zéro.");
        if (statut == StatutPaiement.Rembourse)
            throw new RegleMetierException("Un remboursement se fait en annulant la réservation.");
        if (decimal.Round(montant, 2) != montant)
            throw new RegleMetierException("Le montant ne peut pas avoir plus de deux décimales.");

        // La réservation est verrouillée : si le client clique deux fois sur « Payer », le second envoi attend le premier
        // puis constate qu'il ne reste rien à payer.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var reservation = await ChargerReservationVerrouilleeAsync(reservationId);
        if (reservation.Statut == StatutReservation.Annulee)
            throw new RegleMetierException("Impossible d'enregistrer un paiement sur une réservation annulée.");

        if (statut != StatutPaiement.Echoue)
        {
            // Les paiements en attente comptent aussi, pour ne jamais encaisser plus que le prix du séjour.
            var resteAPayer = PrixTotal(reservation) - reservation.Paiements
                .Where(p => p.Statut is StatutPaiement.Paye or StatutPaiement.EnAttente)
                .Sum(p => p.Montant);
            if (montant > resteAPayer)
                throw new RegleMetierException(
                    $"Le montant ({Formats.Prix(montant)}) dépasse le reste à payer ({Formats.Prix(Math.Max(resteAPayer, 0))}).");
            reservation.ExpireLe = null;
        }

        var paiement = new Paiement
        {
            ReservationId = reservation.Id,
            Montant = montant,
            ModePaiement = mode,
            Statut = statut,
            DatePaiement = horloge.GetUtcNow().UtcDateTime,
        };
        db.Paiements.Add(paiement);
        await db.SaveChangesAsync();

        await TraiterNouveauStatutAsync(paiement, reservation, transaction);
        return paiement;
    }

    public async Task<Paiement> ValiderPaiementAsync(int paiementId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var (paiement, reservation) = await ChargerPaiementEnAttenteAsync(paiementId);
        if (reservation.Statut == StatutReservation.Annulee)
            throw new RegleMetierException("La réservation est annulée : ce paiement ne peut plus être validé.");
        // Le séjour a pu être raccourci depuis l'annonce du virement.
        if (paiement.Montant > SoldeRestant(reservation))
            throw new RegleMetierException(
                $"Le montant ({Formats.Prix(paiement.Montant)}) dépasse le reste à payer ({Formats.Prix(SoldeRestant(reservation))}) : "
                + "marquez ce paiement comme échoué puis enregistrez le bon montant.");

        paiement.Statut = StatutPaiement.Paye;
        paiement.DatePaiement = horloge.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync();

        await TraiterNouveauStatutAsync(paiement, reservation, transaction);
        return paiement;
    }

    public async Task<Paiement> MarquerPaiementEchoueAsync(int paiementId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var (paiement, reservation) = await ChargerPaiementEnAttenteAsync(paiementId);

        paiement.Statut = StatutPaiement.Echoue;
        await db.SaveChangesAsync();

        await TraiterNouveauStatutAsync(paiement, reservation, transaction);
        return paiement;
    }

    public async Task<bool> VerifierPaiementAsync(int reservationId)
        => await CalculerSoldeRestantAsync(reservationId) == 0;

    public async Task<decimal> CalculerSoldeRestantAsync(int reservationId)
        => SoldeRestant(await ChargerReservationAsync(reservationId));

    public Task<List<Paiement>> ListerPaiementsAsync(int? reservationId = null)
    {
        var requete = db.Paiements.AsNoTracking()
            .Include(p => p.Reservation).ThenInclude(r => r.Client)
            .AsQueryable();
        if (reservationId is not null)
            requete = requete.Where(p => p.ReservationId == reservationId);
        return requete.OrderByDescending(p => p.DatePaiement).ThenByDescending(p => p.Id).ToListAsync();
    }

    /// <summary>
    /// Alerte le personnel, valide la transaction, puis confirme la réservation si elle est entièrement payée.
    /// La confirmation envoie un e-mail : elle se fait après, pour ne pas garder la réservation verrouillée.
    /// </summary>
    private async Task TraiterNouveauStatutAsync(Paiement paiement, Reservation reservation, IDbContextTransaction transaction)
    {
        switch (paiement.Statut)
        {
            case StatutPaiement.Echoue:
                await alertes.CreerAlerteAsync(
                    TypesAlerte.PaiementEchoue,
                    $"Échec du paiement de {Formats.Prix(paiement.Montant)} ({Libelles.De(paiement.ModePaiement)}) pour la réservation n°{reservation.Id}.");
                break;

            case StatutPaiement.Paye:
                await alertes.CreerAlerteAsync(
                    TypesAlerte.PaiementRecu,
                    $"Paiement de {Formats.Prix(paiement.Montant)} ({Libelles.De(paiement.ModePaiement)}) reçu pour la réservation n°{reservation.Id}.");
                break;
        }
        await transaction.CommitAsync();
        await transaction.DisposeAsync();

        if (paiement.Statut == StatutPaiement.Paye && reservation.Statut == StatutReservation.EnAttente && SoldeRestant(reservation) == 0)
            await reservations.ConfirmerReservationAsync(reservation.Id);
    }

    private static decimal PrixTotal(Reservation reservation)
        => CalculSejour.CalculerPrixTotal(reservation);

    private static decimal SoldeRestant(Reservation reservation)
    {
        var paye = reservation.Paiements.Where(p => p.Statut == StatutPaiement.Paye).Sum(p => p.Montant);
        return Math.Max(PrixTotal(reservation) - paye, 0);
    }

    private async Task<Reservation> ChargerReservationAsync(int reservationId)
        => await db.Reservations
            .Include(r => r.Chambre).ThenInclude(c => c.TypeChambre)
            .Include(r => r.Paiements)
            .FirstOrDefaultAsync(r => r.Id == reservationId)
            ?? throw new EntiteIntrouvableException("Réservation", reservationId);

    private async Task<Reservation> ChargerReservationVerrouilleeAsync(int reservationId)
    {
        await RequetesReservation.VerrouillerReservationAsync(db, reservationId);
        await RequetesReservation.RafraichirAsync(db, reservationId);
        return await ChargerReservationAsync(reservationId);
    }

    /// <summary>Verrouille la réservation du paiement, puis vérifie que celui-ci est toujours en attente.</summary>
    private async Task<(Paiement Paiement, Reservation Reservation)> ChargerPaiementEnAttenteAsync(int paiementId)
    {
        var reservationId = await db.Paiements.Where(p => p.Id == paiementId).Select(p => (int?)p.ReservationId).FirstOrDefaultAsync()
            ?? throw new EntiteIntrouvableException("Paiement", paiementId);
        var reservation = await ChargerReservationVerrouilleeAsync(reservationId);
        var paiement = reservation.Paiements.First(p => p.Id == paiementId);
        if (paiement.Statut != StatutPaiement.EnAttente)
            throw new RegleMetierException("Seul un paiement en attente peut changer de statut.");
        return (paiement, reservation);
    }
}
