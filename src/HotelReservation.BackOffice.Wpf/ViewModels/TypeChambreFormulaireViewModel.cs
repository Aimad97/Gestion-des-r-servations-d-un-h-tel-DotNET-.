using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Entities;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Création ou modification d'un type de chambre (administrateurs).</summary>
public partial class TypeChambreFormulaireViewModel : FormulaireBase
{
    private readonly TypeChambre? _type;

    public TypeChambreFormulaireViewModel(Metier metier, TypeChambre? type = null) : base(metier)
    {
        _type = type;
        if (type is not null)
        {
            _nom = type.Nom;
            _description = type.Description;
            _prixParNuit = Affichage.EcrireMontant(type.PrixParNuit);
            _capacite = type.Capacite;
            _imageUrl = type.ImageUrl;
        }
    }

    public override string Titre => _type is null ? "Nouveau type de chambre" : $"Modifier le type « {_type.Nom} »";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100, ErrorMessage = "100 caractères maximum.")]
    private string _nom = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [StringLength(1000, ErrorMessage = "1000 caractères maximum.")]
    private string? _description;

    /// <summary>Saisi en texte pour accepter « 90 », « 90,50 » ou « 90.50 ».</summary>
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Le prix par nuit est obligatoire.")]
    [CustomValidation(typeof(TypeChambreFormulaireViewModel), nameof(ValiderPrix))]
    private string? _prixParNuit;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "La capacité est obligatoire.")]
    [Range(1, 20, ErrorMessage = "La capacité doit être comprise entre 1 et 20 personnes.")]
    private int? _capacite = 2;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [StringLength(500, ErrorMessage = "500 caractères maximum.")]
    [Url(ErrorMessage = "Saisissez une adresse web valide (https://...).")]
    private string? _imageUrl;

    public static ValidationResult? ValiderPrix(string? valeur, ValidationContext _)
    {
        if (string.IsNullOrWhiteSpace(valeur))
            return ValidationResult.Success;
        return Affichage.LireMontant(valeur) is decimal prix && prix is >= 0 and <= 100_000
            ? ValidationResult.Success
            : new ValidationResult("Le prix doit être un nombre compris entre 0 et 100 000.");
    }

    protected override async Task EnregistrerAsync()
    {
        var type = new TypeChambre
        {
            Id = _type?.Id ?? 0,
            Nom = Nom,
            Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
            PrixParNuit = Affichage.LireMontant(PrixParNuit) ?? 0,
            Capacite = Capacite ?? 0,
            ImageUrl = string.IsNullOrWhiteSpace(ImageUrl) ? null : ImageUrl.Trim(),
        };
        if (_type is null)
        {
            await Metier.ExecuterAsync(s => s.TypesChambre.AjouterTypeAsync(type));
            MessageSucces = $"Le type « {Nom.Trim()} » a été créé.";
        }
        else
        {
            await Metier.ExecuterAsync(s => s.TypesChambre.ModifierTypeAsync(type));
            MessageSucces = $"Le type « {Nom.Trim()} » a été modifié.";
        }
    }
}
