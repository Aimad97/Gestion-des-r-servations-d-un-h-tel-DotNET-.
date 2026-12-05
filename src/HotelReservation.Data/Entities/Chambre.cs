using System.ComponentModel.DataAnnotations;

namespace HotelReservation.Data.Entities;

public class Chambre
{
    public int Id { get; set; }

    [Required, MaxLength(10)]
    public string Numero { get; set; } = string.Empty;

    public int Etage { get; set; }

    public int TypeChambreId { get; set; }
    public TypeChambre TypeChambre { get; set; } = null!;

    /// <summary>Faux si la chambre est hors service (travaux, ménage...).</summary>
    public bool EstDisponible { get; set; } = true;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
