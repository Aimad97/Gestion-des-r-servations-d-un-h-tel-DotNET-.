using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Services.Implementations;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Connexion du personnel (administrateurs et réceptionnistes).</summary>
public partial class ConnexionViewModel(
    Metier metier,
    SessionUtilisateur session,
    ILimiteurConnexion limiteur,
    IOptions<HotelOptions> hotel,
    ILogger<ConnexionViewModel> logger) : ObservableValidator
{
    public string NomHotel => hotel.Value.Nom;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Saisissez votre adresse e-mail.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    private string _email = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Saisissez votre mot de passe.")]
    private string _motDePasse = string.Empty;

    [ObservableProperty]
    private string? _erreur;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SeConnecterCommand))]
    private bool _occupe;

    /// <summary>Déclenché quand la connexion a réussi.</summary>
    public event Action? Connecte;

    /// <summary>Message affiché à l'ouverture (après une déconnexion forcée par exemple).</summary>
    public void AfficherMessage(string? message) => Erreur = message;

    private bool PeutSeConnecter() => !Occupe;

    [RelayCommand(CanExecute = nameof(PeutSeConnecter))]
    private async Task SeConnecter()
    {
        Erreur = null;
        ValidateAllProperties();
        if (HasErrors)
            return;

        // Sur un poste de bureau, le nom de la machine remplace l'adresse IP du web.
        var poste = Environment.MachineName;
        if (!limiteur.Autoriser(Email, poste))
        {
            logger.LogWarning("Connexion bloquée après trop d'échecs pour {Email}.", Email);
            Erreur = LimiteurConnexion.MessageBlocage;
            MotDePasse = string.Empty;
            return;
        }

        Occupe = true;
        try
        {
            var utilisateur = await metier.ExecuterAsync(s => s.Utilisateurs.SeConnecterAsync(Email.Trim(), MotDePasse));
            if (utilisateur is null)
            {
                logger.LogWarning("Échec de connexion au back-office pour {Email}.", Email);
                // Même message que l'e-mail existe ou non, pour ne pas révéler les comptes.
                Erreur = "Adresse e-mail ou mot de passe incorrect.";
                MotDePasse = string.Empty;
                return;
            }

            limiteur.Reussite(Email, poste);
            session.Ouvrir(utilisateur);
            logger.LogInformation("Connexion de {Email} ({Role}) sur le poste {Poste}.", utilisateur.Email, utilisateur.Role, poste);
            MotDePasse = string.Empty;
            Connecte?.Invoke();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Connexion impossible.");
            Erreur = "Connexion à la base de données impossible. Vérifiez que MySQL est démarré. (" + ex.GetBaseException().Message + ")";
        }
        finally
        {
            Occupe = false;
        }
    }
}
