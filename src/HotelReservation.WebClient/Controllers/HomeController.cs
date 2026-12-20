using System.Diagnostics;
using HotelReservation.Services.Interfaces;
using HotelReservation.WebClient.Infrastructure;
using HotelReservation.WebClient.Models;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.WebClient.Controllers;

public class HomeController(ITypeChambreService typesChambre, TimeProvider horloge) : ControleurBase
{
    public async Task<IActionResult> Index()
    {
        var demain = horloge.GetLocalNow().Date.AddDays(1);
        var types = (await typesChambre.ConsulterTypesAsync()).OrderBy(t => t.PrixParNuit).ToList();
        return View(new AccueilViewModel
        {
            Recherche = new RechercheViewModel { Arrivee = demain, Depart = demain.AddDays(2), Types = types },
            Types = types,
        });
    }

    /// <summary>Données personnelles et cookies.</summary>
    public IActionResult Privacy() => View();

    /// <summary>Pages d'erreur HTTP (404, 403...) affichées par UseStatusCodePagesWithReExecute.</summary>
    [Route("Home/Statut/{code:int}")]
    public IActionResult Statut(int code)
    {
        Response.StatusCode = code;
        ViewData["Message"] = code == StatusCodes.Status404NotFound ? "Cette page n'existe pas ou n'existe plus." : null;
        return View("Introuvable");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
