using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using Microsoft.Extensions.Logging;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Types de chambres : consultation pour tous, création/modification/suppression pour les administrateurs.</summary>
public partial class TypesChambreViewModel : PageBase
{
    public TypesChambreViewModel(Contexte contexte) : base(contexte)
    {
        Liste = new ListePaginee<LigneTypeChambre>(new()
        {
            [nameof(LigneTypeChambre.Nom)] = l => l.Nom,
            [nameof(LigneTypeChambre.Prix)] = l => l.Prix,
            [nameof(LigneTypeChambre.Capacite)] = l => l.Capacite,
            [nameof(LigneTypeChambre.NombreChambres)] = l => l.NombreChambres,
        }, triParDefaut: nameof(LigneTypeChambre.Prix));
    }

    public override string Titre => "Types de chambres";

    public ListePaginee<LigneTypeChambre> Liste { get; }

    [ObservableProperty] private string? _recherche;

    partial void OnRechercheChanged(string? value)
    {
        var texte = value?.Trim();
        Liste.Filtre = string.IsNullOrEmpty(texte)
            ? null
            : l => l.Nom.Contains(texte, StringComparison.CurrentCultureIgnoreCase) || (l.Description?.Contains(texte, StringComparison.CurrentCultureIgnoreCase) ?? false);
        Liste.Actualiser();
    }

    public override Task ChargerAsync() => ExecuterAsync(async () =>
    {
        var (types, chambres) = await Metier.ExecuterAsync(async s => (await s.TypesChambre.ConsulterTypesAsync(), await s.Chambres.ListerChambresAsync()));
        Liste.Charger(types.Select(t => new LigneTypeChambre(t, chambres.Count(c => c.TypeChambreId == t.Id))));
    });

    [RelayCommand]
    private async Task Nouveau()
    {
        if (!VerifierAdministrateur())
            return;
        var formulaire = new TypeChambreFormulaireViewModel(Metier);
        if (Dialogues.Ouvrir(formulaire))
        {
            Logger.LogInformation("{Utilisateur} a créé le type de chambre {Nom}.", Session.Email, formulaire.Nom);
            Notifications.Succes(formulaire.MessageSucces!);
            await ChargerAsync();
        }
    }

    [RelayCommand]
    private Task Importer() => ImporterAsync("types de chambres", (s, flux, nom) => s.Imports.ImporterTypesChambreAsync(flux, nom));

    [RelayCommand]
    private async Task Modifier(LigneTypeChambre? ligne)
    {
        if (ligne is null || !VerifierAdministrateur())
            return;
        var formulaire = new TypeChambreFormulaireViewModel(Metier, ligne.Type);
        if (Dialogues.Ouvrir(formulaire))
        {
            Logger.LogInformation("{Utilisateur} a modifié le type de chambre {Nom}.", Session.Email, formulaire.Nom);
            Notifications.Succes(formulaire.MessageSucces!);
            await ChargerAsync();
        }
    }

    [RelayCommand]
    private async Task Supprimer(LigneTypeChambre? ligne)
    {
        if (ligne is null || !VerifierAdministrateur())
            return;
        if (!Dialogues.Confirmer($"Supprimer le type « {ligne.Nom} » ?", "Supprimer le type de chambre"))
            return;
        if (await ExecuterAsync(() => Metier.ExecuterAsync(s => s.TypesChambre.SupprimerTypeAsync(ligne.Id)), "Le type de chambre a été supprimé."))
        {
            Logger.LogInformation("{Utilisateur} a supprimé le type de chambre {Nom}.", Session.Email, ligne.Nom);
            await ChargerAsync();
        }
    }
}
