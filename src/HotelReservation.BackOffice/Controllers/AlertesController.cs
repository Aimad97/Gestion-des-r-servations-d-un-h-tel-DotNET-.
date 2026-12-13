using HotelReservation.BackOffice.Infrastructure;
using HotelReservation.BackOffice.Models;
using HotelReservation.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.BackOffice.Controllers;

public class AlertesController(IAlerteService alertes) : ControleurBase
{
    public async Task<IActionResult> Index(bool nonLuesSeulement = false)
        => View(new AlertesIndexViewModel
        {
            NonLuesSeulement = nonLuesSeulement,
            Alertes = await alertes.ConsulterAlertesAsync(nonLuesSeulement, nombreMax: 200),
            NombreNonLues = await alertes.CompterNonLuesAsync(),
        });

    [HttpPost]
    public async Task<IActionResult> MarquerLue(int id, bool nonLuesSeulement)
    {
        await alertes.MarquerCommeLueAsync(id);
        return RedirectToAction(nameof(Index), new { nonLuesSeulement });
    }

    [HttpPost]
    public async Task<IActionResult> ToutMarquerLu()
    {
        await alertes.MarquerToutesCommeLuesAsync();
        Succes("Toutes les alertes ont été marquées comme lues.");
        return RedirectToAction(nameof(Index));
    }
}
