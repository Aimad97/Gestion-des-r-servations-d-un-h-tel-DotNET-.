using System.Security.Claims;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Implementations;
using HotelReservation.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace HotelReservation.BackOffice.Infrastructure;

/// <summary>Rôles et règles d'accès du back office.</summary>
public static class Securite
{
    /// <summary>Politique réservée aux administrateurs (types de chambres, chambres, comptes du personnel...).</summary>
    public const string Administrateur = nameof(RoleUtilisateur.Administrateur);

    public static ClaimsPrincipal CreerIdentite(Utilisateur utilisateur)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, utilisateur.Id.ToString()),
            new(ClaimTypes.Name, $"{utilisateur.Prenom} {utilisateur.Nom}"),
            new(ClaimTypes.Email, utilisateur.Email),
            new(EmpreinteMotDePasse.TypeClaim, EmpreinteMotDePasse.Calculer(utilisateur.MotDePasseHash)),
            new(ClaimTypes.Role, utilisateur.Role.ToString()),
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    public static int? IdUtilisateur(this ClaimsPrincipal principal)
        => int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static bool EstAdministrateur(this ClaimsPrincipal principal) => principal.IsInRole(Administrateur);

    /// <summary>
    /// À chaque requête, vérifie que le compte existe encore et met à jour nom, e-mail et rôle :
    /// un compte supprimé est déconnecté, un changement de rôle s'applique immédiatement.
    /// </summary>
    public static async Task ValiderCookieAsync(CookieValidatePrincipalContext contexte)
    {
        var id = contexte.Principal?.IdUtilisateur();
        var service = contexte.HttpContext.RequestServices.GetRequiredService<IUtilisateurService>();
        var utilisateur = id is int idUtilisateur ? await service.ObtenirUtilisateurAsync(idUtilisateur) : null;

        // Compte supprimé, ou mot de passe changé depuis cette connexion : on déconnecte.
        if (utilisateur is null
            || contexte.Principal!.FindFirstValue(EmpreinteMotDePasse.TypeClaim) != EmpreinteMotDePasse.Calculer(utilisateur.MotDePasseHash))
        {
            contexte.RejectPrincipal();
            await contexte.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }

        var principal = contexte.Principal!;
        if (principal.FindFirstValue(ClaimTypes.Role) != utilisateur.Role.ToString()
            || principal.FindFirstValue(ClaimTypes.Email) != utilisateur.Email
            || principal.Identity?.Name != $"{utilisateur.Prenom} {utilisateur.Nom}")
        {
            contexte.ReplacePrincipal(CreerIdentite(utilisateur));
            contexte.ShouldRenew = true;
        }
    }
}
