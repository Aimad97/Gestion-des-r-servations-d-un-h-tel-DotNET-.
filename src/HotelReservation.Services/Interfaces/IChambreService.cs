using HotelReservation.Data.Entities;
using HotelReservation.Services.Models;

namespace HotelReservation.Services.Interfaces;

public interface IChambreService
{
    Task<Chambre> AjouterChambreAsync(Chambre chambre);
    Task<Chambre> ModifierChambreAsync(Chambre chambre);
    Task SupprimerChambreAsync(int chambreId);

    /// <summary>Met une chambre en service ou hors service (travaux, ménage...).</summary>
    Task ModifierDisponibiliteAsync(int chambreId, bool estDisponible);

    /// <summary>Nombre de séjours en cours ou à venir (en attente ou confirmés) dans cette chambre.</summary>
    Task<int> CompterSejoursPrevusAsync(int chambreId);

    /// <summary>Chambre avec son type.</summary>
    Task<Chambre?> ConsulterDetailsAsync(int chambreId);

    Task<List<Chambre>> ListerChambresAsync(int? typeChambreId = null);

    /// <summary>Vrai si la chambre est en service et libre sur toute la période.</summary>
    Task<bool> VerifierDisponibiliteAsync(int chambreId, DateTime dateDebut, DateTime dateFin);

    /// <summary>Chambres libres sur la période, filtrées et triées selon les critères.</summary>
    Task<List<ChambreDisponible>> RechercherChambresDisponiblesAsync(CritereRechercheChambres critere);
}
