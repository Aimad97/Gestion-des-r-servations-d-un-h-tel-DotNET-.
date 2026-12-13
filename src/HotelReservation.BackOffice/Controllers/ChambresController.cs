using HotelReservation.BackOffice.Infrastructure;
using HotelReservation.BackOffice.Models;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HotelReservation.BackOffice.Controllers;

/// <summary>
/// Chambres : la réception consulte et peut mettre une chambre hors service (ménage, panne) ;
/// la création, la modification et la suppression sont réservées aux administrateurs.
/// </summary>
public class ChambresController(
    IChambreService chambres,
    ITypeChambreService types,
    IReservationService reservations,
    TimeProvider horloge) : ControleurBase
{
    public async Task<IActionResult> Index(int? typeChambreId)
    {
        var aujourdhui = horloge.GetLocalNow().Date;
        var enCours = await reservations.RechercherReservationsAsync(new FiltreReservations(Du: aujourdhui.AddDays(1), Au: aujourdhui));
        return View(new ChambresIndexViewModel
        {
            TypeChambreId = typeChambreId,
            Chambres = await chambres.ListerChambresAsync(typeChambreId),
            Occupees = enCours
                .Where(r => r.Statut is StatutReservation.EnAttente or StatutReservation.Confirmee && r.DateDebut <= aujourdhui && aujourdhui < r.DateFin)
                .Select(r => r.ChambreId)
                .ToHashSet(),
            Types = await ListeTypesAsync(typeChambreId),
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var chambre = await chambres.ConsulterDetailsAsync(id) ?? throw new EntiteIntrouvableException("Chambre", id);
        ViewBag.Reservations = await reservations.RechercherReservationsAsync(new FiltreReservations(ChambreId: id));
        return View(chambre);
    }

    [Authorize(Policy = Securite.Administrateur)]
    [HttpGet]
    public async Task<IActionResult> Creer()
        => View("Formulaire", new ChambreFormulaire { Etage = 1, Types = await ListeTypesAsync(null) });

    [Authorize(Policy = Securite.Administrateur)]
    [HttpPost]
    public async Task<IActionResult> Creer(ChambreFormulaire modele)
    {
        if (ModelState.IsValid && await EssayerAsync(() => chambres.AjouterChambreAsync(modele.VersEntite())))
        {
            Succes($"La chambre {modele.Numero.Trim()} a été créée.");
            return RedirectToAction(nameof(Index));
        }
        modele.Types = await ListeTypesAsync(modele.TypeChambreId);
        return View("Formulaire", modele);
    }

    [Authorize(Policy = Securite.Administrateur)]
    [HttpGet]
    public async Task<IActionResult> Modifier(int id)
    {
        var chambre = await chambres.ConsulterDetailsAsync(id) ?? throw new EntiteIntrouvableException("Chambre", id);
        var modele = ChambreFormulaire.Depuis(chambre);
        modele.Types = await ListeTypesAsync(chambre.TypeChambreId);
        return View("Formulaire", modele);
    }

    [Authorize(Policy = Securite.Administrateur)]
    [HttpPost]
    public async Task<IActionResult> Modifier(int id, ChambreFormulaire modele)
    {
        modele.Id = id;
        if (ModelState.IsValid && await EssayerAsync(() => chambres.ModifierChambreAsync(modele.VersEntite())))
        {
            Succes($"La chambre {modele.Numero.Trim()} a été modifiée." + await AvertissementHorsServiceAsync(id));
            return RedirectToAction(nameof(Index));
        }
        modele.Types = await ListeTypesAsync(modele.TypeChambreId);
        return View("Formulaire", modele);
    }

    /// <summary>Met la chambre en service ou hors service.</summary>
    [HttpPost]
    public async Task<IActionResult> Disponibilite(int id, bool estDisponible, string? retour)
    {
        await chambres.ModifierDisponibiliteAsync(id, estDisponible);
        var chambre = await chambres.ConsulterDetailsAsync(id);
        Succes($"La chambre {chambre?.Numero} est maintenant {(estDisponible ? "en service" : "hors service")}." + await AvertissementHorsServiceAsync(id));
        return Url.IsLocalUrl(retour) ? LocalRedirect(retour) : RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = Securite.Administrateur)]
    [HttpPost]
    public async Task<IActionResult> Supprimer(int id)
    {
        await chambres.SupprimerChambreAsync(id);
        Succes("La chambre a été supprimée.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Prévient qu'une chambre hors service a encore des clients prévus (texte vide sinon).</summary>
    private async Task<string> AvertissementHorsServiceAsync(int id)
    {
        if ((await chambres.ConsulterDetailsAsync(id))?.EstDisponible != false)
            return string.Empty;
        var nombre = await chambres.CompterSejoursPrevusAsync(id);
        return nombre == 0
            ? string.Empty
            : $" Attention : {nombre} réservation(s) en cours ou à venir dans cette chambre. Pensez à changer ces clients de chambre.";
    }

    private async Task<IEnumerable<SelectListItem>> ListeTypesAsync(int? selection)
        => (await types.ConsulterTypesAsync())
            .Select(t => new SelectListItem($"{t.Nom} — {Affichage.Prix(t.PrixParNuit)} / nuit, {t.Capacite} pers.", t.Id.ToString(), t.Id == selection))
            .ToList();
}
