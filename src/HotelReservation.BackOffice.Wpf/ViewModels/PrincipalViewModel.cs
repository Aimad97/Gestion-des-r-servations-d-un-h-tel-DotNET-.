using System.IO;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Services.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Rubrique du menu latéral.</summary>
public record ElementMenu(string Titre, string Icone, Type Page, Func<Task> Ouvrir, bool AdministrateurSeulement = false);

/// <summary>Fenêtre principale : menu, barre du haut (recherche, alertes, compte) et écran courant.</summary>
public partial class PrincipalViewModel : ObservableObject
{
    private readonly Metier _metier;
    private readonly IDialogues _dialogues;
    private readonly ILogger<PrincipalViewModel> _logger;
    private readonly DispatcherTimer _minuterie = new() { Interval = TimeSpan.FromSeconds(60) };
    private bool _synchronisationMenu;

    public PrincipalViewModel(
        Navigation navigation,
        Notifications notifications,
        SessionUtilisateur session,
        Metier metier,
        IDialogues dialogues,
        IOptions<HotelOptions> hotel,
        ILogger<PrincipalViewModel> logger)
    {
        Navigation = navigation;
        Notifications = notifications;
        Session = session;
        _metier = metier;
        _dialogues = dialogues;
        _logger = logger;
        NomHotel = hotel.Value.Nom;

        Menu =
        [
            new("Tableau de bord", "\uE80F", typeof(TableauDeBordViewModel), () => navigation.AllerAsync<TableauDeBordViewModel>(racine: true)),
            new("Réservations", "\uE787", typeof(ReservationsViewModel), () => navigation.AllerAsync<ReservationsViewModel>(racine: true)),
            new("Réception", "\uED14", typeof(ReceptionViewModel), () => navigation.AllerAsync<ReceptionViewModel>(racine: true)),
            new("Clients", "\uE716", typeof(ClientsViewModel), () => navigation.AllerAsync<ClientsViewModel>(racine: true)),
            new("Paiements", "\uE8C7", typeof(PaiementsViewModel), () => navigation.AllerAsync<PaiementsViewModel>(racine: true)),
            new("Alertes", "\uEA8F", typeof(AlertesViewModel), () => navigation.AllerAsync<AlertesViewModel>(racine: true)),
            new("Chambres", "\uE80A", typeof(ChambresViewModel), () => navigation.AllerAsync<ChambresViewModel>(racine: true)),
            new("Types de chambres", "\uE8FD", typeof(TypesChambreViewModel), () => navigation.AllerAsync<TypesChambreViewModel>(racine: true)),
            new("Personnel", "\uE77B", typeof(UtilisateursViewModel), () => navigation.AllerAsync<UtilisateursViewModel>(racine: true), AdministrateurSeulement: true),
        ];

        navigation.PropertyChanged += PageChangee;
        session.PropertyChanged += SessionChangee;
        _minuterie.Tick += async (_, _) => await ActualiserAlertesAsync();
    }

    private async void PageChangee(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(Navigation.PageCourante))
            return;
        SynchroniserMenu();
        await ActualiserAlertesAsync();
    }

    private void SessionChangee(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SessionUtilisateur.EstAdministrateur))
            OnPropertyChanged(nameof(MenuVisible));
    }

    public Navigation Navigation { get; }
    public Notifications Notifications { get; }
    public SessionUtilisateur Session { get; }
    public string NomHotel { get; }
    public IReadOnlyList<ElementMenu> Menu { get; }

    /// <summary>Le menu « Personnel » n'apparaît qu'aux administrateurs.</summary>
    public IEnumerable<ElementMenu> MenuVisible => Menu.Where(m => !m.AdministrateurSeulement || Session.EstAdministrateur);

    [ObservableProperty]
    private ElementMenu? _menuSelectionne;

    [ObservableProperty]
    private int _alertesNonLues;

    [ObservableProperty]
    private string? _rechercheGlobale;

    public async Task DemarrerAsync()
    {
        _minuterie.Start();
        await Navigation.AllerAsync<TableauDeBordViewModel>(racine: true);
    }

    /// <summary>À la fermeture de la fenêtre (déconnexion) : arrête le rafraîchissement et se désabonne.</summary>
    public void Arreter()
    {
        _minuterie.Stop();
        Navigation.PropertyChanged -= PageChangee;
        Session.PropertyChanged -= SessionChangee;
    }

    /// <summary>Clic sur la rubrique déjà sélectionnée (depuis une fiche) : revient à la liste.</summary>
    public void RouvrirRubrique(ElementMenu element) => _ = element.Ouvrir();

    partial void OnMenuSelectionneChanged(ElementMenu? value)
    {
        if (!_synchronisationMenu && value is not null)
            _ = value.Ouvrir();
    }

    private void SynchroniserMenu()
    {
        var rubrique = Navigation.PageCourante?.Rubrique;
        _synchronisationMenu = true;
        MenuSelectionne = Menu.FirstOrDefault(m => m.Page == rubrique);
        _synchronisationMenu = false;
    }

    private async Task ActualiserAlertesAsync()
    {
        if (!Session.EstConnecte)
            return;
        try
        {
            AlertesNonLues = await _metier.ExecuterAsync(s => s.Alertes.CompterNonLuesAsync());
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Impossible de compter les alertes.");
        }
    }

    /// <summary>Recherche rapide de la barre du haut : numéro, client, e-mail ou chambre.</summary>
    [RelayCommand]
    private async Task Rechercher()
    {
        var texte = RechercheGlobale?.Trim();
        await Navigation.AllerAsync<ReservationsViewModel>(p => p.Recherche = texte, racine: true);
        RechercheGlobale = null;
    }

    [RelayCommand]
    private Task VoirAlertes() => Navigation.AllerAsync<AlertesViewModel>(racine: true);

    [RelayCommand]
    private Task NouvelleReservation() => Navigation.AllerAsync<NouvelleReservationViewModel>();

    [RelayCommand]
    private void ChangerMotDePasse()
    {
        var formulaire = new ChangerMotDePasseViewModel(_metier, Session);
        if (_dialogues.Ouvrir(formulaire))
            Notifications.Succes(formulaire.MessageSucces!);
    }

    /// <summary>Ouvre le dossier des fichiers log (exigence « Fichiers logs » du cahier des charges).</summary>
    [RelayCommand]
    private void OuvrirLogs()
    {
        var dossier = App.DossierLogs;
        Directory.CreateDirectory(dossier);
        _dialogues.OuvrirAvecWindows(dossier);
    }

    [RelayCommand]
    private void SeDeconnecter()
    {
        if (!_dialogues.Confirmer("Voulez-vous vous déconnecter ?", "Déconnexion"))
            return;
        _logger.LogInformation("Déconnexion de {Email}.", Session.Email);
        Session.Fermer();
    }
}
