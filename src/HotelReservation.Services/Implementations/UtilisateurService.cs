using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Services.Implementations;

public class UtilisateurService(HotelDbContext db, IHachageMotDePasse hachage) : IUtilisateurService
{
    public async Task<Utilisateur> CreerUtilisateurAsync(NouvelUtilisateur nouvelUtilisateur)
    {
        var email = ValidationCompte.NormaliserEmail(nouvelUtilisateur.Email);
        ValidationCompte.ValiderMotDePasse(nouvelUtilisateur.MotDePasse);
        await VerifierEmailLibreAsync(email, idExclu: null);

        var utilisateur = new Utilisateur
        {
            Nom = ValidationCompte.Obligatoire(nouvelUtilisateur.Nom, "Nom", 100),
            Prenom = ValidationCompte.Obligatoire(nouvelUtilisateur.Prenom, "Prénom", 100),
            Email = email,
            MotDePasseHash = hachage.Hacher(nouvelUtilisateur.MotDePasse),
            Role = nouvelUtilisateur.Role,
        };
        db.Utilisateurs.Add(utilisateur);
        await db.SaveChangesAsync();
        return utilisateur;
    }

    public async Task<Utilisateur?> SeConnecterAsync(string email, string motDePasse)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(motDePasse))
            return null;

        var emailNormalise = email.Trim().ToLowerInvariant();
        var utilisateur = await db.Utilisateurs.FirstOrDefaultAsync(u => u.Email == emailNormalise);
        return utilisateur is not null && hachage.Verifier(motDePasse, utilisateur.MotDePasseHash) ? utilisateur : null;
    }

    public async Task<Utilisateur> ModifierProfilAsync(int utilisateurId, string nom, string prenom, string email)
    {
        var utilisateur = await ChargerAsync(utilisateurId);
        var emailNormalise = ValidationCompte.NormaliserEmail(email);
        await VerifierEmailLibreAsync(emailNormalise, utilisateurId);

        utilisateur.Nom = ValidationCompte.Obligatoire(nom, "Nom", 100);
        utilisateur.Prenom = ValidationCompte.Obligatoire(prenom, "Prénom", 100);
        utilisateur.Email = emailNormalise;
        await db.SaveChangesAsync();
        return utilisateur;
    }

    public async Task<Utilisateur> ModifierRoleAsync(int utilisateurId, RoleUtilisateur role)
    {
        var utilisateur = await ChargerAsync(utilisateurId);
        if (utilisateur.Role == RoleUtilisateur.Administrateur && role != RoleUtilisateur.Administrateur)
            await VerifierPasDernierAdministrateurAsync();

        utilisateur.Role = role;
        await db.SaveChangesAsync();
        return utilisateur;
    }

    public async Task<Utilisateur> ModifierCompteAsync(int utilisateurId, string nom, string prenom, string email, RoleUtilisateur role)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await ModifierRoleAsync(utilisateurId, role);
        var utilisateur = await ModifierProfilAsync(utilisateurId, nom, prenom, email);
        await transaction.CommitAsync();
        return utilisateur;
    }

    public async Task ModifierMotDePasseAsync(int utilisateurId, string ancienMotDePasse, string nouveauMotDePasse)
    {
        var utilisateur = await ChargerAsync(utilisateurId);
        if (!hachage.Verifier(ancienMotDePasse, utilisateur.MotDePasseHash))
            throw new RegleMetierException("L'ancien mot de passe est incorrect.");

        ValidationCompte.ValiderMotDePasse(nouveauMotDePasse);
        utilisateur.MotDePasseHash = hachage.Hacher(nouveauMotDePasse);
        await db.SaveChangesAsync();
    }

    public async Task ReinitialiserMotDePasseAsync(int utilisateurId, string nouveauMotDePasse)
    {
        var utilisateur = await ChargerAsync(utilisateurId);
        ValidationCompte.ValiderMotDePasse(nouveauMotDePasse);
        utilisateur.MotDePasseHash = hachage.Hacher(nouveauMotDePasse);
        await db.SaveChangesAsync();
    }

    public Task<Utilisateur?> ObtenirUtilisateurAsync(int utilisateurId)
        => db.Utilisateurs.AsNoTracking().FirstOrDefaultAsync(u => u.Id == utilisateurId);

    public Task<List<Utilisateur>> ListerUtilisateursAsync()
        => db.Utilisateurs.AsNoTracking().OrderBy(u => u.Nom).ThenBy(u => u.Prenom).ToListAsync();

    public async Task SupprimerUtilisateurAsync(int utilisateurId)
    {
        var utilisateur = await ChargerAsync(utilisateurId);
        if (utilisateur.Role == RoleUtilisateur.Administrateur)
            await VerifierPasDernierAdministrateurAsync();

        // Les réservations suivies par cet employé sont conservées (EmployeId passe à null).
        db.Utilisateurs.Remove(utilisateur);
        await db.SaveChangesAsync();
    }

    private async Task<Utilisateur> ChargerAsync(int utilisateurId)
        => await db.Utilisateurs.FindAsync(utilisateurId)
            ?? throw new EntiteIntrouvableException("Utilisateur", utilisateurId);

    private async Task VerifierPasDernierAdministrateurAsync()
    {
        if (await db.Utilisateurs.CountAsync(u => u.Role == RoleUtilisateur.Administrateur) <= 1)
            throw new RegleMetierException("Il doit toujours rester au moins un administrateur.");
    }

    private async Task VerifierEmailLibreAsync(string email, int? idExclu)
    {
        if (await db.Utilisateurs.AnyAsync(u => u.Email == email && (idExclu == null || u.Id != idExclu)))
            throw new RegleMetierException("Un utilisateur existe déjà avec cette adresse e-mail.");
    }
}
