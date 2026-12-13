using HotelReservation.Data.Entities;

namespace HotelReservation.Services.Interfaces;

/// <summary>Alertes affichées dans le back office.</summary>
public interface IAlerteService
{
    Task<Alerte> CreerAlerteAsync(string type, string message);
    Task MarquerCommeLueAsync(int alerteId);
    Task MarquerToutesCommeLuesAsync();

    /// <summary>Alertes les plus récentes d'abord.</summary>
    Task<List<Alerte>> ConsulterAlertesAsync(bool nonLuesSeulement = false, int nombreMax = 100);

    Task<int> CompterNonLuesAsync();
}
