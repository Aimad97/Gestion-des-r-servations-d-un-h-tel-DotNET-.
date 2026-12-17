using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Entities;
using HotelReservation.Services.Exceptions;
using Microsoft.Extensions.Logging;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Fiche d'un client et ses réservations.</summary>
public partial class ClientDetailsViewModel : PageBase
{
    public ClientDetailsViewModel(Contexte contexte) : base(contexte)
    {
        Reservations = new ListePaginee<LigneReservation>(new()
        {
            [nameof(LigneReservation.Id)] = l => l.Id,
            [nameof(LigneReservation.Chambre)] = l => l.Chambre,
            [nameof(LigneReservation.DateDebut)] = l => l.DateDebut,
            [nameof(LigneReservation.Statut)] = l => (int)l.Statut,
            [nameof(LigneReservation.PrixTotal)] = l => l.PrixTotal,
            [nameof(LigneReservation.Reste)] = l => l.Reste,
        }, triParDefaut: nameof(LigneReservation.DateDebut), croissant: false, taillePage: 10);
    }

    public int Id { get; set; }

    public override string Titre => Client is null ? "Client" : $"{Client.Prenom} {Client.Nom}";
    public override Type Rubrique => typeof(ClientsViewModel);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Titre), nameof(TotalDepense))]
    private Client? _client;

    public ListePaginee<LigneReservation> Reservations { get; }

    public decimal TotalDepense => Reservations.Tous.Sum(r => r.Paye);

    public override Task ChargerAsync() => ExecuterAsync(async () =>
    {
        var (client, reservations) = await Metier.ExecuterAsync(async s =>
            (await s.Clients.ObtenirClientAsync(Id) ?? throw new EntiteIntrouvableException("Client", Id), await s.Clients.ConsulterReservationsAsync(Id)));
        foreach (var r in reservations)
            r.Client = client;
        Reservations.Charger(reservations.Select(LigneReservation.Depuis));
        Client = client;
        OnPropertyChanged(nameof(TotalDepense));
    });

    [RelayCommand]
    private async Task Modifier()
    {
        if (Client is null)
            return;
        var formulaire = new ClientFormulaireViewModel(Metier, Client);
        if (Dialogues.Ouvrir(formulaire))
        {
            Notifications.Succes(formulaire.MessageSucces!);
            await ChargerAsync();
        }
    }

    [RelayCommand]
    private async Task Supprimer()
    {
        if (Client is null || !VerifierAdministrateur())
            return;
        if (!Dialogues.Confirmer($"Supprimer le client {Client.Prenom} {Client.Nom} ?", "Supprimer le client"))
            return;
        if (await ExecuterAsync(() => Metier.ExecuterAsync(s => s.Clients.SupprimerClientAsync(Id)), "Le client a été supprimé."))
        {
            Logger.LogInformation("{Utilisateur} a supprimé le client {Id}.", Session.Email, Id);
            await Navigation.AllerAsync<ClientsViewModel>(racine: true);
        }
    }

    [RelayCommand]
    private Task NouvelleReservation() => Navigation.AllerAsync<NouvelleReservationViewModel>(p => p.ClientInitial = Id);

    [RelayCommand]
    private Task OuvrirReservation(LigneReservation? ligne)
        => ligne is null ? Task.CompletedTask : Navigation.AllerAsync<ReservationDetailsViewModel>(p => p.Id = ligne.Id);
}
