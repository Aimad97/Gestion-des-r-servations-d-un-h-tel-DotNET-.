using System.ComponentModel.DataAnnotations;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;

namespace HotelReservation.BackOffice.Models;

public class UtilisateurFormulaire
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

    [Display(Name = "Rôle")]
    public RoleUtilisateur Role { get; set; } = RoleUtilisateur.Employe;

    /// <summary>Uniquement à la création.</summary>
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe")]
    public string? MotDePasse { get; set; }

    public static UtilisateurFormulaire Depuis(Utilisateur utilisateur) => new()
    {
        Id = utilisateur.Id, Nom = utilisateur.Nom, Prenom = utilisateur.Prenom, Email = utilisateur.Email, Role = utilisateur.Role,
    };
}

public class ReinitialiserMotDePasseViewModel
{
    public int Id { get; set; }
    public string NomComplet { get; set; } = string.Empty;

    [Required(ErrorMessage = "Saisissez le nouveau mot de passe.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nouveau mot de passe")]
    public string NouveauMotDePasse { get; set; } = string.Empty;
}
