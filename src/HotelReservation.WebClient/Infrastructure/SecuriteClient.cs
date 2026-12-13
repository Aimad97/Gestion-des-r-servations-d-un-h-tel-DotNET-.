using System.Security.Claims;
using HotelReservation.Data.Entities;
using HotelReservation.Services.Implementations;
using HotelReservation.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace HotelReservation.WebClient.Infrastructure;

/// <summary>Identité du client connecté sur le site.</summary>
public static class SecuriteClient
{
    public static ClaimsPrincipal CreerIdentite(Client client)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, client.Id.ToString()),
            new(ClaimTypes.Name, $"{client.Prenom} {client.Nom}"),
            new(ClaimTypes.GivenName, client.Prenom),
            new(ClaimTypes.Email, client.Email),
            new(EmpreinteMotDePasse.TypeClaim, EmpreinteMotDePasse.Calculer(client.MotDePasseHash)),
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    public static int? IdClient(this ClaimsPrincipal principal)
        => int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static string Prenom(this ClaimsPrincipal principal)
        => principal.FindFirstValue(ClaimTypes.GivenName) ?? principal.Identity?.Name ?? string.Empty;

    /// <summary>
    /// À chaque requête, vérifie que le compte existe encore (un client supprimé depuis le back office est déconnecté)
    /// et met à jour le nom et l'e-mail affichés après une modification du profil.
    /// </summary>
    public static async Task ValiderCookieAsync(CookieValidatePrincipalContext contexte)
    {
        var id = contexte.Principal?.IdClient();
        var service = contexte.HttpContext.RequestServices.GetRequiredService<IClientService>();
        var client = id is int idClient ? await service.ObtenirClientAsync(idClient) : null;

        // Compte supprimé, ou mot de passe changé depuis cette connexion : on déconnecte.
        if (client is null
            || contexte.Principal!.FindFirstValue(EmpreinteMotDePasse.TypeClaim) != EmpreinteMotDePasse.Calculer(client.MotDePasseHash))
        {
            contexte.RejectPrincipal();
            await contexte.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }

        var principal = contexte.Principal!;
        if (principal.FindFirstValue(ClaimTypes.Email) != client.Email
            || principal.Identity?.Name != $"{client.Prenom} {client.Nom}")
        {
            contexte.ReplacePrincipal(CreerIdentite(client));
            contexte.ShouldRenew = true;
        }
    }
}
