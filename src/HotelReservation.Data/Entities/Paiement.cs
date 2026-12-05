using HotelReservation.Data.Enums;

namespace HotelReservation.Data.Entities;

public class Paiement
{
    public int Id { get; set; }

    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;

    public decimal Montant { get; set; }
    public DateTime DatePaiement { get; set; } = DateTime.UtcNow;
    public ModePaiement ModePaiement { get; set; }
    public StatutPaiement Statut { get; set; } = StatutPaiement.EnAttente;
}
