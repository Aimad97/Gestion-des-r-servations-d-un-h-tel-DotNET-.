using System.ComponentModel.DataAnnotations;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;

namespace HotelReservation.BackOffice.Models;

public class PaiementsIndexViewModel
{
    public StatutPaiement? Statut { get; set; }

    [DataType(DataType.Date)]
    public DateTime? Du { get; set; }

    [DataType(DataType.Date)]
    public DateTime? Au { get; set; }

    public List<Paiement> Paiements { get; set; } = [];
    public decimal TotalEncaisse { get; set; }
}

public class AlertesIndexViewModel
{
    public bool NonLuesSeulement { get; set; }
    public List<Alerte> Alertes { get; set; } = [];
    public int NombreNonLues { get; set; }
}
