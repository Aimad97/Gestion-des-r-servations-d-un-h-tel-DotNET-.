using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using HotelReservation.WebClient.Infrastructure;
using HotelReservation.WebClient.Models;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.WebClient.Controllers;

/// <summary>Catalogue des chambres et recherche des disponibilités (accessible sans compte).</summary>
public class ChambresController(ITypeChambreService typesChambre, IChambreService chambres) : ControleurBase
{
    /// <summary>« Nos chambres » : les types de chambres avec leur prix et leur capacité.</summary>
    public async Task<IActionResult> Index()
        => View((await typesChambre.ConsulterTypesAsync()).OrderBy(t => t.PrixParNuit).ToList());

    /// <summary>« Rechercher » : types de chambres libres sur la période, filtrés et triés.</summary>
    [HttpGet]
    public async Task<IActionResult> Recherche(RechercheViewModel modele)
    {
        modele.Types = (await typesChambre.ConsulterTypesAsync()).OrderBy(t => t.PrixParNuit).ToList();

        // Première visite de la page, sans dates : on affiche seulement le formulaire.
        if (modele.Arrivee is null && modele.Depart is null)
        {
            ModelState.Clear();
            return View(modele);
        }

        var maxPersonnes = modele.Types.Count > 0 ? modele.Types.Max(t => t.Capacite) : 0;
        if (maxPersonnes > 0 && modele.Personnes > maxPersonnes)
            ModelState.AddModelError(string.Empty, $"Nos chambres accueillent au maximum {Affichage.Personnes(maxPersonnes)}.");

        if (!ModelState.IsValid)
            return View(modele);

        try
        {
            modele.Offres = await RechercherOffresAsync(chambres, modele.Arrivee!.Value, modele.Depart!.Value, modele.Personnes,
                modele.TypeChambreId, modele.PrixMax, modele.Tri);
            modele.NombreNuits = (modele.Depart.Value.Date - modele.Arrivee.Value.Date).Days;
            modele.RechercheEffectuee = true;
        }
        catch (RegleMetierException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        return View(modele);
    }

    /// <summary>
    /// Regroupe les chambres libres par type : le client choisit un type de chambre, le numéro de chambre
    /// est attribué automatiquement au moment de la réservation.
    /// </summary>
    internal static async Task<List<OffreChambre>> RechercherOffresAsync(
        IChambreService chambres, DateTime arrivee, DateTime depart, int personnes,
        int? typeChambreId = null, decimal? prixMax = null, TriChambres tri = TriChambres.PrixCroissant)
    {
        var libres = await chambres.RechercherChambresDisponiblesAsync(
            new CritereRechercheChambres(arrivee, depart, typeChambreId, personnes, prixMax, tri));

        return libres
            .GroupBy(c => c.Chambre.TypeChambreId)
            .Select(g => new OffreChambre(g.First().Chambre.TypeChambre, g.Count(), g.First().NombreNuits, g.First().PrixTotal))
            .ToList();
    }
}
