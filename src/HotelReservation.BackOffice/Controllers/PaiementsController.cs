using HotelReservation.BackOffice.Infrastructure;
using HotelReservation.BackOffice.Models;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.BackOffice.Controllers;

public class PaiementsController(
    IPaiementService paiements,
    IDocumentPdfService documents,
    IExportExcelService exports,
    TimeProvider horloge) : ControleurBase
{
    public async Task<IActionResult> Index(PaiementsIndexViewModel modele)
    {
        IEnumerable<HotelReservation.Data.Entities.Paiement> liste = await paiements.ListerPaiementsAsync();
        if (modele.Statut is StatutPaiement statut)
            liste = liste.Where(p => p.Statut == statut);
        if (modele.Du is DateTime du)
            liste = liste.Where(p => DateTime.SpecifyKind(p.DatePaiement, DateTimeKind.Utc).ToLocalTime().Date >= du.Date);
        if (modele.Au is DateTime au)
            liste = liste.Where(p => DateTime.SpecifyKind(p.DatePaiement, DateTimeKind.Utc).ToLocalTime().Date <= au.Date);

        modele.Paiements = liste.ToList();
        modele.TotalEncaisse = modele.Paiements.Where(p => p.Statut == StatutPaiement.Paye).Sum(p => p.Montant);
        return View(modele);
    }

    public async Task<IActionResult> Exporter(DateTime? du, DateTime? au)
        => File(await exports.ExporterPaiementsAsync(du, au),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"paiements-{horloge.GetLocalNow():yyyy-MM-dd}.xlsx");

    /// <summary>Reçu PDF d'un paiement réussi.</summary>
    public async Task<IActionResult> Recu(int id)
        => File(await documents.GenererRecuPaiementAsync(id), "application/pdf", $"recu-paiement-{id:D6}.pdf");

    /// <summary>Virement reçu : le paiement en attente passe à « Payé ».</summary>
    [HttpPost]
    public async Task<IActionResult> Valider(int id, string? retour)
    {
        var paiement = await paiements.ValiderPaiementAsync(id);
        Succes($"Paiement de {Affichage.Prix(paiement.Montant)} validé.");
        return Retour(retour);
    }

    [HttpPost]
    public async Task<IActionResult> Echec(int id, string? retour)
    {
        var paiement = await paiements.MarquerPaiementEchoueAsync(id);
        Erreur($"Paiement de {Affichage.Prix(paiement.Montant)} marqué comme échoué.");
        return Retour(retour);
    }

    private IActionResult Retour(string? retour) => Url.IsLocalUrl(retour) ? LocalRedirect(retour) : RedirectToAction(nameof(Index));
}
