using System.Diagnostics;
using HotelReservation.BackOffice.Infrastructure;
using HotelReservation.BackOffice.Models;
using HotelReservation.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.BackOffice.Controllers;

public class HomeController(ITableauDeBordService tableauDeBord) : ControleurBase
{
    /// <summary>Tableau de bord : occupation, arrivées et départs du jour, réservations en attente.</summary>
    public async Task<IActionResult> Index() => View(await tableauDeBord.ObtenirTableauDeBordAsync(joursAVenir: 14));

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
        => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

    /// <summary>Pages d'erreur HTTP (404...).</summary>
    [AllowAnonymous]
    [Route("Home/Statut/{code:int}")]
    public IActionResult Statut(int code)
    {
        Response.StatusCode = code;
        ViewData["Message"] = code == 404 ? "La page demandée n'existe pas." : $"Erreur {code}.";
        return View("Introuvable");
    }
}
