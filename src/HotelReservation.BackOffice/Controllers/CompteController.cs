using HotelReservation.BackOffice.Infrastructure;
using HotelReservation.BackOffice.Models;
using HotelReservation.Services.Implementations;
using HotelReservation.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.BackOffice.Controllers;

/// <summary>Connexion, déconnexion et mot de passe du personnel.</summary>
public class CompteController(IUtilisateurService utilisateurs, ILimiteurConnexion limiteur, ILogger<CompteController> logger) : ControleurBase
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Connexion(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View(new ConnexionViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Connexion(ConnexionViewModel modele)
    {
        if (!ModelState.IsValid)
            return View(modele);

        var adresseIp = HttpContext.Connection.RemoteIpAddress?.ToString();
        if (!limiteur.Autoriser(modele.Email, adresseIp))
        {
            logger.LogWarning("Connexion bloquée après trop d'échecs pour {Email}.", modele.Email);
            ModelState.AddModelError(string.Empty, LimiteurConnexion.MessageBlocage);
            modele.MotDePasse = string.Empty;
            return View(modele);
        }

        var utilisateur = await utilisateurs.SeConnecterAsync(modele.Email, modele.MotDePasse);
        if (utilisateur is null)
        {
            logger.LogWarning("Échec de connexion au back office pour {Email}.", modele.Email);
            // Même message que l'e-mail existe ou non, pour ne pas révéler les comptes.
            ModelState.AddModelError(string.Empty, "Adresse e-mail ou mot de passe incorrect.");
            modele.MotDePasse = string.Empty;
            return View(modele);
        }
        limiteur.Reussite(modele.Email, adresseIp);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            Securite.CreerIdentite(utilisateur),
            new AuthenticationProperties { IsPersistent = modele.SeSouvenir });

        logger.LogInformation("Connexion de {Email} ({Role}).", utilisateur.Email, utilisateur.Role);
        return Url.IsLocalUrl(modele.ReturnUrl) ? LocalRedirect(modele.ReturnUrl) : RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Deconnexion()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Connexion));
    }

    [AllowAnonymous]
    public IActionResult AccesRefuse() => View();

    [HttpGet]
    public IActionResult MotDePasse() => View(new ChangerMotDePasseViewModel());

    [HttpPost]
    public async Task<IActionResult> MotDePasse(ChangerMotDePasseViewModel modele)
    {
        if (ModelState.IsValid
            && await EssayerAsync(() => utilisateurs.ModifierMotDePasseAsync(IdUtilisateur, modele.AncienMotDePasse, modele.NouveauMotDePasse)))
        {
            // Les autres appareils sont déconnectés ; celui-ci reçoit un nouveau cookie et reste connecté.
            var utilisateur = await utilisateurs.ObtenirUtilisateurAsync(IdUtilisateur);
            var connexion = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                Securite.CreerIdentite(utilisateur!),
                new AuthenticationProperties { IsPersistent = connexion.Properties?.IsPersistent ?? false });
            Succes("Votre mot de passe a été modifié. Vos autres appareils ont été déconnectés.");
            return RedirectToAction("Index", "Home");
        }
        return View(new ChangerMotDePasseViewModel());
    }
}
