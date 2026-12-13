using System.ComponentModel.DataAnnotations;
using HotelReservation.Data.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HotelReservation.BackOffice.Models;

public class TypeChambreFormulaire
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100, ErrorMessage = "100 caractères maximum.")]
    public string Nom { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "1000 caractères maximum.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Le prix par nuit est obligatoire.")]
    [Range(0, 100000, ErrorMessage = "Le prix doit être compris entre 0 et 100 000.")]
    [Display(Name = "Prix par nuit (DH)")]
    public decimal? PrixParNuit { get; set; }

    [Required(ErrorMessage = "La capacité est obligatoire.")]
    [Range(1, 20, ErrorMessage = "La capacité doit être comprise entre 1 et 20 personnes.")]
    [Display(Name = "Capacité (personnes)")]
    public int? Capacite { get; set; }

    [StringLength(500, ErrorMessage = "500 caractères maximum.")]
    [Url(ErrorMessage = "Saisissez une adresse web valide (https://...).")]
    [Display(Name = "Image (URL)")]
    public string? ImageUrl { get; set; }

    public static TypeChambreFormulaire Depuis(TypeChambre type) => new()
    {
        Id = type.Id, Nom = type.Nom, Description = type.Description,
        PrixParNuit = type.PrixParNuit, Capacite = type.Capacite, ImageUrl = type.ImageUrl,
    };

    public TypeChambre VersEntite() => new()
    {
        Id = Id, Nom = Nom, Description = Description,
        PrixParNuit = PrixParNuit ?? 0, Capacite = Capacite ?? 0, ImageUrl = ImageUrl,
    };
}

/// <summary>Ligne de la liste des types : le type et son nombre de chambres.</summary>
public record TypeChambreLigne(TypeChambre Type, int NombreChambres);

public class ChambreFormulaire
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le numéro est obligatoire.")]
    [StringLength(10, ErrorMessage = "10 caractères maximum.")]
    [Display(Name = "Numéro")]
    public string Numero { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'étage est obligatoire.")]
    [Range(-5, 200, ErrorMessage = "Étage invalide.")]
    [Display(Name = "Étage")]
    public int? Etage { get; set; }

    [Required(ErrorMessage = "Choisissez un type de chambre.")]
    [Display(Name = "Type de chambre")]
    public int? TypeChambreId { get; set; }

    [Display(Name = "En service")]
    public bool EstDisponible { get; set; } = true;

    public IEnumerable<SelectListItem> Types { get; set; } = [];

    public static ChambreFormulaire Depuis(Chambre chambre) => new()
    {
        Id = chambre.Id, Numero = chambre.Numero, Etage = chambre.Etage,
        TypeChambreId = chambre.TypeChambreId, EstDisponible = chambre.EstDisponible,
    };

    public Chambre VersEntite() => new()
    {
        Id = Id, Numero = Numero, Etage = Etage ?? 0, TypeChambreId = TypeChambreId ?? 0, EstDisponible = EstDisponible,
    };
}

public class ChambresIndexViewModel
{
    public int? TypeChambreId { get; set; }
    public List<Chambre> Chambres { get; set; } = [];
    /// <summary>Chambres occupées cette nuit (séjour actif).</summary>
    public HashSet<int> Occupees { get; set; } = [];
    public IEnumerable<SelectListItem> Types { get; set; } = [];
}
