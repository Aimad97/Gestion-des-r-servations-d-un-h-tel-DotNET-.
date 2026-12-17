using CommunityToolkit.Mvvm.ComponentModel;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Implementations;
using HotelReservation.Services.Models;

namespace HotelReservation.BackOffice.Wpf.Infrastructure;

/// <summary>
/// Employé connecté au back-office. Remplace le cookie d'authentification de la version web :
/// les écrans lisent ici le rôle (Administrateur ou Réceptionniste) pour afficher ou bloquer les actions.
/// </summary>
public partial class SessionUtilisateur : ObservableObject
{
    private string? _empreinteMotDePasse;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstConnecte), nameof(EstAdministrateur), nameof(NomComplet), nameof(Initiales), nameof(LibelleRole), nameof(Email))]
    private Utilisateur? _utilisateur;

    /// <summary>Déclenché à la déconnexion, avec la raison à afficher (ou null pour une déconnexion volontaire).</summary>
    public event Action<string?>? Deconnecte;

    public bool EstConnecte => Utilisateur is not null;
    public int Id => Utilisateur?.Id ?? throw new InvalidOperationException("Aucun utilisateur connecté.");
    public bool EstAdministrateur => Utilisateur?.Role == RoleUtilisateur.Administrateur;
    public string NomComplet => Utilisateur is null ? string.Empty : $"{Utilisateur.Prenom} {Utilisateur.Nom}";
    public string Email => Utilisateur?.Email ?? string.Empty;
    public string LibelleRole => Utilisateur is null ? string.Empty : Libelles.De(Utilisateur.Role);
    public string Initiales => Affichage.Initiales(NomComplet);

    public void Ouvrir(Utilisateur utilisateur)
    {
        _empreinteMotDePasse = EmpreinteMotDePasse.Calculer(utilisateur.MotDePasseHash);
        Utilisateur = utilisateur;
    }

    public void Fermer(string? raison = null)
    {
        if (Utilisateur is null)
            return;
        Utilisateur = null;
        _empreinteMotDePasse = null;
        Deconnecte?.Invoke(raison);
    }

    /// <summary>
    /// Relit le compte en base (à chaque changement d'écran) : un compte supprimé ou dont le mot de passe a été
    /// changé ailleurs est déconnecté, un changement de nom ou de rôle s'applique tout de suite.
    /// </summary>
    public async Task<bool> VerifierAsync(Metier metier)
    {
        if (Utilisateur is null)
            return false;
        var compte = await metier.ExecuterAsync(s => s.Utilisateurs.ObtenirUtilisateurAsync(Utilisateur.Id));
        if (compte is null || EmpreinteMotDePasse.Calculer(compte.MotDePasseHash) != _empreinteMotDePasse)
        {
            Fermer("Votre compte a été supprimé ou son mot de passe a changé : reconnectez-vous.");
            return false;
        }
        if (compte.Role != Utilisateur.Role || compte.Nom != Utilisateur.Nom || compte.Prenom != Utilisateur.Prenom || compte.Email != Utilisateur.Email)
            Utilisateur = compte;
        return true;
    }

    /// <summary>Après un changement de mot de passe sur ce poste : la session reste ouverte.</summary>
    public void MettreAJour(Utilisateur utilisateur) => Ouvrir(utilisateur);
}
