using System.ComponentModel.DataAnnotations;
using HotelReservation.Data.Enums;

namespace HotelReservation.Data.Entities;

/// <summary>Membre du personnel (administrateur ou employé / réceptionniste) qui utilise le back office.</summary>
public class Utilisateur
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Prenom { get; set; } = string.Empty;

    [Required, MaxLength(256), EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(256)]
    public string MotDePasseHash { get; set; } = string.Empty;

    public RoleUtilisateur Role { get; set; } = RoleUtilisateur.Employe;

    /// <summary>Réservations créées ou suivies par cet employé.</summary>
    public ICollection<Reservation> ReservationsSuivies { get; set; } = new List<Reservation>();
}
