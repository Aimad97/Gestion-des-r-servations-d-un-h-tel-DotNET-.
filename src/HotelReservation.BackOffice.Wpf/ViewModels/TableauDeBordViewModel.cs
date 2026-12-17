using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Models;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Barre du graphique d'occupation.</summary>
public record BarreOccupation(OccupationJour Jour)
{
    public string Etiquette => Jour.Date.ToString("dd", Affichage.Francais);
    public string Valeur => Jour.ChambresOccupees > 0 ? Jour.ChambresOccupees.ToString() : string.Empty;
    public double Taux => Jour.Taux;
    public string Info => $"Nuit du {Jour.Date.ToString("dddd d MMMM", Affichage.Francais)} : {Jour.ChambresOccupees} / {Jour.ChambresEnService} chambres ({Jour.Taux.ToString("P0", Affichage.Francais)})";
}

/// <summary>Tableau de bord : occupation, arrivées et départs du jour, réservations en attente, dernières alertes.</summary>
public partial class TableauDeBordViewModel(Contexte contexte) : PageBase(contexte)
{
    public override string Titre => "Tableau de bord";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DateDuJour), nameof(Libres), nameof(HorsService), nameof(TauxOccupation), nameof(ArriveesEnregistrees), nameof(Barres))]
    private TableauDeBord? _tableau;

    [ObservableProperty]
    private List<Alerte> _dernieresAlertes = [];

    public string DateDuJour => Tableau is null ? string.Empty : Affichage.Francais.TextInfo.ToTitleCase(Tableau.Date.ToString("dddd d MMMM yyyy", Affichage.Francais));
    public int Libres => Tableau is null ? 0 : Math.Max(Tableau.ChambresEnService - Tableau.ChambresOccupees, 0);
    public int HorsService => Tableau is null ? 0 : Tableau.NombreChambres - Tableau.ChambresEnService;
    public string TauxOccupation => Tableau?.TauxOccupation.ToString("P0", Affichage.Francais) ?? string.Empty;
    public int ArriveesEnregistrees => Tableau?.ArriveesDuJour.Count(r => r.DateArrivee is not null) ?? 0;
    public IReadOnlyList<BarreOccupation> Barres => Tableau?.OccupationAVenir.Select(j => new BarreOccupation(j)).ToList() ?? [];

    public override Task ChargerAsync() => ExecuterAsync(async () =>
    {
        var (tableau, alertes) = await Metier.ExecuterAsync(async s =>
            (await s.TableauDeBord.ObtenirTableauDeBordAsync(joursAVenir: 14), await s.Alertes.ConsulterAlertesAsync(nombreMax: 5)));
        Tableau = tableau;
        DernieresAlertes = alertes;
    });

    [RelayCommand]
    private Task VoirEnAttente() => Navigation.AllerAsync<ReservationsViewModel>(p => p.Statut = StatutReservation.EnAttente, racine: true);

    [RelayCommand]
    private Task VoirPaiements() => Navigation.AllerAsync<PaiementsViewModel>(racine: true);

    [RelayCommand]
    private Task VoirAlertes() => Navigation.AllerAsync<AlertesViewModel>(racine: true);

    [RelayCommand]
    private Task Reception() => Navigation.AllerAsync<ReceptionViewModel>(racine: true);

    [RelayCommand]
    private Task NouvelleReservation() => Navigation.AllerAsync<NouvelleReservationViewModel>();

    [RelayCommand]
    private Task OuvrirReservation(Reservation? reservation)
        => reservation is null ? Task.CompletedTask : Navigation.AllerAsync<ReservationDetailsViewModel>(p => p.Id = reservation.Id);
}
