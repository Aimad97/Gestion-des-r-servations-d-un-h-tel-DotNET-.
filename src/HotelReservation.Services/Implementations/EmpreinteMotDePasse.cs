using System.Security.Cryptography;
using System.Text;

namespace HotelReservation.Services.Implementations;

/// <summary>
/// Empreinte du mot de passe gardée dans le cookie de connexion : quand le mot de passe change, elle ne correspond plus
/// et les autres appareils sont déconnectés.
/// </summary>
public static class EmpreinteMotDePasse
{
    public const string TypeClaim = "empreinte-mot-de-passe";

    public static string Calculer(string motDePasseHash)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(motDePasseHash)))[..32];
}
