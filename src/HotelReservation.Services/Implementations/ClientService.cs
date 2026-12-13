using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Services.Implementations;

public class ClientService(HotelDbContext db, IHachageMotDePasse hachage, TimeProvider horloge) : IClientService
{
    public async Task<Client> CreerCompteAsync(InscriptionClient inscription)
    {
        var email = ValidationCompte.NormaliserEmail(inscription.Email);
        ValidationCompte.ValiderMotDePasse(inscription.MotDePasse);
        await VerifierEmailLibreAsync(email, idExclu: null);

        var client = new Client
        {
            Nom = ValidationCompte.Obligatoire(inscription.Nom, "Nom", 100),
            Prenom = ValidationCompte.Obligatoire(inscription.Prenom, "Prénom", 100),
            Email = email,
            Telephone = ValidationCompte.Facultatif(inscription.Telephone, "Téléphone", 20),
            MotDePasseHash = hachage.Hacher(inscription.MotDePasse),
            DateInscription = horloge.GetUtcNow().UtcDateTime,
        };
        db.Clients.Add(client);
        await db.SaveChangesAsync();
        return client;
    }

    public async Task<Client?> SeConnecterAsync(string email, string motDePasse)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(motDePasse))
            return null;

        var emailNormalise = email.Trim().ToLowerInvariant();
        var client = await db.Clients.FirstOrDefaultAsync(c => c.Email == emailNormalise);
        return client is not null && hachage.Verifier(motDePasse, client.MotDePasseHash) ? client : null;
    }

    public async Task<Client> ModifierProfilAsync(int clientId, string nom, string prenom, string email, string? telephone)
    {
        var client = await db.Clients.FindAsync(clientId)
            ?? throw new EntiteIntrouvableException("Client", clientId);

        var emailNormalise = ValidationCompte.NormaliserEmail(email);
        await VerifierEmailLibreAsync(emailNormalise, clientId);

        client.Nom = ValidationCompte.Obligatoire(nom, "Nom", 100);
        client.Prenom = ValidationCompte.Obligatoire(prenom, "Prénom", 100);
        client.Email = emailNormalise;
        client.Telephone = ValidationCompte.Facultatif(telephone, "Téléphone", 20);
        await db.SaveChangesAsync();
        return client;
    }

    public async Task ModifierMotDePasseAsync(int clientId, string ancienMotDePasse, string nouveauMotDePasse)
    {
        var client = await db.Clients.FindAsync(clientId)
            ?? throw new EntiteIntrouvableException("Client", clientId);
        if (!hachage.Verifier(ancienMotDePasse, client.MotDePasseHash))
            throw new RegleMetierException("L'ancien mot de passe est incorrect.");

        ValidationCompte.ValiderMotDePasse(nouveauMotDePasse);
        client.MotDePasseHash = hachage.Hacher(nouveauMotDePasse);
        await db.SaveChangesAsync();
    }

    public async Task<List<Reservation>> ConsulterReservationsAsync(int clientId)
    {
        await RequetesReservation.AnnulerExpireesAsync(db, horloge.GetUtcNow().UtcDateTime);
        return await db.Reservations.AsNoTracking()
            .Include(r => r.Chambre).ThenInclude(c => c.TypeChambre)
            .Include(r => r.Paiements)
            .Where(r => r.ClientId == clientId)
            .OrderByDescending(r => r.DateDebut).ThenByDescending(r => r.Id)
            .ToListAsync();
    }

    public Task<Client?> ObtenirClientAsync(int clientId)
        => db.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.Id == clientId);

    public Task<List<Client>> ListerClientsAsync(string? recherche = null)
    {
        var requete = db.Clients.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            // Chaque mot doit être trouvé : « Yassine Ait El Gazzar » et « Ait El Gazzar Yassine » donnent le même résultat.
            foreach (var mot in recherche.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries))
                requete = requete.Where(c =>
                    c.Nom.ToLower().Contains(mot) || c.Prenom.ToLower().Contains(mot) || c.Email.Contains(mot));
        }
        return requete.OrderBy(c => c.Nom).ThenBy(c => c.Prenom).ToListAsync();
    }

    public async Task SupprimerClientAsync(int clientId)
    {
        var client = await db.Clients.FindAsync(clientId)
            ?? throw new EntiteIntrouvableException("Client", clientId);
        if (await db.Reservations.AnyAsync(r => r.ClientId == clientId))
            throw new RegleMetierException("Ce client a des réservations et ne peut pas être supprimé.");

        db.Clients.Remove(client);
        await db.SaveChangesAsync();
    }

    private async Task VerifierEmailLibreAsync(string email, int? idExclu)
    {
        if (await db.Clients.AnyAsync(c => c.Email == email && (idExclu == null || c.Id != idExclu)))
            throw new RegleMetierException("Un compte existe déjà avec cette adresse e-mail.");
    }
}
