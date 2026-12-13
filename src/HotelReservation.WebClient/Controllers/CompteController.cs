using HotelReservation.Services.Implementations;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using HotelReservation.WebClient.Infrastructure;
using HotelReservation.WebClient.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.WebClient.Controllers;

/// <summary>Création de compte, connexion, profil et mot de passe du client.</summary>
public class CompteController(IClientService clients, ILimiteurConnexion limiteur, ILogger<CompteController> logger) : ControleurBase
{
    [HttpGet]
    public IActionResult Connexion(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirigerApresConnexion(returnUrl);
        return View(new ConnexionViewModel { ReturnUrl = returnUrl });
    }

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

        var client = await clients.SeConnecterAsync(modele.Email, modele.MotDePasse);
        if (client is null)
        {
            logger.LogWarning("Échec de connexion d'un client pour {Email}.", modele.Email);
            // Même message que l'e-mail existe ou non, pour ne pas révéler les comptes.
            ModelState.AddModelError(string.Empty, "Adresse e-mail ou mot de passe incorrect.");
            modele.MotDePasse = string.Empty;
            return View(modele);
        }
        limiteur.Reussite(modele.Email, adresseIp);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            SecuriteClient.CreerIdentite(client),
            new AuthenticationProperties { IsPersistent = modele.SeSouvenir });

        Succes($"Bonjour {client.Prenom}, vous êtes connecté.");
        return RedirigerApresConnexion(modele.ReturnUrl);
    }

    [HttpGet]
    public IActionResult Inscription(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirigerApresConnexion(returnUrl);
        return View(new InscriptionViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    public async Task<IActionResult> Inscription(InscriptionViewModel modele)
    {
        HotelReservation.Data.Entities.Client? client = null;
        if (ModelState.IsValid
            && await EssayerAsync(async () => client = await clients.CreerCompteAsync(
                new InscriptionClient(modele.Nom, modele.Prenom, modele.Email, modele.Telephone, modele.MotDePasse))))
        {
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, SecuriteClient.CreerIdentite(client!));
            logger.LogInformation("Nouveau compte client n°{Id}.", client!.Id);
            Succes($"Bienvenue {client.Prenom} ! Votre compte est créé.");
            return RedirigerApresConnexion(modele.ReturnUrl);
        }

        modele.MotDePasse = modele.Confirmation = string.Empty;
        return View(modele);
    }

    [HttpPost]
    public async Task<IActionResult> Deconnexion()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        Succes("Vous êtes déconnecté. À bientôt !");
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profil()
    {
        var client = await clients.ObtenirClientAsync(IdClient);
        if (client is null)
            return NotFound();
        return View(new ProfilViewModel
        {
            Prenom = client.Prenom,
            Nom = client.Nom,
            Email = client.Email,
            Telephone = client.Telephone,
            DateInscription = client.DateInscription,
        });
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Profil(ProfilViewModel modele)
    {
        if (ModelState.IsValid
            && await EssayerAsync(() => clients.ModifierProfilAsync(IdClient, modele.Nom, modele.Prenom, modele.Email, modele.Telephone)))
        {
            var client = await clients.ObtenirClientAsync(IdClient);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, SecuriteClient.CreerIdentite(client!));
            Succes("Vos informations ont été enregistrées.");
            return RedirectToAction(nameof(Profil));
        }
        modele.DateInscription = (await clients.ObtenirClientAsync(IdClient))?.DateInscription ?? default;
        return View(modele);
    }

    [Authorize]
    [HttpGet]
    public IActionResult MotDePasse() => View(new ChangerMotDePasseViewModel());

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> MotDePasse(ChangerMotDePasseViewModel modele)
    {
        if (ModelState.IsValid
            && await EssayerAsync(() => clients.ModifierMotDePasseAsync(IdClient, modele.AncienMotDePasse, modele.NouveauMotDePasse)))
        {
            // Les autres appareils sont déconnectés ; celui-ci reçoit un nouveau cookie et reste connecté.
            var client = await clients.ObtenirClientAsync(IdClient);
            var connexion = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                SecuriteClient.CreerIdentite(client!),
                new AuthenticationProperties { IsPersistent = connexion.Properties?.IsPersistent ?? false });
            Succes("Votre mot de passe a été modifié. Vos autres appareils ont été déconnectés.");
            return RedirectToAction(nameof(Profil));
        }
        return View(new ChangerMotDePasseViewModel());
    }

    private IActionResult RedirigerApresConnexion(string? returnUrl)
        => Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Reservations");
}
