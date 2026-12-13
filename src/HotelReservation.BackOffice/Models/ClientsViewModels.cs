using System.ComponentModel.DataAnnotations;
using HotelReservation.Data.Entities;

namespace HotelReservation.BackOffice.Models;

public class ClientFormulaire
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100, ErrorMessage = "100 caractères maximum.")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(100, ErrorMessage = "100 caractères maximum.")]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    [Display(Name = "Adresse e-mail")]
    public string Email { get; set; } = string.Empty;

    [StringLength(20, ErrorMessage = "20 caractères maximum.")]
    [Phone(ErrorMessage = "Le numéro de téléphone n'est pas valide.")]
    [Display(Name = "Téléphone")]
    public string? Telephone { get; set; }

    public static ClientFormulaire Depuis(Client client) => new()
    {
        Id = client.Id, Nom = client.Nom, Prenom = client.Prenom, Email = client.Email, Telephone = client.Telephone,
    };
}

public record LigneClient(Client Client, int NombreReservations);

public class ClientDetailsViewModel
{
    public required Client Client { get; init; }
    public List<LigneReservation> Reservations { get; init; } = [];
}
