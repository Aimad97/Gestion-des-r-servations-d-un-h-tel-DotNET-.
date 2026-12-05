using System.ComponentModel.DataAnnotations;
using HotelReservation.Data.Enums;

namespace HotelReservation.Data.Entities;

public class Reservation
{
    public int Id { get; set; }

    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;

    public int ChambreId { get; set; }
    public Chambre Chambre { get; set; } = null!;

    /// <summary>Employé qui a créé ou suit la réservation (nul pour une réservation faite en ligne).</summary>
    public int? EmployeId { get; set; }
    public Utilisateur? Employe { get; set; }

    public DateTime DateDebut { get; set; }
    public DateTime DateFin { get; set; }
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;

    public StatutReservation Statut { get; set; } = StatutReservation.EnAttente;

    [MaxLength(500)]
    public string? QrCodeData { get; set; }

    public ICollection<Paiement> Paiements { get; set; } = new List<Paiement>();
}
