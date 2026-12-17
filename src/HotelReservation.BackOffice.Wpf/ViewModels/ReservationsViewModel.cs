using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Models;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Liste des réservations : recherche, filtres (statut, période), tri, pagination et export Excel.</summary>
public partial class ReservationsViewModel : PageBase
{
    private bool _pret;

    public ReservationsViewModel(Contexte contexte) : base(contexte)
    {
        Liste = new ListePaginee<LigneReservation>(new()
        {
            [nameof(LigneReservation.Id)] = l => l.Id,
            [nameof(LigneReservation.Client)] = l => l.Client,
            [nameof(LigneReservation.Chambre)] = l => l.Chambre,
            [nameof(LigneReservation.DateDebut)] = l => l.DateDebut,
            [nameof(LigneReservation.DateFin)] = l => l.DateFin,
            [nameof(LigneReservation.Statut)] = l => (int)l.Statut,
            [nameof(LigneReservation.PrixTotal)] = l => l.PrixTotal,
            [nameof(LigneReservation.Reste)] = l => l.Reste,
        }, triParDefaut: nameof(LigneReservation.DateDebut), croissant: false);
    }

    public override string Titre => "Réservations";

    public ListePaginee<LigneReservation> Liste { get; }

    public IReadOnlyList<Option<StatutReservation?>> Statuts { get; } =
        [new("Tous les statuts", null), .. Enum.GetValues<StatutReservation>().Select(s => new Option<StatutReservation?>(Libelles.De(s), s))];

    [ObservableProperty]
    private string? _recherche;

    [ObservableProperty]
    private StatutReservation? _statut;

    [ObservableProperty]
    private DateTime? _du;

    [ObservableProperty]
    private DateTime? _au;

    // Les listes déroulantes et les dates relancent la recherche immédiatement ; le texte, sur Entrée ou « Rechercher ».
    partial void OnStatutChanged(StatutReservation? value) => Relancer();
    partial void OnDuChanged(DateTime? value) => Relancer();
    partial void OnAuChanged(DateTime? value) => Relancer();

    private void Relancer()
    {
        if (_pret)
            _ = Charger(garderPage: false);
    }

    private FiltreReservations Filtre => new(string.IsNullOrWhiteSpace(Recherche) ? null : Recherche.Trim(), Statut, Du, Au);

    public override Task ChargerAsync() => Charger(garderPage: true);

    private async Task Charger(bool garderPage)
    {
        await ExecuterAsync(async () =>
        {
            var reservations = await Metier.ExecuterAsync(s => s.Reservations.RechercherReservationsAsync(Filtre));
            Liste.Charger(reservations.Select(LigneReservation.Depuis), garderPage);
        });
        _pret = true;
    }

    [RelayCommand]
    private Task Rechercher() => Charger(garderPage: false);

    [RelayCommand]
    private Task Reinitialiser()
    {
        _pret = false;
        Recherche = null;
        Statut = null;
        Du = null;
        Au = null;
        return Charger(garderPage: false);
    }

    [RelayCommand]
    private Task Ouvrir(LigneReservation? ligne)
        => ligne is null ? Task.CompletedTask : Navigation.AllerAsync<ReservationDetailsViewModel>(p => p.Id = ligne.Id);

    [RelayCommand]
    private Task Nouvelle() => Navigation.AllerAsync<NouvelleReservationViewModel>();

    /// <summary>Export Excel avec les mêmes filtres que la liste.</summary>
    [RelayCommand]
    private Task Exporter()
    {
        var filtre = Filtre;
        return ExporterAsync($"reservations-{Aujourdhui:yyyy-MM-dd}.xlsx", s => s.Exports.ExporterReservationsAsync(filtre));
    }
}
