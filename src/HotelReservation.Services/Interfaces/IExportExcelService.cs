using HotelReservation.Services.Models;

namespace HotelReservation.Services.Interfaces;

/// <summary>Exports Excel (.xlsx) du back office, générés avec ClosedXML.</summary>
public interface IExportExcelService
{
    /// <summary>Réservations correspondant au filtre (mêmes critères que la recherche du back office).</summary>
    Task<byte[]> ExporterReservationsAsync(FiltreReservations filtre);

    Task<byte[]> ExporterClientsAsync();

    /// <summary>Paiements, éventuellement limités à une période (dates de paiement incluses).</summary>
    Task<byte[]> ExporterPaiementsAsync(DateTime? du = null, DateTime? au = null);
}
