using System.ComponentModel.DataAnnotations;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HotelReservation.BackOffice.Models;

public class ReservationsIndexViewModel
{
    [Display(Name = "Rechercher")]
    public string? Recherche { get; set; }

    public StatutReservation? Statut { get; set; }

    [DataType(DataType.Date)]
    public DateTime? Du { get; set; }

    [DataType(DataType.Date)]
    public DateTime? Au { get; set; }

    public List<LigneReservation> Reservations { get; set; } = [];

    public FiltreReservations VersFiltre() => new(Recherche, Statut, Du, Au);
}

public record LigneReservation(Reservation Reservation, decimal PrixTotal, decimal Paye)
{
    public decimal Reste => Reservation.Statut == StatutReservation.Annulee ? 0 : Math.Max(PrixTotal - Paye, 0);
}

/// <summary>Création d'une réservation au guichet : choix du client et des dates, puis d'une chambre libre.</summary>
public class NouvelleReservationViewModel
{
    [Required(ErrorMessage = "Choisissez un client.")]
    [Display(Name = "Client")]
    public int? ClientId { get; set; }

    [Required(ErrorMessage = "Indiquez la date d'arrivée.")]
    [DataType(DataType.Date)]
    [Display(Name = "Arrivée")]
    public DateTime? DateDebut { get; set; }

    [Required(ErrorMessage = "Indiquez la date de départ.")]
    [DataType(DataType.Date)]
    [Display(Name = "Départ")]
    public DateTime? DateFin { get; set; }

    [Range(1, 20, ErrorMessage = "Entre 1 et 20 personnes.")]
    [Display(Name = "Personnes")]
    public int? NombrePersonnes { get; set; }

    [Display(Name = "Type de chambre")]
    public int? TypeChambreId { get; set; }

    [Display(Name = "Tri")]
    public TriChambres Tri { get; set; } = TriChambres.PrixCroissant;

    /// <summary>Chambre choisie dans la liste des chambres libres (étape 2).</summary>
    public int? ChambreId { get; set; }

    /// <summary>Vrai quand le formulaire a été soumis pour rechercher les chambres libres.</summary>
    public bool Rechercher { get; set; }

    public IEnumerable<SelectListItem> Clients { get; set; } = [];
    public IEnumerable<SelectListItem> Types { get; set; } = [];
    public List<ChambreDisponible>? ChambresLibres { get; set; }
}

public class ModifierReservationViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Indiquez la date d'arrivée.")]
    [DataType(DataType.Date)]
    [Display(Name = "Arrivée")]
    public DateTime? DateDebut { get; set; }

    [Required(ErrorMessage = "Indiquez la date de départ.")]
    [DataType(DataType.Date)]
    [Display(Name = "Départ")]
    public DateTime? DateFin { get; set; }

    [Required(ErrorMessage = "Choisissez une chambre.")]
    [Display(Name = "Chambre")]
    public int? ChambreId { get; set; }

    public Reservation? Reservation { get; set; }
    public IEnumerable<SelectListItem> Chambres { get; set; } = [];
}

public class NouveauPaiementViewModel
{
    public int ReservationId { get; set; }

    [Required(ErrorMessage = "Indiquez le montant.")]
    [Range(0.01, 1000000, ErrorMessage = "Le montant doit être supérieur à zéro.")]
    [Display(Name = "Montant (DH)")]
    public decimal? Montant { get; set; }

    [Display(Name = "Mode de paiement")]
    public ModePaiement Mode { get; set; } = ModePaiement.CarteBancaire;

    /// <summary>Faux : paiement à valider plus tard (virement non encore reçu).</summary>
    [Display(Name = "Paiement reçu")]
    public bool Recu { get; set; } = true;
}

public class ReservationDetailsViewModel
{
    public required Reservation Reservation { get; init; }
    public decimal PrixTotal { get; init; }
    public decimal Paye { get; init; }
    public decimal Reste { get; init; }
    public int NombreNuits { get; init; }
    public DateTime Aujourdhui { get; init; }
    public NouveauPaiementViewModel NouveauPaiement { get; init; } = new();

    public bool PeutEtreModifiee => Reservation.Statut is StatutReservation.EnAttente or StatutReservation.Confirmee;
    public bool PeutEtreConfirmee => Reservation.Statut == StatutReservation.EnAttente;
    public bool PeutEtreAnnulee => Reservation.Statut is StatutReservation.EnAttente or StatutReservation.Confirmee
                                   && Reservation.DateArrivee is null;
    public bool PeutEnregistrerArrivee => Reservation.Statut == StatutReservation.Confirmee && Reservation.DateArrivee is null
                                          && Reservation.DateDebut <= Aujourdhui && Aujourdhui < Reservation.DateFin;
    public bool PeutEnregistrerDepart => Reservation.Statut == StatutReservation.Confirmee && Reservation.DateDebut <= Aujourdhui;
    public bool PeutRecevoirPaiement => Reservation.Statut != StatutReservation.Annulee && Reste > 0;
}

/// <summary>Page « Réception » : retrouver une réservation avec le QR code ou le numéro.</summary>
public class ReceptionViewModel
{
    [Display(Name = "QR code ou numéro de réservation")]
    public string? Code { get; set; }

    public bool Recherche { get; set; }
    public TableauDeBord? TableauDeBord { get; set; }
}
