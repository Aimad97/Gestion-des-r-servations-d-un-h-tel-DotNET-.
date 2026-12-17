using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Entities;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Un administrateur définit un nouveau mot de passe pour un employé.</summary>
public partial class ReinitialiserMotDePasseViewModel(Metier metier, Utilisateur utilisateur) : FormulaireBase(metier)
{
    public override string Titre => "Réinitialiser le mot de passe";
    public string NomComplet => $"{utilisateur.Prenom} {utilisateur.Nom}";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Saisissez le nouveau mot de passe.")]
    private string _nouveauMotDePasse = string.Empty;

    protected override async Task EnregistrerAsync()
    {
        await Metier.ExecuterAsync(s => s.Utilisateurs.ReinitialiserMotDePasseAsync(utilisateur.Id, NouveauMotDePasse));
        MessageSucces = $"Le mot de passe de {NomComplet} a été réinitialisé.";
    }
}

/// <summary>L'employé connecté change son propre mot de passe.</summary>
public partial class ChangerMotDePasseViewModel(Metier metier, SessionUtilisateur session) : FormulaireBase(metier)
{
    public override string Titre => "Changer mon mot de passe";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Saisissez votre mot de passe actuel.")]
    private string _ancienMotDePasse = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Saisissez le nouveau mot de passe.")]
    private string _nouveauMotDePasse = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Confirmez le nouveau mot de passe.")]
    private string _confirmation = string.Empty;

    protected override string? Verifier()
        => NouveauMotDePasse != Confirmation ? "Les deux mots de passe ne correspondent pas." : null;

    protected override async Task EnregistrerAsync()
    {
        var compte = await Metier.ExecuterAsync(async s =>
        {
            await s.Utilisateurs.ModifierMotDePasseAsync(session.Id, AncienMotDePasse, NouveauMotDePasse);
            return await s.Utilisateurs.ObtenirUtilisateurAsync(session.Id);
        });
        // La session de ce poste reste ouverte avec la nouvelle empreinte du mot de passe.
        if (compte is not null)
            session.MettreAJour(compte);
        MessageSucces = "Votre mot de passe a été modifié.";
    }
}
