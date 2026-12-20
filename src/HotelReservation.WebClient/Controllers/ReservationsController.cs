using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Implementations;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using HotelReservation.WebClient.Infrastructure;
using HotelReservation.WebClient.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.WebClient.Controllers;

/// <summary>Réserver, payer, consulter et annuler ses réservations (client connecté).</summary>
[Authorize]
public class ReservationsController(
    IReservationService reservations,
    IPaiementService paiements,
    IClientService clients,
    IChambreService chambres,
    ITypeChambreService typesChambre,
    IDocumentPdfService documents,
    IQrCodeService qrCodes,
    TimeProvider horloge,
    ILogger<ReservationsController> logger) : ControleurBase
{
    private DateTime Aujourdhui => horloge.GetLocalNow().Date;

    /// <summary>« Mes réservations ».</summary>
    public async Task<IActionResult> Index()
        => View(await clients.ConsulterReservationsAsync(IdClient));

    /// <summary>Récapitulatif du séjour choisi dans la recherche, avant de réserver.</summary>
    [HttpGet]
    public async Task<IActionResult> Nouvelle(int typeChambreId, DateTime? arrivee, DateTime? depart, int personnes = 1)
    {
        var modele = new NouvelleReservationViewModel { TypeChambreId = typeChambreId, Arrivee = arrivee, Depart = depart, Personnes = personnes };
        return await AfficherRecapitulatifAsync(modele) ?? View(modele);
    }

    [HttpPost]
    public async Task<IActionResult> Nouvelle(NouvelleReservationViewModel modele)
    {
        if (!modele.AccepteConditions)
            ModelState.AddModelError(nameof(modele.AccepteConditions), "Vous devez accepter les conditions pour réserver.");
        if (!ModelState.IsValid)
            return await AfficherRecapitulatifAsync(modele) ?? View(modele);

        var libres = await chambres.RechercherChambresDisponiblesAsync(new CritereRechercheChambres(
            modele.Arrivee!.Value, modele.Depart!.Value, modele.TypeChambreId, modele.Personnes, Tri: TriChambres.Numero));

        // Une autre personne peut réserver la même chambre au même moment : on essaie alors la suivante du même type.
        foreach (var libre in libres)
        {
            try
            {
                var reservation = await reservations.CreerReservationAsync(
                    new DemandeReservation(IdClient, libre.Chambre.Id, modele.Arrivee.Value, modele.Depart.Value, EnLigne: true));
                logger.LogInformation("Réservation en ligne n°{Id} créée par le client n°{Client}.", reservation.Id, IdClient);
                return RedirectToAction(nameof(Paiement), new { id = reservation.Id });
            }
            catch (LimiteReservationsException ex)
            {
                // Ce n'est pas une question de chambre : inutile d'essayer les suivantes.
                Erreur(ex.Message);
                return RedirectToAction(nameof(Index));
            }
            catch (RegleMetierException ex)
            {
                logger.LogInformation("Chambre {Chambre} prise entre-temps : {Message}", libre.Chambre.Numero, ex.Message);
            }
        }

        Erreur("Désolé, il n'y a plus de chambre de ce type libre à ces dates. Essayez d'autres dates ou un autre type de chambre.");
        return RedirectToAction("Recherche", "Chambres", new { arrivee = Champ(modele.Arrivee), depart = Champ(modele.Depart), personnes = modele.Personnes });
    }

    public async Task<IActionResult> Details(int id)
    {
        var reservation = await ChargerReservationDuClientAsync(id);
        var prixTotal = await reservations.CalculerPrixTotalAsync(id);
        var solde = reservation.Statut == StatutReservation.Annulee ? 0 : await paiements.CalculerSoldeRestantAsync(id);

        return View(new DetailsReservationViewModel
        {
            Reservation = reservation,
            NombreNuits = (reservation.DateFin - reservation.DateDebut).Days,
            PrixTotal = prixTotal,
            SoldeRestant = solde,
            PeutPayer = PeutPayer(reservation, solde),
            PeutAnnuler = PeutAnnuler(reservation),
            PeutTelechargerBon = reservation.Statut is StatutReservation.Confirmee or StatutReservation.Terminee,
        });
    }

    /// <summary>Page de règlement : carte bancaire (paiement simulé) ou règlement à l'arrivée.</summary>
    [HttpGet]
    public async Task<IActionResult> Paiement(int id)
    {
        var modele = new PaiementViewModel { ReservationId = id };
        return await PreparerPaiementAsync(modele) ?? View(modele);
    }

    [HttpPost]
    public async Task<IActionResult> Paiement(PaiementViewModel modele)
    {
        var redirection = await PreparerPaiementAsync(modele);
        if (redirection is not null)
            return redirection;

        if (modele.Mode == ModeReglement.SurPlace)
        {
            await reservations.ChoisirReglementSurPlaceAsync(modele.ReservationId, IdClient);
            Succes("Votre réservation est enregistrée. Vous réglerez à la réception ; l'hôtel vous enverra la confirmation par e-mail.");
            return RedirectToAction(nameof(Details), new { id = modele.ReservationId });
        }

        ValiderCarte(modele);
        if (!ModelState.IsValid)
        {
            OublierCarte(modele);
            return View(modele);
        }

        // Paiement simulé : la carte a été contrôlée puis oubliée. On enregistre le paiement du solde,
        // ce qui confirme automatiquement la réservation (QR code + e-mail de confirmation).
        var carte = PaiementEnLigne.Masquer(modele.NumeroCarte);
        OublierCarte(modele);
        if (!await EssayerAsync(() => paiements.EnregistrerPaiementAsync(modele.ReservationId, modele.SoldeRestant, ModePaiement.CarteBancaire)))
            // Double clic : le premier envoi a déjà tout payé, on montre la réservation au lieu d'une erreur.
            return await PreparerPaiementAsync(modele) ?? View(modele);

        Succes($"Paiement de {Affichage.Prix(modele.SoldeRestant)} accepté (carte {carte}). Votre réservation est confirmée : "
               + "présentez le QR code ou le bon de réservation à votre arrivée.");
        return RedirectToAction(nameof(Details), new { id = modele.ReservationId });
    }

    [HttpPost]
    public async Task<IActionResult> Annuler(int id)
    {
        var dejaRembourse = CalculSejour.TotalRembourse(await ChargerReservationDuClientAsync(id));
        // Le service vérifie que la réservation appartient au client et que le séjour n'a pas commencé.
        var reservation = await reservations.AnnulerReservationAsync(id, IdClient);
        var rembourse = CalculSejour.TotalRembourse(reservation) - dejaRembourse;
        Succes(rembourse > 0
            ? $"Votre réservation est annulée. {Affichage.Prix(rembourse)} vous seront remboursés."
            : "Votre réservation est annulée.");
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Bon de réservation PDF avec le QR code (réservation confirmée).</summary>
    public async Task<IActionResult> Bon(int id)
    {
        var reservation = await ChargerReservationDuClientAsync(id);
        var pdf = await documents.GenererBonReservationAsync(id);
        return File(pdf, "application/pdf", $"bon-reservation-{Affichage.Numero(reservation)}.pdf");
    }

    /// <summary>Reçu PDF d'un paiement de la réservation.</summary>
    public async Task<IActionResult> Recu(int id, int paiementId)
    {
        var reservation = await ChargerReservationDuClientAsync(id);
        if (reservation.Paiements.All(p => p.Id != paiementId))
            throw new EntiteIntrouvableException("Paiement", paiementId);
        var pdf = await documents.GenererRecuPaiementAsync(paiementId);
        return File(pdf, "application/pdf", $"recu-paiement-{paiementId}.pdf");
    }

    /// <summary>Image du QR code à présenter à la réception.</summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> QrCode(int id)
    {
        var reservation = await ChargerReservationDuClientAsync(id);
        if (string.IsNullOrEmpty(reservation.QrCodeData) || reservation.Statut == StatutReservation.Annulee)
            return NotFound();
        return File(qrCodes.GenererPng(reservation.QrCodeData, 8), "image/png");
    }

    /// <summary>
    /// Réservation du client connecté. Celle d'un autre client est traitée comme introuvable,
    /// pour ne pas révéler qu'elle existe.
    /// </summary>
    private async Task<Reservation> ChargerReservationDuClientAsync(int id)
    {
        var reservation = await reservations.ConsulterReservationAsync(id);
        if (reservation is null || reservation.ClientId != IdClient)
            throw new EntiteIntrouvableException("Réservation", id);
        return reservation;
    }

    /// <summary>Complète le récapitulatif ; renvoie une redirection si le séjour n'est plus réservable.</summary>
    private async Task<IActionResult?> AfficherRecapitulatifAsync(NouvelleReservationViewModel modele)
    {
        var type = await typesChambre.ObtenirTypeAsync(modele.TypeChambreId);
        if (type is null)
            throw new EntiteIntrouvableException("Type de chambre", modele.TypeChambreId);
        modele.Type = type;

        if (modele.Arrivee is null || modele.Depart is null)
        {
            Erreur("Choisissez vos dates de séjour.");
            return RedirectToAction("Recherche", "Chambres", new { typeChambreId = type.Id, personnes = modele.Personnes });
        }

        if (modele.Personnes > type.Capacite)
        {
            Erreur($"La chambre « {type.Nom} » accueille au maximum {Affichage.Personnes(type.Capacite)}. Choisissez une chambre plus grande.");
            return RedirectToAction("Recherche", "Chambres", new
            {
                arrivee = Champ(modele.Arrivee), depart = Champ(modele.Depart), personnes = modele.Personnes,
            });
        }

        try
        {
            var offre = (await ChambresController.RechercherOffresAsync(
                chambres, modele.Arrivee.Value, modele.Depart.Value, modele.Personnes, type.Id)).FirstOrDefault();
            if (offre is null)
            {
                Erreur($"Plus aucune chambre « {type.Nom} » n'est libre pour {Affichage.Personnes(modele.Personnes)} à ces dates.");
                return RedirectToAction("Recherche", "Chambres", new
                {
                    arrivee = Champ(modele.Arrivee), depart = Champ(modele.Depart), personnes = modele.Personnes,
                });
            }
            modele.NombreNuits = offre.NombreNuits;
            modele.PrixTotal = offre.PrixTotal;
            modele.ChambresLibres = offre.ChambresLibres;
            return null;
        }
        catch (RegleMetierException ex)
        {
            Erreur(ex.Message);
            return RedirectToAction("Recherche", "Chambres", new { personnes = modele.Personnes });
        }
    }

    /// <summary>Charge la réservation et le reste à payer ; renvoie une redirection s'il n'y a rien à payer.</summary>
    private async Task<IActionResult?> PreparerPaiementAsync(PaiementViewModel modele)
    {
        var reservation = await ChargerReservationDuClientAsync(modele.ReservationId);
        modele.Reservation = reservation;
        modele.PrixTotal = await reservations.CalculerPrixTotalAsync(reservation.Id);
        // Un virement saisi à la réception et pas encore reçu compte déjà : on ne fait payer que le reste.
        var enCours = reservation.Paiements.Where(p => p.Statut == StatutPaiement.EnAttente).Sum(p => p.Montant);
        modele.SoldeRestant = reservation.Statut == StatutReservation.Annulee
            ? 0
            : Math.Max(await paiements.CalculerSoldeRestantAsync(reservation.Id) - enCours, 0);

        if (!PeutPayer(reservation, modele.SoldeRestant))
        {
            if (reservation.Statut != StatutReservation.Annulee && modele.SoldeRestant == 0)
                Succes("Il n'y a rien à régler en ligne pour cette réservation.");
            return RedirectToAction(nameof(Details), new { id = reservation.Id });
        }
        return null;
    }

    private void ValiderCarte(PaiementViewModel modele)
    {
        if (string.IsNullOrWhiteSpace(modele.Titulaire))
            ModelState.AddModelError(nameof(modele.Titulaire), "Saisissez le nom du titulaire de la carte.");
        if (!PaiementEnLigne.NumeroCarteValide(modele.NumeroCarte))
            ModelState.AddModelError(nameof(modele.NumeroCarte), "Le numéro de carte n'est pas valide.");
        if (!PaiementEnLigne.ExpirationValide(modele.Expiration, Aujourdhui))
            ModelState.AddModelError(nameof(modele.Expiration), "La date d'expiration n'est pas valide ou la carte est expirée.");
        if (!PaiementEnLigne.CryptogrammeValide(modele.Cryptogramme))
            ModelState.AddModelError(nameof(modele.Cryptogramme), "Le cryptogramme comporte 3 ou 4 chiffres.");
    }

    /// <summary>
    /// Le numéro et le cryptogramme ne sont jamais renvoyés dans la page : on les retire du modèle et des valeurs
    /// saisies que les champs réafficheraient (ModelState), en gardant leurs messages d'erreur.
    /// </summary>
    private void OublierCarte(PaiementViewModel modele)
    {
        modele.NumeroCarte = modele.Cryptogramme = null;
        foreach (var champ in new[] { nameof(modele.NumeroCarte), nameof(modele.Cryptogramme) })
            if (ModelState.TryGetValue(champ, out var etat))
            {
                etat.RawValue = null;
                etat.AttemptedValue = null;
            }
    }

    private static bool PeutPayer(Reservation reservation, decimal solde)
        => reservation.Statut is StatutReservation.EnAttente or StatutReservation.Confirmee && solde > 0;

    private bool PeutAnnuler(Reservation reservation)
        => reservation.Statut is StatutReservation.EnAttente or StatutReservation.Confirmee && reservation.DateDebut > Aujourdhui
            && reservation.DateArrivee is null;

    private static string? Champ(DateTime? date) => Affichage.PourChampDate(date);
}
