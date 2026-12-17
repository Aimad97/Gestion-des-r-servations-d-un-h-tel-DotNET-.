using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Entities;
using HotelReservation.Services.Models;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Alertes (nouvelle réservation, paiement, annulation, e-mail non envoyé...) : filtre, tri, pagination.</summary>
public partial class AlertesViewModel : PageBase
{
    public AlertesViewModel(Contexte contexte) : base(contexte)
    {
        Liste = new ListePaginee<Alerte>(new()
        {
            ["Date"] = a => a.Date,
            ["Type"] = a => Libelles.DeTypeAlerte(a.Type),
            ["Message"] = a => a.Message,
            ["EstLue"] = a => a.EstLue,
        }, triParDefaut: "Date", croissant: false, taillePage: 25);
    }

    public override string Titre => "Alertes";

    public ListePaginee<Alerte> Liste { get; }

    public IReadOnlyList<Option<string?>> Types { get; } =
    [
        new("Tous les types", null),
        .. new[]
        {
            TypesAlerte.NouvelleReservation, TypesAlerte.ReservationAnnulee, TypesAlerte.PaiementRecu, TypesAlerte.Remboursement,
            TypesAlerte.PaiementEchoue, TypesAlerte.EchecEmail, TypesAlerte.ArriveeClient, TypesAlerte.DepartClient,
        }.Select(t => new Option<string?>(Libelles.DeTypeAlerte(t), t)),
    ];

    [ObservableProperty] private bool _nonLuesSeulement;
    [ObservableProperty] private string? _type;
    [ObservableProperty] private string? _recherche;
    [ObservableProperty] private int _nombreNonLues;

    partial void OnNonLuesSeulementChanged(bool value) => _ = ChargerAsync();
    partial void OnTypeChanged(string? value) => Filtrer();
    partial void OnRechercheChanged(string? value) => Filtrer();

    public override Task ChargerAsync() => ExecuterAsync(async () =>
    {
        var (alertes, nonLues) = await Metier.ExecuterAsync(async s =>
            (await s.Alertes.ConsulterAlertesAsync(NonLuesSeulement, nombreMax: 500), await s.Alertes.CompterNonLuesAsync()));
        NombreNonLues = nonLues;
        Liste.Charger(alertes);
        Filtrer();
    });

    private void Filtrer()
    {
        var texte = Recherche?.Trim();
        Liste.Filtre = a => (Type is null || a.Type == Type)
                            && (string.IsNullOrEmpty(texte) || a.Message.Contains(texte, StringComparison.CurrentCultureIgnoreCase));
        Liste.Actualiser();
    }

    [RelayCommand]
    private async Task MarquerLue(Alerte? alerte)
    {
        if (alerte is null || alerte.EstLue)
            return;
        if (await ExecuterAsync(() => Metier.ExecuterAsync(s => s.Alertes.MarquerCommeLueAsync(alerte.Id))))
            await ChargerAsync();
    }

    [RelayCommand]
    private async Task ToutMarquerLu()
    {
        if (await ExecuterAsync(() => Metier.ExecuterAsync(s => s.Alertes.MarquerToutesCommeLuesAsync()),
                "Toutes les alertes ont été marquées comme lues."))
            await ChargerAsync();
    }
}
