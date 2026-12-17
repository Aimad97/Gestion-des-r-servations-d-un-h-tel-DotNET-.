using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Models;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Création ou modification d'un compte du personnel (administrateurs).</summary>
public partial class UtilisateurFormulaireViewModel : FormulaireBase
{
    private readonly Utilisateur? _utilisateur;

    public UtilisateurFormulaireViewModel(Metier metier, Utilisateur? utilisateur = null) : base(metier)
    {
        _utilisateur = utilisateur;
        if (utilisateur is not null)
        {
            _nom = utilisateur.Nom;
            _prenom = utilisateur.Prenom;
            _email = utilisateur.Email;
            _role = utilisateur.Role;
        }
    }

    public override string Titre => _utilisateur is null ? "Nouveau compte du personnel" : "Modifier le compte";
    public bool EstCreation => _utilisateur is null;

    public IReadOnlyList<Option<RoleUtilisateur>> Roles { get; } =
        Enum.GetValues<RoleUtilisateur>().Select(r => new Option<RoleUtilisateur>(Libelles.De(r), r)).ToList();

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100, ErrorMessage = "100 caractères maximum.")]
    private string _nom = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(100, ErrorMessage = "100 caractères maximum.")]
    private string _prenom = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    private string _email = string.Empty;

    [ObservableProperty]
    private RoleUtilisateur _role = RoleUtilisateur.Employe;

    /// <summary>Uniquement à la création.</summary>
    [ObservableProperty]
    private string? _motDePasse;

    protected override string? Verifier()
        => EstCreation && string.IsNullOrEmpty(MotDePasse) ? "Le mot de passe est obligatoire." : null;

    protected override async Task EnregistrerAsync()
    {
        if (_utilisateur is null)
        {
            await Metier.ExecuterAsync(s => s.Utilisateurs.CreerUtilisateurAsync(new NouvelUtilisateur(Nom, Prenom, Email, MotDePasse!, Role)));
            MessageSucces = $"Le compte de {Prenom.Trim()} {Nom.Trim()} a été créé.";
        }
        else
        {
            await Metier.ExecuterAsync(s => s.Utilisateurs.ModifierCompteAsync(_utilisateur.Id, Nom, Prenom, Email, Role));
            MessageSucces = "Le compte a été modifié.";
        }
    }
}
