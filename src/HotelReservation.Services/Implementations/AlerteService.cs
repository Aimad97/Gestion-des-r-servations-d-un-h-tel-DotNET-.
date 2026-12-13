using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Services.Implementations;

public class AlerteService(HotelDbContext db, TimeProvider horloge) : IAlerteService
{
    private const int LongueurMaxMessage = 500;

    public async Task<Alerte> CreerAlerteAsync(string type, string message)
    {
        var alerte = new Alerte
        {
            Type = ValidationCompte.Obligatoire(type, "Type", 50),
            Message = message.Length > LongueurMaxMessage ? message[..(LongueurMaxMessage - 1)] + "…" : message,
            Date = horloge.GetUtcNow().UtcDateTime,
            EstLue = false,
        };
        db.Alertes.Add(alerte);
        await db.SaveChangesAsync();
        return alerte;
    }

    public async Task MarquerCommeLueAsync(int alerteId)
    {
        var alerte = await db.Alertes.FindAsync(alerteId)
            ?? throw new EntiteIntrouvableException("Alerte", alerteId);
        alerte.EstLue = true;
        await db.SaveChangesAsync();
    }

    public Task MarquerToutesCommeLuesAsync()
        => db.Alertes.Where(a => !a.EstLue).ExecuteUpdateAsync(s => s.SetProperty(a => a.EstLue, true));

    public Task<List<Alerte>> ConsulterAlertesAsync(bool nonLuesSeulement = false, int nombreMax = 100)
    {
        var requete = db.Alertes.AsNoTracking();
        if (nonLuesSeulement)
            requete = requete.Where(a => !a.EstLue);
        return requete.OrderByDescending(a => a.Date).ThenByDescending(a => a.Id).Take(nombreMax).ToListAsync();
    }

    public Task<int> CompterNonLuesAsync() => db.Alertes.CountAsync(a => !a.EstLue);
}
