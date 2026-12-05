using System.ComponentModel.DataAnnotations;

namespace HotelReservation.Data.Entities;

/// <summary>Notification affichée dans le back office (nouvelle réservation, paiement échoué...).</summary>
public class Alerte
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string Type { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string Message { get; set; } = string.Empty;

    public DateTime Date { get; set; } = DateTime.UtcNow;
    public bool EstLue { get; set; }
}
