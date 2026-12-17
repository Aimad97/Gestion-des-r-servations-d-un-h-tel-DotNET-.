using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Models;
using Microsoft.Extensions.Logging;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>
/// Chambres : la réception consulte et peut mettre une chambre hors service (ménage, panne) ;
/// création, modification et suppression sont réservées aux administrateurs.
/// </summary>
public partial class ChambresViewModel : PageBase
{
    public ChambresViewModel(Contexte contexte) : base(contexte)
    {
        Liste = new ListePaginee<LigneChambre>(new()
        {
            [nameof(LigneChambre.Numero)] = l => l.NumeroTri,
            [nameof(LigneChambre.Etage)] = l => l.Etage,
            [nameof(LigneChambre.Type)] = l => l.Type,
            [nameof(LigneChambre.Prix)] = l => l.Prix,
            [nameof(LigneChambre.Etat)] = l => l.EstDisponible,
            [nameof(LigneChambre.CeSoir)] = l => l.CeSoir,
        }, triParDefaut: nameof(LigneChambre.Numero));
    }

    public override string Titre => "Chambres";

    public ListePaginee<LigneChambre> Liste { get; }

    [ObservableProperty] private List<Option<int?>> _types = [];

    public IReadOnlyList<Option<string?>> Etats { get; } =
    [
        new("Tous les états", null), new("En service", "service"), new("Hors service", "hors"), new("Libres ce soir", "libre"), new("Occupées ce soir", "occupee"),
    ];

    [ObservableProperty] private int? _typeChambreId;
    [ObservableProperty] private string? _etat;
    [ObservableProperty] private string? _recherche;

    partial void OnTypeChambreIdChanged(int? value) => _ = ChargerAsync();
    partial void OnEtatChanged(string? value) => Filtrer();
    partial void OnRechercheChanged(string? value) => Filtrer();

    public override Task ChargerAsync() => ExecuterAsync(async () =>
    {
        var aujourdhui = Aujourdhui;
        var (chambres, enCours, types) = await Metier.ExecuterAsync(async s => (
            await s.Chambres.ListerChambresAsync(TypeChambreId),
            await s.Reservations.RechercherReservationsAsync(new FiltreReservations(Du: aujourdhui.AddDays(1), Au: aujourdhui)),
            await s.TypesChambre.ConsulterTypesAsync()));
        var occupees = enCours
            .Where(r => r.Statut is StatutReservation.EnAttente or StatutReservation.Confirmee && r.DateDebut <= aujourdhui && aujourdhui < r.DateFin)
            .Select(r => r.ChambreId)
            .ToHashSet();
        if (Types.Count == 0)
            Types = [new("Tous les types", null), .. types.Select(t => new Option<int?>(t.Nom, t.Id))];
        Liste.Charger(chambres.Select(c => new LigneChambre(c, occupees.Contains(c.Id))));
        Filtrer();
    });

    private void Filtrer()
    {
        var texte = Recherche?.Trim();
        Liste.Filtre = l => (string.IsNullOrEmpty(texte) || l.Numero.Contains(texte, StringComparison.CurrentCultureIgnoreCase))
                            && Etat switch
                            {
                                "service" => l.EstDisponible,
                                "hors" => !l.EstDisponible,
                                "libre" => l.EstDisponible && !l.OccupeeCeSoir,
                                "occupee" => l.OccupeeCeSoir,
                                _ => true,
                            };
        Liste.Actualiser();
    }

    [RelayCommand]
    private Task Ouvrir(LigneChambre? ligne)
        => ligne is null ? Task.CompletedTask : Navigation.AllerAsync<ChambreDetailsViewModel>(p => p.Id = ligne.Id);

    [RelayCommand]
    private async Task Nouvelle()
    {
        if (!VerifierAdministrateur())
            return;
        var formulaire = new ChambreFormulaireViewModel(Metier);
        await formulaire.PreparerAsync();
        if (Dialogues.Ouvrir(formulaire))
        {
            Logger.LogInformation("{Utilisateur} a créé la chambre {Numero}.", Session.Email, formulaire.Numero);
            Notifications.Succes(formulaire.MessageSucces!);
            await ChargerAsync();
        }
    }

    [RelayCommand]
    private async Task Modifier(LigneChambre? ligne)
    {
        if (ligne is null || !VerifierAdministrateur())
            return;
        var formulaire = new ChambreFormulaireViewModel(Metier, ligne.Chambre);
        await formulaire.PreparerAsync();
        if (Dialogues.Ouvrir(formulaire))
        {
            Logger.LogInformation("{Utilisateur} a modifié la chambre {Numero}.", Session.Email, formulaire.Numero);
            Notifications.Succes(formulaire.MessageSucces!);
            await ChargerAsync();
        }
    }

    /// <summary>Met la chambre en service ou hors service (accessible à toute la réception).</summary>
    [RelayCommand]
    private async Task BasculerService(LigneChambre? ligne)
    {
        if (ligne is null)
            return;
        var message = await ChambreOutils.BasculerServiceAsync(this, Metier, ligne.Chambre);
        if (message is not null)
        {
            Logger.LogInformation("{Utilisateur} a changé l'état de la chambre {Numero}.", Session.Email, ligne.Numero);
            Notifications.Succes(message);
            await ChargerAsync();
        }
    }

    [RelayCommand]
    private async Task Supprimer(LigneChambre? ligne)
    {
        if (ligne is null || !VerifierAdministrateur())
            return;
        if (!Dialogues.Confirmer($"Supprimer la chambre {ligne.Numero} ?", "Supprimer la chambre"))
            return;
        if (await ExecuterAsync(() => Metier.ExecuterAsync(s => s.Chambres.SupprimerChambreAsync(ligne.Id)), "La chambre a été supprimée."))
        {
            Logger.LogInformation("{Utilisateur} a supprimé la chambre {Numero}.", Session.Email, ligne.Numero);
            await ChargerAsync();
        }
    }
}

/// <summary>Action partagée entre la liste et la fiche d'une chambre.</summary>
internal static class ChambreOutils
{
    /// <summary>Change l'état de la chambre et renvoie le message à afficher (null en cas d'erreur).</summary>
    public static async Task<string?> BasculerServiceAsync(PageBase page, Metier metier, HotelReservation.Data.Entities.Chambre chambre)
    {
        var enService = !chambre.EstDisponible;
        string? message = null;
        await page.ExecuterPublicAsync(async () =>
        {
            var sejours = await metier.ExecuterAsync(async s =>
            {
                await s.Chambres.ModifierDisponibiliteAsync(chambre.Id, enService);
                return enService ? 0 : await s.Chambres.CompterSejoursPrevusAsync(chambre.Id);
            });
            message = $"La chambre {chambre.Numero} est maintenant {(enService ? "en service" : "hors service")}."
                      + (sejours > 0 ? $" Attention : {sejours} réservation(s) en cours ou à venir dans cette chambre. Pensez à changer ces clients de chambre." : string.Empty);
        });
        return message;
    }
}
