using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Services.Implementations;

public class ChambreService(HotelDbContext db, TimeProvider horloge) : IChambreService
{
    public async Task<Chambre> AjouterChambreAsync(Chambre chambre)
    {
        await ValiderAsync(chambre);
        db.Chambres.Add(chambre);
        await db.SaveChangesAsync();
        return chambre;
    }

    public async Task<Chambre> ModifierChambreAsync(Chambre chambre)
    {
        var existante = await db.Chambres.FindAsync(chambre.Id)
            ?? throw new EntiteIntrouvableException("Chambre", chambre.Id);

        await ValiderAsync(chambre);

        existante.Numero = chambre.Numero;
        existante.Etage = chambre.Etage;
        existante.TypeChambreId = chambre.TypeChambreId;
        existante.EstDisponible = chambre.EstDisponible;
        await db.SaveChangesAsync();
        return existante;
    }

    public async Task SupprimerChambreAsync(int chambreId)
    {
        var chambre = await db.Chambres.FindAsync(chambreId)
            ?? throw new EntiteIntrouvableException("Chambre", chambreId);
        if (await db.Reservations.AnyAsync(r => r.ChambreId == chambreId))
            throw new RegleMetierException(
                $"La chambre {chambre.Numero} a des réservations : mettez-la hors service au lieu de la supprimer.");

        db.Chambres.Remove(chambre);
        await db.SaveChangesAsync();
    }

    public async Task ModifierDisponibiliteAsync(int chambreId, bool estDisponible)
    {
        var chambre = await db.Chambres.FindAsync(chambreId)
            ?? throw new EntiteIntrouvableException("Chambre", chambreId);
        chambre.EstDisponible = estDisponible;
        await db.SaveChangesAsync();
    }

    public async Task<int> CompterSejoursPrevusAsync(int chambreId)
    {
        await RequetesReservation.AnnulerExpireesAsync(db, horloge.GetUtcNow().UtcDateTime);
        var aujourdhui = horloge.GetLocalNow().Date;
        return await db.Reservations.Where(r => r.ChambreId == chambreId)
            .CountAsync(RequetesReservation.Chevauche(aujourdhui, DateTime.MaxValue.Date));
    }

    public Task<Chambre?> ConsulterDetailsAsync(int chambreId)
        => db.Chambres.AsNoTracking().Include(c => c.TypeChambre).FirstOrDefaultAsync(c => c.Id == chambreId);

    public Task<List<Chambre>> ListerChambresAsync(int? typeChambreId = null)
    {
        var requete = db.Chambres.AsNoTracking().Include(c => c.TypeChambre).AsQueryable();
        if (typeChambreId is not null)
            requete = requete.Where(c => c.TypeChambreId == typeChambreId);
        return requete.OrderBy(c => c.Numero).ToListAsync();
    }

    public async Task<bool> VerifierDisponibiliteAsync(int chambreId, DateTime dateDebut, DateTime dateFin)
    {
        await RequetesReservation.AnnulerExpireesAsync(db, horloge.GetUtcNow().UtcDateTime);
        var chambre = await db.Chambres.AsNoTracking().FirstOrDefaultAsync(c => c.Id == chambreId)
            ?? throw new EntiteIntrouvableException("Chambre", chambreId);
        if (!chambre.EstDisponible)
            return false;

        return !await db.Reservations
            .Where(r => r.ChambreId == chambreId)
            .AnyAsync(RequetesReservation.Chevauche(dateDebut.Date, dateFin.Date));
    }

    public async Task<List<ChambreDisponible>> RechercherChambresDisponiblesAsync(CritereRechercheChambres critere)
    {
        var (debut, fin) = CalculSejour.ValiderPeriode(critere.DateDebut, critere.DateFin, horloge.GetLocalNow().Date);
        if (critere.NombrePersonnes is < 1)
            throw new RegleMetierException("Le nombre de personnes doit être d'au moins 1.");

        await RequetesReservation.AnnulerExpireesAsync(db, horloge.GetUtcNow().UtcDateTime);
        var chambresOccupees = db.Reservations
            .Where(RequetesReservation.Chevauche(debut, fin))
            .Select(r => r.ChambreId);

        var requete = db.Chambres.AsNoTracking()
            .Include(c => c.TypeChambre)
            .Where(c => c.EstDisponible && !chambresOccupees.Contains(c.Id));

        if (critere.TypeChambreId is not null)
            requete = requete.Where(c => c.TypeChambreId == critere.TypeChambreId);
        if (critere.NombrePersonnes is not null)
            requete = requete.Where(c => c.TypeChambre.Capacite >= critere.NombrePersonnes);

        var chambres = await requete.ToListAsync();

        // Le filtre de prix et le tri se font en mémoire : la liste est courte et le calcul reste identique quelle que soit la base.
        if (critere.PrixMaxParNuit is decimal prixMax)
            chambres = chambres.Where(c => c.TypeChambre.PrixParNuit <= prixMax).ToList();

        var nuits = CalculSejour.NombreNuits(debut, fin);
        var resultats = chambres.Select(c => new ChambreDisponible(c, nuits, CalculSejour.CalculerPrixTotal(c.TypeChambre.PrixParNuit, debut, fin)));

        return (critere.Tri switch
        {
            TriChambres.PrixDecroissant => resultats.OrderByDescending(r => r.Chambre.TypeChambre.PrixParNuit),
            TriChambres.CapaciteCroissante => resultats.OrderBy(r => r.Chambre.TypeChambre.Capacite),
            TriChambres.CapaciteDecroissante => resultats.OrderByDescending(r => r.Chambre.TypeChambre.Capacite),
            TriChambres.Numero => resultats.OrderBy(r => r.Chambre.Numero),
            _ => resultats.OrderBy(r => r.Chambre.TypeChambre.PrixParNuit),
        }).ThenBy(r => r.Chambre.Numero).ToList();
    }

    private async Task ValiderAsync(Chambre chambre)
    {
        chambre.Numero = ValidationCompte.Obligatoire(chambre.Numero, "Numéro", 10);
        if (!await db.TypesChambre.AnyAsync(t => t.Id == chambre.TypeChambreId))
            throw new EntiteIntrouvableException("Type de chambre", chambre.TypeChambreId);
        if (await db.Chambres.AnyAsync(c => c.Numero == chambre.Numero && c.Id != chambre.Id))
            throw new RegleMetierException($"La chambre numéro {chambre.Numero} existe déjà.");
    }
}
