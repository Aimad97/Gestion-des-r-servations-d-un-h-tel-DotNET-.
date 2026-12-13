namespace HotelReservation.Services.Interfaces;

/// <summary>Bloque temporairement la connexion après trop de mots de passe faux.</summary>
public interface ILimiteurConnexion
{
    /// <summary>
    /// À appeler avant de vérifier le mot de passe : compte la tentative et renvoie faux si la connexion est bloquée.
    /// </summary>
    bool Autoriser(string email, string? adresseIp);

    /// <summary>Remet le compteur à zéro après une connexion réussie.</summary>
    void Reussite(string email, string? adresseIp);
}
