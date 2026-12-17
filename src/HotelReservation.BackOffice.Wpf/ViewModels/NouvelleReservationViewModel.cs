using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Entities;
using HotelReservation.Services.Models;
using Microsoft.Extensions.Logging;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>
/// Réservation au guichet : 1) client, dates et critères ; 2) choix d'une chambre libre dans la liste.
/// </summary>
public partial class NouvelleReservationViewModel : PageBase
{
    public NouvelleReservationViewModel(Contexte contexte) : base(contexte)
    {
        _dateDebut = Aujourdhui;
        _dateFin = Aujourdhui.AddDays(1);
        ChambresLibres = new ListePaginee<ChambreDisponible>(new()
        {
            ["Numero"] = c => int.TryParse(c.Chambre.Numero, out var n) ? n : int.MaxValue,
            ["Type"] = c => c.Chambre.TypeChambre.Nom,
            ["Capacite"] = c => c.Chambre.TypeChambre.Capacite,
            ["PrixParNuit"] = c => c.Chambre.TypeChambre.PrixParNuit,
            ["PrixTotal"] = c => c.PrixTotal,
        }, taillePage: 10);
    }

    public override string Titre => "Nouvelle réservation";
    public override Type Rubrique => typeof(ReservationsViewModel);

    /// <summary>Client présélectionné (depuis la fiche d'un client).</summary>
    public int? ClientInitial { get; set; }

    [ObservableProperty] private List<Option<int?>> _clients = [];
    [ObservableProperty] private List<Option<int?>> _types = [];

    public IReadOnlyList<Option<int?>> NombresPersonnes { get; } =
        [new("Indifférent", null), .. Enumerable.Range(1, 6).Select(n => new Option<int?>($"{n} personne{(n > 1 ? "s" : "")}", n))];

    public IReadOnlyList<Option<TriChambres>> Tris { get; } =
    [
        new("Prix croissant", TriChambres.PrixCroissant),
        new("Prix décroissant", TriChambres.PrixDecroissant),
        new("Capacité croissante", TriChambres.CapaciteCroissante),
        new("Capacité décroissante", TriChambres.CapaciteDecroissante),
        new("Numéro de chambre", TriChambres.Numero),
    ];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ReserverCommand))]
    private int? _clientId;

    [ObservableProperty] private DateTime? _dateDebut;
    [ObservableProperty] private DateTime? _dateFin;
    [ObservableProperty] private int? _nombrePersonnes;
    [ObservableProperty] private int? _typeChambreId;
    [ObservableProperty] private TriChambres _tri = TriChambres.PrixCroissant;

    public ListePaginee<ChambreDisponible> ChambresLibres { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ReserverCommand))]
    private ChambreDisponible? _chambreChoisie;

    [ObservableProperty] private bool _rechercheFaite;

    public override Task ChargerAsync() => ExecuterAsync(async () =>
    {
        var (clients, types) = await Metier.ExecuterAsync(async s => (await s.Clients.ListerClientsAsync(), await s.TypesChambre.ConsulterTypesAsync()));
        Clients = clients.OrderBy(c => c.Nom).ThenBy(c => c.Prenom)
            .Select(c => new Option<int?>($"{c.Nom} {c.Prenom} — {c.Email}", c.Id)).ToList();
        Types = [new("Tous les types", null), .. types.Select(t => new Option<int?>($"{t.Nom} ({t.Capacite} pers.)", t.Id))];
        if (ClientInitial is not null)
        {
            ClientId = ClientInitial;
            ClientInitial = null;
        }
    });

    [RelayCommand]
    private async Task Rechercher()
    {
        if (DateDebut is null || DateFin is null)
        {
            Notifications.Erreur("Indiquez les dates d'arrivée et de départ.");
            return;
        }
        ChambreChoisie = null;
        await ExecuterAsync(async () =>
        {
            var libres = await Metier.ExecuterAsync(s => s.Chambres.RechercherChambresDisponiblesAsync(
                new CritereRechercheChambres(DateDebut.Value, DateFin.Value, TypeChambreId, NombrePersonnes, Tri: Tri)));
            // L'ordre choisi dans « Trier par » est celui des Services : pas de tri local par-dessus.
            ChambresLibres.Charger(libres, garderPage: false);
            RechercheFaite = true;
        });
    }

    /// <summary>Crée un client au guichet puis le sélectionne.</summary>
    [RelayCommand]
    private async Task NouveauClient()
    {
        var formulaire = new ClientFormulaireViewModel(Metier);
        if (!Dialogues.Ouvrir(formulaire))
            return;
        Dialogues.Informer(formulaire.MessageSucces!, "Client créé");
        await ChargerAsync();
        ClientId = formulaire.ClientEnregistre?.Id;
    }

    private bool PeutReserver() => ClientId is not null && ChambreChoisie is not null;

    [RelayCommand(CanExecute = nameof(PeutReserver))]
    private async Task Reserver()
    {
        Reservation? reservation = null;
        var choix = ChambreChoisie!;
        if (await ExecuterAsync(async () => reservation = await Metier.ExecuterAsync(s => s.Reservations.CreerReservationAsync(
                new DemandeReservation(ClientId!.Value, choix.Chambre.Id, DateDebut!.Value, DateFin!.Value, Session.Id)))))
        {
            Logger.LogInformation("{Utilisateur} a créé la réservation {Id} (chambre {Chambre}).", Session.Email, reservation!.Id, choix.Chambre.Numero);
            Notifications.Succes($"Réservation n°{reservation.Id} créée. Enregistrez un paiement ou confirmez-la.");
            await Navigation.AllerAsync<ReservationDetailsViewModel>(p => p.Id = reservation.Id);
        }
    }
}
