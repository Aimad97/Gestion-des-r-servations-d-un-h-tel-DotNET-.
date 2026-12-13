using HotelReservation.Data.Entities;
using HotelReservation.Services.Models;

namespace HotelReservation.Services.Interfaces;

public interface IClientService
{
    /// <summary>Inscription depuis le site : e-mail unique, mot de passe haché avec BCrypt.</summary>
    Task<Client> CreerCompteAsync(InscriptionClient inscription);

    /// <summary>Renvoie le client si l'e-mail et le mot de passe sont corrects, sinon null.</summary>
    Task<Client?> SeConnecterAsync(string email, string motDePasse);

    Task<Client> ModifierProfilAsync(int clientId, string nom, string prenom, string email, string? telephone);
    Task ModifierMotDePasseAsync(int clientId, string ancienMotDePasse, string nouveauMotDePasse);

    /// <summary>Réservations du client, les plus récentes d'abord.</summary>
    Task<List<Reservation>> ConsulterReservationsAsync(int clientId);

    Task<Client?> ObtenirClientAsync(int clientId);

    /// <summary>Liste des clients pour le back office, filtrée sur le nom, le prénom ou l'e-mail.</summary>
    Task<List<Client>> ListerClientsAsync(string? recherche = null);

    Task SupprimerClientAsync(int clientId);
}
