using HotelReservation.BackOffice.Infrastructure;
using HotelReservation.BackOffice.Models;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.BackOffice.Controllers;

/// <summary>Types de chambres : consultation pour tous, modification réservée aux administrateurs.</summary>
public class TypesChambreController(ITypeChambreService types, IChambreService chambres) : ControleurBase
{
    public async Task<IActionResult> Index()
    {
        var listeChambres = await chambres.ListerChambresAsync();
        var lignes = (await types.ConsulterTypesAsync())
            .Select(t => new TypeChambreLigne(t, listeChambres.Count(c => c.TypeChambreId == t.Id)))
            .ToList();
        return View(lignes);
    }

    [Authorize(Policy = Securite.Administrateur)]
    [HttpGet]
    public IActionResult Creer() => View("Formulaire", new TypeChambreFormulaire { Capacite = 2 });

    [Authorize(Policy = Securite.Administrateur)]
    [HttpPost]
    public async Task<IActionResult> Creer(TypeChambreFormulaire modele)
    {
        if (ModelState.IsValid && await EssayerAsync(() => types.AjouterTypeAsync(modele.VersEntite())))
        {
            Succes($"Le type « {modele.Nom.Trim()} » a été créé.");
            return RedirectToAction(nameof(Index));
        }
        return View("Formulaire", modele);
    }

    [Authorize(Policy = Securite.Administrateur)]
    [HttpGet]
    public async Task<IActionResult> Modifier(int id)
    {
        var type = await types.ObtenirTypeAsync(id) ?? throw new EntiteIntrouvableException("Type de chambre", id);
        return View("Formulaire", TypeChambreFormulaire.Depuis(type));
    }

    [Authorize(Policy = Securite.Administrateur)]
    [HttpPost]
    public async Task<IActionResult> Modifier(int id, TypeChambreFormulaire modele)
    {
        modele.Id = id;
        if (ModelState.IsValid && await EssayerAsync(() => types.ModifierTypeAsync(modele.VersEntite())))
        {
            Succes($"Le type « {modele.Nom.Trim()} » a été modifié.");
            return RedirectToAction(nameof(Index));
        }
        return View("Formulaire", modele);
    }

    [Authorize(Policy = Securite.Administrateur)]
    [HttpPost]
    public async Task<IActionResult> Supprimer(int id)
    {
        await types.SupprimerTypeAsync(id); // une règle violée est affichée par ErreursMetierFilter
        Succes("Le type de chambre a été supprimé.");
        return RedirectToAction(nameof(Index));
    }
}
