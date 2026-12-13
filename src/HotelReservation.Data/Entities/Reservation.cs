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

    /// <summary>Prix par nuit au moment de la réservation : un changement de tarif ne modifie pas les réservations existantes.</summary>
    public decimal PrixParNuit { get; set; }

    /// <summary>Arrivée effective du client (check-in), en UTC. Nul tant que le client n'est pas arrivé.</summary>
    public DateTime? DateArrivee { get; set; }

    /// <summary>
    /// Réservation en ligne sans règlement choisi : elle est annulée après cette date (UTC) pour libérer la chambre.
    /// Nul si elle n'expire pas (guichet, règlement à l'arrivée, paiement enregistré).
    /// </summary>
    public DateTime? ExpireLe { get; set; }

    [MaxLength(500)]
    public string? QrCodeData { get; set; }

    public ICollection<Paiement> Paiements { get; set; } = new List<Paiement>();
}
