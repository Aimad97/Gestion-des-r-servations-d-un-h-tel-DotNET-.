using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using CommunityToolkit.Mvvm.ComponentModel;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Entities;
using HotelReservation.Services.Models;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Création d'un client au guichet ou modification de ses coordonnées.</summary>
public partial class ClientFormulaireViewModel : FormulaireBase
{
    private readonly Client? _client;

    public ClientFormulaireViewModel(Metier metier, Client? client = null) : base(metier)
    {
        _client = client;
        if (client is not null)
        {
            _nom = client.Nom;
            _prenom = client.Prenom;
            _email = client.Email;
            _telephone = client.Telephone;
        }
    }

    public override string Titre => _client is null ? "Nouveau client" : "Modifier le client";
    public bool EstCreation => _client is null;

    /// <summary>Client créé ou modifié.</summary>
    public Client? ClientEnregistre { get; private set; }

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
    [NotifyDataErrorInfo]
    [StringLength(20, ErrorMessage = "20 caractères maximum.")]
    [Phone(ErrorMessage = "Le numéro de téléphone n'est pas valide.")]
    private string? _telephone;

    protected override async Task EnregistrerAsync()
    {
        var telephone = string.IsNullOrWhiteSpace(Telephone) ? null : Telephone.Trim();
        if (_client is null)
        {
            var motDePasse = GenererMotDePasseProvisoire();
            ClientEnregistre = await Metier.ExecuterAsync(s => s.Clients.CreerCompteAsync(new InscriptionClient(Nom, Prenom, Email, telephone, motDePasse)));
            MessageSucces = $"Client {ClientEnregistre.Prenom} {ClientEnregistre.Nom} créé.\n\nMot de passe provisoire pour le site : {motDePasse}\n\n"
                            + "Communiquez-le au client : il ne sera plus affiché.";
        }
        else
        {
            ClientEnregistre = await Metier.ExecuterAsync(s => s.Clients.ModifierProfilAsync(_client.Id, Nom, Prenom, Email, telephone));
            MessageSucces = "Les informations du client ont été modifiées.";
        }
    }

    /// <summary>10 caractères sans caractères ambigus, avec au moins une lettre et un chiffre.</summary>
    private static string GenererMotDePasseProvisoire()
    {
        const string lettres = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ";
        const string chiffres = "23456789";
        var caracteres = RandomNumberGenerator.GetItems<char>(lettres + chiffres, 8).ToList();
        caracteres.Add(RandomNumberGenerator.GetItems<char>(lettres, 1)[0]);
        caracteres.Add(RandomNumberGenerator.GetItems<char>(chiffres, 1)[0]);
        return new string(caracteres.ToArray());
    }
}
