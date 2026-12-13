using HotelReservation.Services.Models;

namespace HotelReservation.Services.Interfaces;

/// <summary>Statistiques de la page d'accueil du back office (occupation, arrivées et départs du jour...).</summary>
public interface ITableauDeBordService
{
    /// <param name="joursAVenir">Nombre de nuits, à partir d'aujourd'hui, pour la courbe d'occupation.</param>
    Task<TableauDeBord> ObtenirTableauDeBordAsync(int joursAVenir = 14);
}
