using System.ComponentModel.DataAnnotations;

namespace HotelReservation.Data.Entities;

/// <summary>Client qui réserve en ligne depuis le site web.</summary>
public class Client
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Prenom { get; set; } = string.Empty;

    [Required, MaxLength(256), EmailAddress]
    public string Email { get; set; } = string.Empty;

    [MaxLength(20), Phone]
    public string? Telephone { get; set; }

    [Required, MaxLength(256)]
    public string MotDePasseHash { get; set; } = string.Empty;

    public DateTime DateInscription { get; set; } = DateTime.UtcNow;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
