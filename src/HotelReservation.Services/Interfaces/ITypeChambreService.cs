using HotelReservation.Data.Entities;

namespace HotelReservation.Services.Interfaces;

public interface ITypeChambreService
{
    Task<TypeChambre> AjouterTypeAsync(TypeChambre type);
    Task<TypeChambre> ModifierTypeAsync(TypeChambre type);
    Task SupprimerTypeAsync(int typeChambreId);
    Task<List<TypeChambre>> ConsulterTypesAsync();
    Task<TypeChambre?> ObtenirTypeAsync(int typeChambreId);
}
