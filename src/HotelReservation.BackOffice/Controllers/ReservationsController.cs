using HotelReservation.BackOffice.Infrastructure;
using HotelReservation.BackOffice.Models;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Implementations;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HotelReservation.BackOffice.Controllers;

/// <summary>
/// Gestion des réservations par la réception : recherche, création au guichet, modification, confirmation,
/// annulation, arrivée (check-in), départ (check-out), paiements et bon de réservation.
/// </summary>
public class ReservationsController(
    IReservationService reservations,
    IChambreService chambres,
    ITypeChambreService types,
    IClientService clients,
    IPaiementService paiements,
    ITableauDeBordService tableauDeBord,
    IDocumentPdfService documents,
    IExportExcelService exports,
    TimeProvider horloge) : ControleurBase
{
    private DateTime Aujourdhui => horloge.GetLocalNow().Date;

    public async Task<IActionResult> Index(ReservationsIndexViewModel modele)
    {
        modele.Reservations = (await reservations.RechercherReservationsAsync(modele.VersFiltre())).Select(Ligne).ToList();
        return View(modele);
    }

    /// <summary>Export Excel avec les mêmes filtres que la liste.</summary>
    public async Task<IActionResult> Exporter(ReservationsIndexViewModel modele)
        => File(await exports.ExporterReservationsAsync(modele.VersFiltre()),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"reservations-{Aujourdhui:yyyy-MM-dd}.xlsx");

    public async Task<IActionResult> Details(int id)
    {
        var reservation = await reservations.ConsulterReservationAsync(id) ?? throw new EntiteIntrouvableException("Réservation", id);
        var ligne = Ligne(reservation);
        return View(new ReservationDetailsViewModel
        {
            Reservation = reservation,
            PrixTotal = ligne.PrixTotal,
            Paye = ligne.Paye,
            Reste = ligne.Reste,
            NombreNuits = CalculSejour.NombreNuits(reservation.DateDebut, reservation.DateFin),
            Aujourdhui = Aujourdhui,
            NouveauPaiement = new NouveauPaiementViewModel { ReservationId = id, Montant = ligne.Reste > 0 ? ligne.Reste : null },
        });
    }

    // ----- Création au guichet -----

    /// <summary>Étape 1 : client, dates et critères ; étape 2 (Rechercher = vrai) : liste des chambres libres.</summary>
    [HttpGet]
    public async Task<IActionResult> Nouvelle(NouvelleReservationViewModel modele)
    {
        if (!modele.Rechercher)
        {
            ModelState.Clear();
            modele.DateDebut ??= Aujourdhui;
            modele.DateFin ??= Aujourdhui.AddDays(1);
        }
        else if (ModelState.IsValid)
        {
            await EssayerAsync(async () => modele.ChambresLibres = await chambres.RechercherChambresDisponiblesAsync(
                new CritereRechercheChambres(modele.DateDebut!.Value, modele.DateFin!.Value, modele.TypeChambreId, modele.NombrePersonnes, Tri: modele.Tri)));
        }
        await RemplirListesAsync(modele);
        return View(modele);
    }

    [HttpPost]
    public async Task<IActionResult> Creer(NouvelleReservationViewModel modele)
    {
        if (modele.ChambreId is null)
            ModelState.AddModelError(string.Empty, "Choisissez une chambre.");

        Reservation? reservation = null;
        if (ModelState.IsValid && await EssayerAsync(async () => reservation = await reservations.CreerReservationAsync(
                new DemandeReservation(modele.ClientId!.Value, modele.ChambreId!.Value, modele.DateDebut!.Value, modele.DateFin!.Value, IdUtilisateur))))
        {
            Succes($"Réservation n°{reservation!.Id} créée. Enregistrez un paiement ou confirmez-la.");
            return RedirectToAction(nameof(Details), new { id = reservation.Id });
        }

        modele.Rechercher = true;
        await EssayerAsync(async () => modele.ChambresLibres = await chambres.RechercherChambresDisponiblesAsync(
            new CritereRechercheChambres(modele.DateDebut ?? Aujourdhui, modele.DateFin ?? Aujourdhui.AddDays(1), modele.TypeChambreId, modele.NombrePersonnes, Tri: modele.Tri)));
        await RemplirListesAsync(modele);
        return View(nameof(Nouvelle), modele);
    }

    // ----- Modification -----

    [HttpGet]
    public async Task<IActionResult> Modifier(int id)
    {
        var reservation = await reservations.ConsulterReservationAsync(id) ?? throw new EntiteIntrouvableException("Réservation", id);
        var modele = new ModifierReservationViewModel
        {
            Id = id, DateDebut = reservation.DateDebut, DateFin = reservation.DateFin, ChambreId = reservation.ChambreId, Reservation = reservation,
        };
        modele.Chambres = await ListeChambresAsync(modele.ChambreId);
        return View(modele);
    }

    [HttpPost]
    public async Task<IActionResult> Modifier(int id, ModifierReservationViewModel modele)
    {
        var dejaRembourse = await TotalRembourseAsync(id);
        Reservation? modifiee = null;
        if (ModelState.IsValid && await EssayerAsync(async () =>
                modifiee = await reservations.ModifierReservationAsync(id, modele.DateDebut!.Value, modele.DateFin!.Value, modele.ChambreId)))
        {
            var aRembourser = CalculSejour.TotalRembourse(modifiee!) - dejaRembourse;
            Succes($"Réservation n°{id} modifiée."
                   + (aRembourser > 0 ? $" Le séjour coûte moins cher : {Affichage.Prix(aRembourser)} à rembourser au client." : string.Empty));
            return RedirectToAction(nameof(Details), new { id });
        }
        modele.Id = id;
        modele.Reservation = await reservations.ConsulterReservationAsync(id) ?? throw new EntiteIntrouvableException("Réservation", id);
        modele.Chambres = await ListeChambresAsync(modele.ChambreId);
        return View(modele);
    }

    // ----- Cycle de vie -----

    [HttpPost]
    public async Task<IActionResult> Confirmer(int id)
    {
        await reservations.ConfirmerReservationAsync(id, IdUtilisateur);
        Succes($"Réservation n°{id} confirmée. Le QR code a été généré et l'e-mail de confirmation envoyé au client.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Annuler(int id)
    {
        var dejaRembourse = await TotalRembourseAsync(id);
        var reservation = await reservations.AnnulerReservationAsync(id);
        var rembourse = CalculSejour.TotalRembourse(reservation) - dejaRembourse;
        Succes(rembourse > 0
            ? $"Réservation n°{id} annulée. Montant à rembourser au client : {Affichage.Prix(rembourse)}."
            : $"Réservation n°{id} annulée.");
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Check-in : enregistre l'arrivée du client.</summary>
    [HttpPost]
    public async Task<IActionResult> Arrivee(int id)
    {
        var reservation = await reservations.EnregistrerArriveeAsync(id, IdUtilisateur);
        var reste = await paiements.CalculerSoldeRestantAsync(id);
        Succes($"Arrivée enregistrée : {reservation.Client.Prenom} {reservation.Client.Nom}, chambre {reservation.Chambre.Numero}."
               + (reste > 0 ? $" Attention : il reste {Affichage.Prix(reste)} à encaisser." : string.Empty));
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Check-out : clôture le séjour. Le solde doit être réglé avant le départ.</summary>
    [HttpPost]
    public async Task<IActionResult> Depart(int id)
    {
        var reste = await paiements.CalculerSoldeRestantAsync(id);
        if (reste > 0)
        {
            Erreur($"Le client doit encore {Affichage.Prix(reste)} : enregistrez le paiement avant de clôturer le séjour.");
            return RedirectToAction(nameof(Details), new { id });
        }
        await reservations.TerminerReservationAsync(id);
        Succes($"Départ enregistré : le séjour n°{id} est terminé.");
        return RedirectToAction(nameof(Details), new { id });
    }

    // ----- Paiements -----

    [HttpPost]
    public async Task<IActionResult> Payer(NouveauPaiementViewModel paiement)
    {
        var id = paiement.ReservationId;
        if (!ModelState.IsValid)
        {
            Erreur(string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
            return RedirectToAction(nameof(Details), new { id });
        }

        var enregistre = await paiements.EnregistrerPaiementAsync(
            id, paiement.Montant!.Value, paiement.Mode, paiement.Recu ? StatutPaiement.Paye : StatutPaiement.EnAttente);
        var reservation = await reservations.ConsulterReservationAsync(id);
        Succes($"Paiement de {Affichage.Prix(enregistre.Montant)} enregistré ({Libelles.De(enregistre.Statut).ToLowerInvariant()})."
               + (reservation?.Statut == StatutReservation.Confirmee && paiement.Recu ? " La réservation est confirmée." : string.Empty));
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Bon de réservation PDF avec le QR code.</summary>
    public async Task<IActionResult> Bon(int id)
        => File(await documents.GenererBonReservationAsync(id), "application/pdf", $"bon-reservation-{id:D6}.pdf");

    // ----- Réception (QR code) -----

    /// <summary>Retrouve une réservation en scannant son QR code (un lecteur de code-barres « tape » le texte) ou avec son numéro.</summary>
    public async Task<IActionResult> Reception(string? code)
    {
        if (!string.IsNullOrWhiteSpace(code))
        {
            var trouvee = await reservations.TrouverParCodeAsync(code);
            if (trouvee is not null)
                return RedirectToAction(nameof(Details), new { id = trouvee.Id });
            Erreur("Aucune réservation ne correspond à ce QR code ou à ce numéro.");
        }
        return View(new ReceptionViewModel { Code = code, Recherche = !string.IsNullOrWhiteSpace(code), TableauDeBord = await tableauDeBord.ObtenirTableauDeBordAsync(1) });
    }

    private async Task<decimal> TotalRembourseAsync(int id)
        => CalculSejour.TotalRembourse(
            await reservations.ConsulterReservationAsync(id) ?? throw new EntiteIntrouvableException("Réservation", id));

    private LigneReservation Ligne(Reservation r)
        => new(r,
            CalculSejour.CalculerPrixTotal(r),
            r.Paiements.Where(p => p.Statut == StatutPaiement.Paye).Sum(p => p.Montant));

    private async Task RemplirListesAsync(NouvelleReservationViewModel modele)
    {
        modele.Clients = (await clients.ListerClientsAsync())
            .Select(c => new SelectListItem($"{c.Nom} {c.Prenom} — {c.Email}", c.Id.ToString(), c.Id == modele.ClientId))
            .ToList();
        modele.Types = (await types.ConsulterTypesAsync())
            .Select(t => new SelectListItem($"{t.Nom} ({t.Capacite} pers.)", t.Id.ToString(), t.Id == modele.TypeChambreId))
            .ToList();
    }

    private async Task<IEnumerable<SelectListItem>> ListeChambresAsync(int? selection)
        => (await chambres.ListerChambresAsync())
            .Where(c => c.EstDisponible || c.Id == selection)
            .Select(c => new SelectListItem($"{c.Numero} — {c.TypeChambre.Nom}, {Affichage.Prix(c.TypeChambre.PrixParNuit)} / nuit", c.Id.ToString(), c.Id == selection))
            .ToList();
}
