using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using Microsoft.Extensions.Logging;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Liste des clients : recherche (nom, prénom, e-mail), tri, pagination, création au guichet et export Excel.</summary>
public partial class ClientsViewModel : PageBase
{
    public ClientsViewModel(Contexte contexte) : base(contexte)
    {
        Liste = new ListePaginee<LigneClient>(new()
        {
            [nameof(LigneClient.Nom)] = l => l.Nom,
            [nameof(LigneClient.Email)] = l => l.Email,
            [nameof(LigneClient.Telephone)] = l => l.Telephone,
            [nameof(LigneClient.DateInscription)] = l => l.DateInscription,
            [nameof(LigneClient.NombreReservations)] = l => l.NombreReservations,
        }, triParDefaut: nameof(LigneClient.Nom));
    }

    public override string Titre => "Clients";

    public ListePaginee<LigneClient> Liste { get; }

    [ObservableProperty] private string? _recherche;

    /// <summary>Filtre local : clients avec au moins une réservation.</summary>
    [ObservableProperty] private bool _avecReservationsSeulement;

    partial void OnAvecReservationsSeulementChanged(bool value)
    {
        Liste.Filtre = value ? l => l.NombreReservations > 0 : null;
        Liste.Actualiser();
    }

    public override Task ChargerAsync() => Charger(true);

    private Task Charger(bool garderPage) => ExecuterAsync(async () =>
    {
        var recherche = string.IsNullOrWhiteSpace(Recherche) ? null : Recherche.Trim();
        var (clients, reservations) = await Metier.ExecuterAsync(async s =>
            (await s.Clients.ListerClientsAsync(recherche), await s.Reservations.ListerReservationsAsync()));
        var nombreParClient = reservations.GroupBy(r => r.ClientId).ToDictionary(g => g.Key, g => g.Count());
        Liste.Charger(clients.Select(c => new LigneClient(c, nombreParClient.GetValueOrDefault(c.Id))), garderPage);
    });

    [RelayCommand]
    private Task Rechercher() => Charger(false);

    [RelayCommand]
    private Task Ouvrir(LigneClient? ligne)
        => ligne is null ? Task.CompletedTask : Navigation.AllerAsync<ClientDetailsViewModel>(p => p.Id = ligne.Id);

    /// <summary>Création au guichet : un mot de passe provisoire est généré et affiché une seule fois.</summary>
    [RelayCommand]
    private async Task Nouveau()
    {
        var formulaire = new ClientFormulaireViewModel(Metier);
        if (!Dialogues.Ouvrir(formulaire))
            return;
        Logger.LogInformation("{Utilisateur} a créé le client {Email}.", Session.Email, formulaire.Email);
        Dialogues.Informer(formulaire.MessageSucces!, "Client créé");
        await Navigation.AllerAsync<ClientDetailsViewModel>(p => p.Id = formulaire.ClientEnregistre!.Id);
    }

    [RelayCommand]
    private async Task Supprimer(LigneClient? ligne)
    {
        if (ligne is null || !VerifierAdministrateur())
            return;
        if (!Dialogues.Confirmer($"Supprimer le client {ligne.Client.Prenom} {ligne.Client.Nom} ?", "Supprimer le client"))
            return;
        if (await ExecuterAsync(() => Metier.ExecuterAsync(s => s.Clients.SupprimerClientAsync(ligne.Id)), "Le client a été supprimé."))
        {
            Logger.LogInformation("{Utilisateur} a supprimé le client {Id}.", Session.Email, ligne.Id);
            await ChargerAsync();
        }
    }

    [RelayCommand]
    private Task Importer() => ImporterAsync("clients", (s, flux, nom) => s.Imports.ImporterClientsAsync(flux, nom));

    [RelayCommand]
    private Task Exporter() => ExporterAsync($"clients-{Aujourdhui:yyyy-MM-dd}.xlsx", s => s.Exports.ExporterClientsAsync());
}
