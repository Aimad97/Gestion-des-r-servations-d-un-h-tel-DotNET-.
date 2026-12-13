using System.ComponentModel.DataAnnotations;
using HotelReservation.Data.Entities;
using HotelReservation.Services.Models;

namespace HotelReservation.WebClient.Models;

/// <summary>Formulaire de recherche (accueil et page « Disponibilités ») et ses résultats.</summary>
public class RechercheViewModel
{
    [Required(ErrorMessage = "Choisissez la date d'arrivée.")]
    [DataType(DataType.Date)]
    [Display(Name = "Arrivée")]
    public DateTime? Arrivee { get; set; }

    [Required(ErrorMessage = "Choisissez la date de départ.")]
    [DataType(DataType.Date)]
    [Display(Name = "Départ")]
    public DateTime? Depart { get; set; }

    [Range(1, 20, ErrorMessage = "Entre 1 et 20 personnes.")]
    [Display(Name = "Voyageurs")]
    public int Personnes { get; set; } = 2;

    [Display(Name = "Type de chambre")]
    public int? TypeChambreId { get; set; }

    [Range(0, 100000, ErrorMessage = "Le prix maximum doit être positif.")]
    [Display(Name = "Prix max. par nuit (DH)")]
    public decimal? PrixMax { get; set; }

    [Display(Name = "Trier par")]
    public TriChambres Tri { get; set; } = TriChambres.PrixCroissant;

    /// <summary>Faux tant que le visiteur n'a pas lancé de recherche.</summary>
    public bool RechercheEffectuee { get; set; }

    public int NombreNuits { get; set; }

    public List<OffreChambre> Offres { get; set; } = [];

    public List<TypeChambre> Types { get; set; } = [];
}

/// <summary>Un type de chambre libre sur la période, avec le nombre de chambres restantes et le prix du séjour.</summary>
public record OffreChambre(TypeChambre Type, int ChambresLibres, int NombreNuits, decimal PrixTotal);

/// <summary>Page d'accueil : formulaire de recherche et aperçu des chambres.</summary>
public class AccueilViewModel
{
    public RechercheViewModel Recherche { get; set; } = new();
    public List<TypeChambre> Types { get; set; } = [];
}
