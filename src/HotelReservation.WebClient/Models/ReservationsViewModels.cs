using System.ComponentModel.DataAnnotations;
using HotelReservation.Data.Entities;

namespace HotelReservation.WebClient.Models;

/// <summary>Récapitulatif avant la création d'une réservation.</summary>
public class NouvelleReservationViewModel
{
    [Required]
    public int TypeChambreId { get; set; }

    [Required(ErrorMessage = "Choisissez la date d'arrivée.")]
    [DataType(DataType.Date)]
    public DateTime? Arrivee { get; set; }

    [Required(ErrorMessage = "Choisissez la date de départ.")]
    [DataType(DataType.Date)]
    public DateTime? Depart { get; set; }

    [Range(1, 20)]
    public int Personnes { get; set; } = 1;

    [Display(Name = "J'accepte les conditions de réservation et d'annulation.")]
    public bool AccepteConditions { get; set; }

    public TypeChambre? Type { get; set; }
    public int NombreNuits { get; set; }
    public decimal PrixTotal { get; set; }
    public int ChambresLibres { get; set; }
}

public enum ModeReglement
{
    /// <summary>Paiement par carte sur le site (simulé) : la réservation est confirmée tout de suite.</summary>
    CarteEnLigne = 0,

    /// <summary>Règlement à la réception : la réservation reste en attente jusqu'à sa confirmation par l'hôtel.</summary>
    SurPlace = 1,
}

public class PaiementViewModel
{
    public int ReservationId { get; set; }

    [Display(Name = "Mode de règlement")]
    public ModeReglement Mode { get; set; } = ModeReglement.CarteEnLigne;

    [StringLength(100)]
    [Display(Name = "Titulaire de la carte")]
    public string? Titulaire { get; set; }

    [Display(Name = "Numéro de carte")]
    public string? NumeroCarte { get; set; }

    [Display(Name = "Expiration (MM/AA)")]
    public string? Expiration { get; set; }

    [Display(Name = "Cryptogramme")]
    public string? Cryptogramme { get; set; }

    public Reservation? Reservation { get; set; }
    public decimal PrixTotal { get; set; }
    public decimal SoldeRestant { get; set; }
}

public class DetailsReservationViewModel
{
    public required Reservation Reservation { get; init; }
    public int NombreNuits { get; init; }
    public decimal PrixTotal { get; init; }
    public decimal SoldeRestant { get; init; }
    public bool PeutPayer { get; init; }
    public bool PeutAnnuler { get; init; }
    public bool PeutTelechargerBon { get; init; }
}
