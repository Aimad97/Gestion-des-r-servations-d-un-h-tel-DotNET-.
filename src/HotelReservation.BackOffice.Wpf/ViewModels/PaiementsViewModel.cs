using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Models;
using Microsoft.Extensions.Logging;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Paiements : filtres (statut, période, texte), total encaissé, validation des virements, reçus PDF, export Excel.</summary>
public partial class PaiementsViewModel : PageBase
{
    private List<Paiement> _tous = [];

    public PaiementsViewModel(Contexte contexte) : base(contexte)
    {
        Liste = new ListePaginee<Paiement>(new()
        {
            ["Id"] = p => p.Id,
            ["DatePaiement"] = p => p.DatePaiement,
            ["ReservationId"] = p => p.ReservationId,
            ["Client"] = p => $"{p.Reservation.Client.Nom} {p.Reservation.Client.Prenom}",
            ["ModePaiement"] = p => (int)p.ModePaiement,
            ["Statut"] = p => (int)p.Statut,
            ["Montant"] = p => p.Montant,
        }, triParDefaut: "DatePaiement", croissant: false);
    }

    public override string Titre => "Paiements";

    public ListePaginee<Paiement> Liste { get; }

    public IReadOnlyList<Option<StatutPaiement?>> Statuts { get; } =
        [new("Tous les statuts", null), .. Enum.GetValues<StatutPaiement>().Select(s => new Option<StatutPaiement?>(Libelles.De(s), s))];

    public IReadOnlyList<Option<ModePaiement?>> Modes { get; } =
        [new("Tous les modes", null), .. Enum.GetValues<ModePaiement>().Select(m => new Option<ModePaiement?>(Libelles.De(m), m))];

    [ObservableProperty] private string? _recherche;
    [ObservableProperty] private StatutPaiement? _statut;
    [ObservableProperty] private ModePaiement? _mode;
    [ObservableProperty] private DateTime? _du;
    [ObservableProperty] private DateTime? _au;
    [ObservableProperty] private decimal _totalEncaisse;
    [ObservableProperty] private int _enAttente;

    partial void OnRechercheChanged(string? value) => Filtrer();
    partial void OnStatutChanged(StatutPaiement? value) => Filtrer();
    partial void OnModeChanged(ModePaiement? value) => Filtrer();
    partial void OnDuChanged(DateTime? value) => Filtrer();
    partial void OnAuChanged(DateTime? value) => Filtrer();

    public override Task ChargerAsync() => ExecuterAsync(async () =>
    {
        _tous = await Metier.ExecuterAsync(s => s.Paiements.ListerPaiementsAsync());
        Filtrer(garderPage: true);
    });

    private void Filtrer(bool garderPage = false)
    {
        var texte = Recherche?.Trim();
        Liste.Filtre = p =>
            (Statut is null || p.Statut == Statut)
            && (Mode is null || p.ModePaiement == Mode)
            && (Du is null || Affichage.VersLocal(p.DatePaiement).Date >= Du.Value.Date)
            && (Au is null || Affichage.VersLocal(p.DatePaiement).Date <= Au.Value.Date)
            && (string.IsNullOrEmpty(texte)
                || p.ReservationId.ToString() == texte.TrimStart('#')
                || $"{p.Reservation.Client.Prenom} {p.Reservation.Client.Nom} {p.Reservation.Client.Email}".Contains(texte, StringComparison.CurrentCultureIgnoreCase));
        Liste.Charger(_tous, garderPage);
        TotalEncaisse = Liste.Filtres.Where(p => p.Statut == StatutPaiement.Paye).Sum(p => p.Montant);
        EnAttente = Liste.Filtres.Count(p => p.Statut == StatutPaiement.EnAttente);
    }

    [RelayCommand]
    private void Reinitialiser()
    {
        Recherche = null;
        Statut = null;
        Mode = null;
        Du = null;
        Au = null;
    }

    [RelayCommand]
    private Task Exporter()
    {
        var (du, au) = (Du, Au);
        return ExporterAsync($"paiements-{Aujourdhui:yyyy-MM-dd}.xlsx", s => s.Exports.ExporterPaiementsAsync(du, au));
    }

    [RelayCommand]
    private Task TelechargerRecu(Paiement? paiement)
        => paiement is null ? Task.CompletedTask : ExporterAsync($"recu-paiement-{paiement.Id:D6}.pdf", s => s.Documents.GenererRecuPaiementAsync(paiement.Id));

    /// <summary>Virement reçu : le paiement en attente passe à « Payé ».</summary>
    [RelayCommand]
    private async Task Valider(Paiement? paiement)
    {
        if (paiement is null)
            return;
        if (await ExecuterAsync(() => Metier.ExecuterAsync(s => s.Paiements.ValiderPaiementAsync(paiement.Id)),
                $"Paiement de {Affichage.Prix(paiement.Montant)} validé."))
        {
            Logger.LogInformation("{Utilisateur} a validé le paiement {Id}.", Session.Email, paiement.Id);
            await ChargerAsync();
        }
    }

    [RelayCommand]
    private async Task Echec(Paiement? paiement)
    {
        if (paiement is null || !Dialogues.Confirmer($"Marquer le paiement de {Affichage.Prix(paiement.Montant)} comme échoué ?"))
            return;
        if (await ExecuterAsync(() => Metier.ExecuterAsync(s => s.Paiements.MarquerPaiementEchoueAsync(paiement.Id))))
        {
            Logger.LogInformation("{Utilisateur} a marqué le paiement {Id} comme échoué.", Session.Email, paiement.Id);
            Notifications.Erreur($"Paiement de {Affichage.Prix(paiement.Montant)} marqué comme échoué.");
            await ChargerAsync();
        }
    }

    [RelayCommand]
    private Task OuvrirReservation(Paiement? paiement)
        => paiement is null ? Task.CompletedTask : Navigation.AllerAsync<ReservationDetailsViewModel>(p => p.Id = paiement.ReservationId);
}
