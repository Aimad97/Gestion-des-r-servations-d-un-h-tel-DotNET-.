using ClosedXML.Excel;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Models;
using HotelReservation.Services.Tests.Outils;

namespace HotelReservation.Services.Tests;

/// <summary>QR code, reçus et bons PDF, exports Excel.</summary>
public class DocumentsTests : BaseDeTest
{
    private async Task<int> ReservationPayeeAsync()
    {
        var chambre = await AjouterChambreAsync("101", await AjouterTypeAsync(prixParNuit: 100m));
        var client = await AjouterClientAsync();
        var reservation = await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(1), Jour(3)));
        await Paiements.EnregistrerPaiementAsync(reservation.Id, 50m, ModePaiement.Especes);
        await Paiements.EnregistrerPaiementAsync(reservation.Id, 150m, ModePaiement.CarteBancaire);
        return reservation.Id;
    }

    [Fact]
    public void QrCode_EstUneImagePng()
    {
        var png = QrCodes.GenererPng("RES-000001|CH-101|2026-06-01|2026-06-03|abc");
        Assert.Equal([0x89, (byte)'P', (byte)'N', (byte)'G'], png[..4]);
    }

    [Fact]
    public async Task RecuPaiement_EstUnPdf_SeulementPourUnPaiementReussi()
    {
        var reservationId = await ReservationPayeeAsync();
        var paiement = (await Paiements.ListerPaiementsAsync(reservationId)).First();

        var pdf = await DocumentsPdf.GenererRecuPaiementAsync(paiement.Id);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));

        var enAttente = await Paiements.EnregistrerPaiementAsync(
            (await Reservations.CreerReservationAsync(new DemandeReservation(
                (await AjouterClientAsync("mohamed@exemple.fr")).Id, (await Chambres.ListerChambresAsync()).First().Id, Jour(10), Jour(11)))).Id,
            100m, ModePaiement.Virement, StatutPaiement.EnAttente);
        await Assert.ThrowsAsync<RegleMetierException>(() => DocumentsPdf.GenererRecuPaiementAsync(enAttente.Id));
        await Assert.ThrowsAsync<EntiteIntrouvableException>(() => DocumentsPdf.GenererRecuPaiementAsync(999));
    }

    [Fact]
    public async Task BonReservation_NecessiteUneReservationConfirmee()
    {
        var reservationId = await ReservationPayeeAsync(); // entièrement payée : confirmée automatiquement
        var pdf = await DocumentsPdf.GenererBonReservationAsync(reservationId);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));

        var client = await AjouterClientAsync("mohamed@exemple.fr");
        var enAttente = await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, (await Chambres.ListerChambresAsync()).First().Id, Jour(10), Jour(11)));
        await Assert.ThrowsAsync<RegleMetierException>(() => DocumentsPdf.GenererBonReservationAsync(enAttente.Id));
    }

    [Fact]
    public async Task ExportReservations_UneLigneParReservationAvecMontants()
    {
        var reservationId = await ReservationPayeeAsync();

        using var classeur = new XLWorkbook(new MemoryStream(await ExportsExcel.ExporterReservationsAsync(new FiltreReservations())));
        var feuille = classeur.Worksheet("Réservations");

        Assert.Equal("N°", feuille.Cell(1, 1).GetString());
        Assert.Equal(reservationId, feuille.Cell(2, 1).GetValue<int>());
        Assert.Equal("Yassine Ait El Gazzar", feuille.Cell(2, 2).GetString());
        Assert.Equal(Jour(1), feuille.Cell(2, 6).GetDateTime());
        Assert.Equal("Confirmée", feuille.Cell(2, 9).GetString());
        Assert.Equal(200m, feuille.Cell(2, 10).GetValue<decimal>());
        Assert.Equal(200m, feuille.Cell(2, 11).GetValue<decimal>());
        Assert.Equal(0m, feuille.Cell(2, 12).GetValue<decimal>());
        Assert.True(feuille.Cell(3, 1).IsEmpty());
    }

    [Fact]
    public async Task ExportPaiementsEtClients()
    {
        await ReservationPayeeAsync();

        using var paiements = new XLWorkbook(new MemoryStream(await ExportsExcel.ExporterPaiementsAsync(Jour(0), Jour(0))));
        var feuille = paiements.Worksheet("Paiements");
        Assert.False(feuille.Cell(3, 1).IsEmpty());
        Assert.True(feuille.Cell(4, 1).IsEmpty()); // 2 paiements, puis une ligne vide et le total
        Assert.Equal("Total encaissé", feuille.Cell(5, 6).GetString());
        Assert.Equal("SUMIF(F2:F3,\"Payé\",G2:G3)", feuille.Cell(5, 7).FormulaA1);

        using var vide = new XLWorkbook(new MemoryStream(await ExportsExcel.ExporterPaiementsAsync(Jour(1), null)));
        Assert.True(vide.Worksheet("Paiements").Cell(2, 1).IsEmpty());

        using var clients = new XLWorkbook(new MemoryStream(await ExportsExcel.ExporterClientsAsync()));
        Assert.Equal("yassine@exemple.fr", clients.Worksheet("Clients").Cell(2, 4).GetString());
        Assert.Equal(1, clients.Worksheet("Clients").Cell(2, 7).GetValue<int>());
    }
}
