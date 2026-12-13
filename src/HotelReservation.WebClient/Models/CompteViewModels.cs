using System.ComponentModel.DataAnnotations;

namespace HotelReservation.WebClient.Models;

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

public class InscriptionViewModel
{
    [Required(ErrorMessage = "Saisissez votre prénom.")]
    [StringLength(100, ErrorMessage = "100 caractères au maximum.")]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Saisissez votre nom.")]
    [StringLength(100, ErrorMessage = "100 caractères au maximum.")]
    [Display(Name = "Nom")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Saisissez votre adresse e-mail.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    [StringLength(256)]
    [Display(Name = "Adresse e-mail")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Le numéro de téléphone n'est pas valide.")]
    [StringLength(20, ErrorMessage = "20 caractères au maximum.")]
    [Display(Name = "Téléphone (facultatif)")]
    public string? Telephone { get; set; }

    [Required(ErrorMessage = "Choisissez un mot de passe.")]
    [StringLength(72, MinimumLength = 8, ErrorMessage = "Le mot de passe doit contenir entre 8 et 72 caractères.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe")]
    public string MotDePasse { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirmez le mot de passe.")]
    [DataType(DataType.Password)]
    [Compare(nameof(MotDePasse), ErrorMessage = "Les deux mots de passe ne correspondent pas.")]
    [Display(Name = "Confirmation du mot de passe")]
    public string Confirmation { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public class ProfilViewModel
{
    [Required(ErrorMessage = "Saisissez votre prénom.")]
    [StringLength(100, ErrorMessage = "100 caractères au maximum.")]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Saisissez votre nom.")]
    [StringLength(100, ErrorMessage = "100 caractères au maximum.")]
    [Display(Name = "Nom")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Saisissez votre adresse e-mail.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    [StringLength(256)]
    [Display(Name = "Adresse e-mail")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Le numéro de téléphone n'est pas valide.")]
    [StringLength(20, ErrorMessage = "20 caractères au maximum.")]
    [Display(Name = "Téléphone")]
    public string? Telephone { get; set; }

    public DateTime DateInscription { get; set; }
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
