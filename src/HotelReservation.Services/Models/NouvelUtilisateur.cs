using HotelReservation.Data.Enums;

namespace HotelReservation.Services.Models;

/// <summary>Compte du personnel créé par un administrateur dans le back office.</summary>
public record NouvelUtilisateur(
    string Nom,
    string Prenom,
    string Email,
    string MotDePasse,
    RoleUtilisateur Role = RoleUtilisateur.Employe);
