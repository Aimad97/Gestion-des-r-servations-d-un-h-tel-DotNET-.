namespace HotelReservation.Services.Models;

/// <summary>Valeurs possibles de <see cref="HotelReservation.Data.Entities.Alerte.Type"/>.</summary>
public static class TypesAlerte
{
    public const string NouvelleReservation = "NouvelleReservation";
    public const string ReservationAnnulee = "ReservationAnnulee";
    public const string Remboursement = "Remboursement";
    public const string PaiementRecu = "PaiementRecu";
    public const string PaiementEchoue = "PaiementEchoue";
    public const string EchecEmail = "EchecEmail";
    public const string ArriveeClient = "ArriveeClient";
    public const string DepartClient = "DepartClient";
}
