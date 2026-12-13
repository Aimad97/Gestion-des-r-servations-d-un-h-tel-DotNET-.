using System.ComponentModel.DataAnnotations;

namespace HotelReservation.BackOffice.Models;

public class ConnexionViewModel
{
    [Required(ErrorMessage = "Saisissez votre adresse e-mail.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    [Display(Name = "Adresse e-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Saisissez votre mot de passe.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe")]
    public string MotDePasse { get; set; } = string.Empty;

    [Display(Name = "Rester connecté")]
    public bool SeSouvenir { get; set; }

    public string? ReturnUrl { get; set; }
}

public class ChangerMotDePasseViewModel
{
    [Required(ErrorMessage = "Saisissez votre mot de passe actuel.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe actuel")]
    public string AncienMotDePasse { get; set; } = string.Empty;

    [Required(ErrorMessage = "Saisissez le nouveau mot de passe.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nouveau mot de passe")]
    public string NouveauMotDePasse { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirmez le nouveau mot de passe.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NouveauMotDePasse), ErrorMessage = "Les deux mots de passe ne correspondent pas.")]
    [Display(Name = "Confirmation")]
    public string Confirmation { get; set; } = string.Empty;
}
