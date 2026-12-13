using HotelReservation.Services.Interfaces;

namespace HotelReservation.Services.Implementations;

/// <summary>
/// Compte les tentatives en mémoire, par e-mail et adresse IP : quelqu'un qui se trompe exprès sur le compte
/// d'un autre ne l'empêche pas de se connecter depuis son propre poste. Le compteur repart à zéro au redémarrage du site.
/// </summary>
public class LimiteurConnexion(TimeProvider horloge) : ILimiteurConnexion
{
    public const int TentativesMax = 5;
    public static readonly TimeSpan DureeBlocage = TimeSpan.FromMinutes(15);

    /// <summary>Message identique que le compte existe ou non.</summary>
    public const string MessageBlocage = "Trop de tentatives de connexion. Réessayez dans 15 minutes.";

    private readonly Dictionary<(string, string), (int Nombre, DateTimeOffset Fin)> _tentatives = [];
    private readonly Lock _verrou = new();

    public bool Autoriser(string email, string? adresseIp)
    {
        var maintenant = horloge.GetUtcNow();
        lock (_verrou)
        {
            foreach (var perimee in _tentatives.Where(t => t.Value.Fin <= maintenant).Select(t => t.Key).ToList())
                _tentatives.Remove(perimee);

            var cle = Cle(email, adresseIp);
            var nombre = _tentatives.TryGetValue(cle, out var actuelle) ? actuelle.Nombre : 0;
            if (nombre >= TentativesMax)
                return false;

            _tentatives[cle] = (nombre + 1, maintenant + DureeBlocage);
            return true;
        }
    }

    public void Reussite(string email, string? adresseIp)
    {
        lock (_verrou)
            _tentatives.Remove(Cle(email, adresseIp));
    }

    private static (string, string) Cle(string email, string? adresseIp)
        => (email.Trim().ToLowerInvariant(), adresseIp ?? string.Empty);
}
