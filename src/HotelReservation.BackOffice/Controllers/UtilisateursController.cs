using HotelReservation.BackOffice.Infrastructure;
using HotelReservation.BackOffice.Models;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.BackOffice.Controllers;

/// <summary>Comptes du personnel : réservé aux administrateurs.</summary>
[Authorize(Policy = Securite.Administrateur)]
public class UtilisateursController(IUtilisateurService utilisateurs) : ControleurBase
{
    public async Task<IActionResult> Index() => View(await utilisateurs.ListerUtilisateursAsync());

    [HttpGet]
    public IActionResult Creer() => View("Formulaire", new UtilisateurFormulaire());

    [HttpPost]
    public async Task<IActionResult> Creer(UtilisateurFormulaire modele)
    {
        if (string.IsNullOrEmpty(modele.MotDePasse))
            ModelState.AddModelError(nameof(modele.MotDePasse), "Le mot de passe est obligatoire.");

        if (ModelState.IsValid && await EssayerAsync(() => utilisateurs.CreerUtilisateurAsync(
                new NouvelUtilisateur(modele.Nom, modele.Prenom, modele.Email, modele.MotDePasse!, modele.Role))))
        {
            Succes($"Le compte de {modele.Prenom.Trim()} {modele.Nom.Trim()} a été créé.");
            return RedirectToAction(nameof(Index));
        }
        modele.MotDePasse = null;
        return View("Formulaire", modele);
    }

    [HttpGet]
    public async Task<IActionResult> Modifier(int id)
    {
        var utilisateur = await utilisateurs.ObtenirUtilisateurAsync(id) ?? throw new EntiteIntrouvableException("Utilisateur", id);
        return View("Formulaire", UtilisateurFormulaire.Depuis(utilisateur));
    }

    [HttpPost]
    public async Task<IActionResult> Modifier(int id, UtilisateurFormulaire modele)
    {
        modele.Id = id;
        ModelState.Remove(nameof(modele.MotDePasse));
        if (ModelState.IsValid && await EssayerAsync(
                () => utilisateurs.ModifierCompteAsync(id, modele.Nom, modele.Prenom, modele.Email, modele.Role)))
        {
            Succes("Le compte a été modifié.");
            return RedirectToAction(nameof(Index));
        }
        return View("Formulaire", modele);
    }

    [HttpGet]
    public async Task<IActionResult> MotDePasse(int id)
    {
        var utilisateur = await utilisateurs.ObtenirUtilisateurAsync(id) ?? throw new EntiteIntrouvableException("Utilisateur", id);
        return View(new ReinitialiserMotDePasseViewModel { Id = id, NomComplet = $"{utilisateur.Prenom} {utilisateur.Nom}" });
    }

    [HttpPost]
    public async Task<IActionResult> MotDePasse(int id, ReinitialiserMotDePasseViewModel modele)
    {
        if (ModelState.IsValid && await EssayerAsync(() => utilisateurs.ReinitialiserMotDePasseAsync(id, modele.NouveauMotDePasse)))
        {
            Succes($"Le mot de passe de {modele.NomComplet} a été réinitialisé.");
            return RedirectToAction(nameof(Index));
        }
        modele.Id = id;
        modele.NouveauMotDePasse = string.Empty;
        return View(modele);
    }

    [HttpPost]
    public async Task<IActionResult> Supprimer(int id)
    {
        if (id == IdUtilisateur)
        {
            Erreur("Vous ne pouvez pas supprimer votre propre compte.");
            return RedirectToAction(nameof(Index));
        }
        await utilisateurs.SupprimerUtilisateurAsync(id);
        Succes("Le compte a été supprimé.");
        return RedirectToAction(nameof(Index));
    }
}
