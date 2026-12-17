using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Entities;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Models;
using Microsoft.Extensions.Logging;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Fiche d'une chambre et son historique de réservations.</summary>
public partial class ChambreDetailsViewModel : PageBase
{
    public ChambreDetailsViewModel(Contexte contexte) : base(contexte)
    {
        Reservations = new ListePaginee<LigneReservation>(new()
        {
            [nameof(LigneReservation.Id)] = l => l.Id,
            [nameof(LigneReservation.Client)] = l => l.Client,
            [nameof(LigneReservation.DateDebut)] = l => l.DateDebut,
            [nameof(LigneReservation.Statut)] = l => (int)l.Statut,
            [nameof(LigneReservation.PrixTotal)] = l => l.PrixTotal,
        }, triParDefaut: nameof(LigneReservation.DateDebut), croissant: false, taillePage: 10);
    }

    public int Id { get; set; }

    public override string Titre => Chambre is null ? "Chambre" : $"Chambre {Chambre.Numero}";
    public override Type Rubrique => typeof(ChambresViewModel);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Titre), nameof(TexteBascule))]
    private Chambre? _chambre;

    public string TexteBascule => Chambre?.EstDisponible == true ? "Mettre hors service" : "Remettre en service";

    public ListePaginee<LigneReservation> Reservations { get; }

    public override Task ChargerAsync() => ExecuterAsync(async () =>
    {
        var (chambre, reservations) = await Metier.ExecuterAsync(async s =>
            (await s.Chambres.ConsulterDetailsAsync(Id) ?? throw new EntiteIntrouvableException("Chambre", Id),
             await s.Reservations.RechercherReservationsAsync(new FiltreReservations(ChambreId: Id))));
        Chambre = chambre;
        Reservations.Charger(reservations.Select(LigneReservation.Depuis));
    });

    [RelayCommand]
    private async Task BasculerService()
    {
        if (Chambre is null)
            return;
        var message = await ChambreOutils.BasculerServiceAsync(this, Metier, Chambre);
        if (message is not null)
        {
            Logger.LogInformation("{Utilisateur} a changé l'état de la chambre {Numero}.", Session.Email, Chambre.Numero);
            Notifications.Succes(message);
            await ChargerAsync();
        }
    }

    [RelayCommand]
    private async Task Modifier()
    {
        if (Chambre is null || !VerifierAdministrateur())
            return;
        var formulaire = new ChambreFormulaireViewModel(Metier, Chambre);
        await formulaire.PreparerAsync();
        if (Dialogues.Ouvrir(formulaire))
        {
            Notifications.Succes(formulaire.MessageSucces!);
            await ChargerAsync();
        }
    }

    [RelayCommand]
    private async Task Supprimer()
    {
        if (Chambre is null || !VerifierAdministrateur())
            return;
        if (!Dialogues.Confirmer($"Supprimer la chambre {Chambre.Numero} ?", "Supprimer la chambre"))
            return;
        if (await ExecuterAsync(() => Metier.ExecuterAsync(s => s.Chambres.SupprimerChambreAsync(Id)), "La chambre a été supprimée."))
        {
            Logger.LogInformation("{Utilisateur} a supprimé la chambre {Id}.", Session.Email, Id);
            await Navigation.AllerAsync<ChambresViewModel>(racine: true);
        }
    }

    [RelayCommand]
    private Task OuvrirReservation(LigneReservation? ligne)
        => ligne is null ? Task.CompletedTask : Navigation.AllerAsync<ReservationDetailsViewModel>(p => p.Id = ligne.Id);
}
