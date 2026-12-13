namespace HotelReservation.Services.Models;

public enum TriChambres
{
    PrixCroissant = 0,
    PrixDecroissant = 1,
    CapaciteCroissante = 2,
    CapaciteDecroissante = 3,
    Numero = 4,
}

/// <summary>Critères de recherche des chambres libres (« Rechercher » et « Filtrer / Trier les chambres »).</summary>
public record CritereRechercheChambres(
    DateTime DateDebut,
    DateTime DateFin,
    int? TypeChambreId = null,
    int? NombrePersonnes = null,
    decimal? PrixMaxParNuit = null,
    TriChambres Tri = TriChambres.PrixCroissant);

/// <summary>Une chambre libre sur la période demandée, avec le prix du séjour.</summary>
public record ChambreDisponible(
    HotelReservation.Data.Entities.Chambre Chambre,
    int NombreNuits,
    decimal PrixTotal);
