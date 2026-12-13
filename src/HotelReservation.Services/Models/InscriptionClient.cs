namespace HotelReservation.Services.Models;

/// <summary>Formulaire « Créer un compte » du site client.</summary>
public record InscriptionClient(
    string Nom,
    string Prenom,
    string Email,
    string? Telephone,
    string MotDePasse);
