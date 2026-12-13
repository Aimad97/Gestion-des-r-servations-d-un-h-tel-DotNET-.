using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Services.Implementations;

public class TypeChambreService(HotelDbContext db) : ITypeChambreService
{
    public async Task<TypeChambre> AjouterTypeAsync(TypeChambre type)
    {
        Valider(type);
        await VerifierNomUniqueAsync(type.Nom, idExclu: null);
        db.TypesChambre.Add(type);
        await db.SaveChangesAsync();
        return type;
    }

    public async Task<TypeChambre> ModifierTypeAsync(TypeChambre type)
    {
        var existant = await db.TypesChambre.FindAsync(type.Id)
            ?? throw new EntiteIntrouvableException("Type de chambre", type.Id);

        Valider(type);
        await VerifierNomUniqueAsync(type.Nom, type.Id);

        existant.Nom = type.Nom;
        existant.Description = type.Description;
        existant.PrixParNuit = type.PrixParNuit;
        existant.Capacite = type.Capacite;
        existant.ImageUrl = type.ImageUrl;
        await db.SaveChangesAsync();
        return existant;
    }

    public async Task SupprimerTypeAsync(int typeChambreId)
    {
        var type = await db.TypesChambre.FindAsync(typeChambreId)
            ?? throw new EntiteIntrouvableException("Type de chambre", typeChambreId);
        if (await db.Chambres.AnyAsync(c => c.TypeChambreId == typeChambreId))
            throw new RegleMetierException($"Le type « {type.Nom} » est utilisé par des chambres : supprimez ou changez d'abord ces chambres.");

        db.TypesChambre.Remove(type);
        await db.SaveChangesAsync();
    }

    public Task<List<TypeChambre>> ConsulterTypesAsync()
        => db.TypesChambre.AsNoTracking().OrderBy(t => t.Nom).ToListAsync();

    public Task<TypeChambre?> ObtenirTypeAsync(int typeChambreId)
        => db.TypesChambre.AsNoTracking().FirstOrDefaultAsync(t => t.Id == typeChambreId);

    private static void Valider(TypeChambre type)
    {
        type.Nom = ValidationCompte.Obligatoire(type.Nom, "Nom", 100);
        type.Description = ValidationCompte.Facultatif(type.Description, "Description", 1000);
        type.ImageUrl = ValidationCompte.Facultatif(type.ImageUrl, "Image", 500);
        if (type.PrixParNuit < 0)
            throw new RegleMetierException("Le prix par nuit ne peut pas être négatif.");
        if (decimal.Round(type.PrixParNuit, 2) != type.PrixParNuit)
            throw new RegleMetierException("Le prix par nuit ne peut pas avoir plus de deux décimales.");
        if (type.Capacite is < 1 or > 20)
            throw new RegleMetierException("La capacité doit être comprise entre 1 et 20 personnes.");
    }

    private async Task VerifierNomUniqueAsync(string nom, int? idExclu)
    {
        if (await db.TypesChambre.AnyAsync(t => t.Nom == nom && (idExclu == null || t.Id != idExclu)))
            throw new RegleMetierException($"Un type de chambre nommé « {nom} » existe déjà.");
    }
}
