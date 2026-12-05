using System.ComponentModel.DataAnnotations;

namespace HotelReservation.Data.Entities;

/// <summary>Catégorie de chambre (simple, double, suite...) avec son prix et sa capacité.</summary>
public class TypeChambre
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Nom { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Range(0, 100000)]
    public decimal PrixParNuit { get; set; }

    [Range(1, 20)]
    public int Capacite { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    public ICollection<Chambre> Chambres { get; set; } = new List<Chambre>();
}
