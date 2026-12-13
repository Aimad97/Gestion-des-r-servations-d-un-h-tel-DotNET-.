using HotelReservation.Services.Interfaces;

namespace HotelReservation.Services.Implementations;

/// <summary>Hachage des mots de passe avec BCrypt (sel aléatoire inclus dans le hash).</summary>
/// <param name="facteurTravail">Coût de BCrypt : 11 par défaut (~0,1 s par hash). Plus haut = plus lent à casser.</param>
public class BCryptHachageMotDePasse(int facteurTravail = 11) : IHachageMotDePasse
{
    public string Hacher(string motDePasse) => BCrypt.Net.BCrypt.HashPassword(motDePasse, facteurTravail);

    public bool Verifier(string motDePasse, string hash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(motDePasse, hash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            // Hash absent ou corrompu en base : on refuse la connexion au lieu de planter.
            return false;
        }
    }
}
