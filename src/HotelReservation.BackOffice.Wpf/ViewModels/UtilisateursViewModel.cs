using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Models;
using Microsoft.Extensions.Logging;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Comptes du personnel (réservé aux administrateurs).</summary>
public partial class UtilisateursViewModel : PageBase
{
    public UtilisateursViewModel(Contexte contexte) : base(contexte)
    {
        Liste = new ListePaginee<Utilisateur>(new()
        {
            ["Nom"] = u => $"{u.Nom} {u.Prenom}",
            ["Email"] = u => u.Email,
            ["Role"] = u => (int)u.Role,
        }, triParDefaut: "Nom");
    }

    public override string Titre => "Personnel";

    public ListePaginee<Utilisateur> Liste { get; }

    public IReadOnlyList<Option<RoleUtilisateur?>> Roles { get; } =
        [new("Tous les rôles", null), .. Enum.GetValues<RoleUtilisateur>().Select(r => new Option<RoleUtilisateur?>(Libelles.De(r), r))];

    [ObservableProperty] private string? _recherche;
    [ObservableProperty] private RoleUtilisateur? _role;

    partial void OnRechercheChanged(string? value) => Filtrer();
    partial void OnRoleChanged(RoleUtilisateur? value) => Filtrer();

    public override async Task ChargerAsync()
    {
        if (!VerifierAdministrateur())
        {
            await Navigation.AllerAsync<TableauDeBordViewModel>(racine: true);
            return;
        }
        await ExecuterAsync(async () =>
        {
            Liste.Charger(await Metier.ExecuterAsync(s => s.Utilisateurs.ListerUtilisateursAsync()));
            Filtrer();
        });
    }

    private void Filtrer()
    {
        var texte = Recherche?.Trim();
        Liste.Filtre = u => (Role is null || u.Role == Role)
                            && (string.IsNullOrEmpty(texte) || $"{u.Prenom} {u.Nom} {u.Email}".Contains(texte, StringComparison.CurrentCultureIgnoreCase));
        Liste.Actualiser();
    }

    [RelayCommand]
    private async Task Nouveau()
    {
        if (!VerifierAdministrateur())
            return;
        var formulaire = new UtilisateurFormulaireViewModel(Metier);
        if (Dialogues.Ouvrir(formulaire))
        {
            Logger.LogInformation("{Utilisateur} a créé le compte {Email} ({Role}).", Session.Email, formulaire.Email, formulaire.Role);
            Notifications.Succes(formulaire.MessageSucces!);
            await ChargerAsync();
        }
    }

    [RelayCommand]
    private async Task Modifier(Utilisateur? utilisateur)
    {
        if (utilisateur is null || !VerifierAdministrateur())
            return;
        var formulaire = new UtilisateurFormulaireViewModel(Metier, utilisateur);
        if (Dialogues.Ouvrir(formulaire))
        {
            Logger.LogInformation("{Utilisateur} a modifié le compte {Email} ({Role}).", Session.Email, formulaire.Email, formulaire.Role);
            Notifications.Succes(formulaire.MessageSucces!);
            await ChargerAsync();
        }
    }

    [RelayCommand]
    private void ReinitialiserMotDePasse(Utilisateur? utilisateur)
    {
        if (utilisateur is null || !VerifierAdministrateur())
            return;
        var formulaire = new ReinitialiserMotDePasseViewModel(Metier, utilisateur);
        if (Dialogues.Ouvrir(formulaire))
        {
            Logger.LogInformation("{Utilisateur} a réinitialisé le mot de passe de {Email}.", Session.Email, utilisateur.Email);
            Notifications.Succes(formulaire.MessageSucces!);
        }
    }

    [RelayCommand]
    private async Task Supprimer(Utilisateur? utilisateur)
    {
        if (utilisateur is null || !VerifierAdministrateur())
            return;
        if (utilisateur.Id == Session.Id)
        {
            Notifications.Erreur("Vous ne pouvez pas supprimer votre propre compte.");
            return;
        }
        if (!Dialogues.Confirmer($"Supprimer le compte de {utilisateur.Prenom} {utilisateur.Nom} ?", "Supprimer le compte"))
            return;
        if (await ExecuterAsync(() => Metier.ExecuterAsync(s => s.Utilisateurs.SupprimerUtilisateurAsync(utilisateur.Id)), "Le compte a été supprimé."))
        {
            Logger.LogInformation("{Utilisateur} a supprimé le compte {Email}.", Session.Email, utilisateur.Email);
            await ChargerAsync();
        }
    }
}
