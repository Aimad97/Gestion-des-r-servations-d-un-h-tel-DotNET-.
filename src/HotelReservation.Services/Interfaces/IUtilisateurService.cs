using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Models;

namespace HotelReservation.Services.Interfaces;

/// <summary>Comptes du personnel (administrateurs et employés) du back office.</summary>
public interface IUtilisateurService
{
    Task<Utilisateur> CreerUtilisateurAsync(NouvelUtilisateur nouvelUtilisateur);

    /// <summary>Renvoie l'utilisateur si l'e-mail et le mot de passe sont corrects, sinon null.</summary>
    Task<Utilisateur?> SeConnecterAsync(string email, string motDePasse);

    Task<Utilisateur> ModifierProfilAsync(int utilisateurId, string nom, string prenom, string email);

    /// <summary>Changement de rôle par un administrateur ; le dernier administrateur ne peut pas être rétrogradé.</summary>
    Task<Utilisateur> ModifierRoleAsync(int utilisateurId, RoleUtilisateur role);

    /// <summary>Profil et rôle en une seule fois : si l'un des deux est refusé, rien n'est enregistré.</summary>
    Task<Utilisateur> ModifierCompteAsync(int utilisateurId, string nom, string prenom, string email, RoleUtilisateur role);

    Task ModifierMotDePasseAsync(int utilisateurId, string ancienMotDePasse, string nouveauMotDePasse);

    /// <summary>Un administrateur définit un nouveau mot de passe sans connaître l'ancien.</summary>
    Task ReinitialiserMotDePasseAsync(int utilisateurId, string nouveauMotDePasse);

    Task<Utilisateur?> ObtenirUtilisateurAsync(int utilisateurId);
    Task<List<Utilisateur>> ListerUtilisateursAsync();

    /// <summary>Supprime un compte ; le dernier administrateur ne peut pas être supprimé.</summary>
    Task SupprimerUtilisateurAsync(int utilisateurId);
}
