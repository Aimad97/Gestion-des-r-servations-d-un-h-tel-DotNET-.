using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Models;
using HotelReservation.Services.Tests.Outils;

namespace HotelReservation.Services.Tests;

public class PaiementServiceTests : BaseDeTest
{
    /// <summary>Réservation de 3 nuits à 100 par nuit : 300 au total.</summary>
    private async Task<Reservation> ReservationDe300Async()
    {
        var chambre = await AjouterChambreAsync("101", await AjouterTypeAsync(prixParNuit: 100m));
        var client = await AjouterClientAsync();
        return await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(10), Jour(13)));
    }

    [Fact]
    public async Task PaiementPartiel_LaReservationResteEnAttente()
    {
        var reservation = await ReservationDe300Async();

        await Paiements.EnregistrerPaiementAsync(reservation.Id, 100m, ModePaiement.Especes);

        Assert.Equal(200m, await Paiements.CalculerSoldeRestantAsync(reservation.Id));
        Assert.False(await Paiements.VerifierPaiementAsync(reservation.Id));
        Assert.Equal(StatutReservation.EnAttente, (await Reservations.ConsulterReservationAsync(reservation.Id))!.Statut);
        Assert.Empty(Emails.Envoyes);
    }

    [Fact]
    public async Task PaiementComplet_ConfirmeLaReservationEtEnvoieLEmail()
    {
        var reservation = await ReservationDe300Async();

        await Paiements.EnregistrerPaiementAsync(reservation.Id, 100m, ModePaiement.Especes);
        await Paiements.EnregistrerPaiementAsync(reservation.Id, 200m, ModePaiement.CarteBancaire);

        Assert.True(await Paiements.VerifierPaiementAsync(reservation.Id));
        var confirmee = await Reservations.ConsulterReservationAsync(reservation.Id);
        Assert.Equal(StatutReservation.Confirmee, confirmee!.Statut);
        Assert.NotNull(confirmee.QrCodeData);
        Assert.Single(Emails.Envoyes);
    }

    [Fact]
    public async Task Paiement_RefuseUnMontantSuperieurAuResteAPayer()
    {
        var reservation = await ReservationDe300Async();
        await Paiements.EnregistrerPaiementAsync(reservation.Id, 250m, ModePaiement.CarteBancaire);

        var erreur = await Assert.ThrowsAsync<RegleMetierException>(() =>
            Paiements.EnregistrerPaiementAsync(reservation.Id, 100m, ModePaiement.CarteBancaire));
        Assert.Contains("dépasse le reste à payer", erreur.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public async Task Paiement_RefuseUnMontantNulOuNegatif(decimal montant)
    {
        var reservation = await ReservationDe300Async();

        await Assert.ThrowsAsync<RegleMetierException>(() =>
            Paiements.EnregistrerPaiementAsync(reservation.Id, montant, ModePaiement.Especes));
    }

    [Fact]
    public async Task Paiement_RefuseSurUneReservationAnnulee()
    {
        var reservation = await ReservationDe300Async();
        await Reservations.AnnulerReservationAsync(reservation.Id);

        await Assert.ThrowsAsync<RegleMetierException>(() =>
            Paiements.EnregistrerPaiementAsync(reservation.Id, 50m, ModePaiement.Especes));
    }

    [Fact]
    public async Task VirementEnAttente_ConfirmeLaReservationQuandIlEstValide()
    {
        var reservation = await ReservationDe300Async();
        var virement = await Paiements.EnregistrerPaiementAsync(reservation.Id, 300m, ModePaiement.Virement, StatutPaiement.EnAttente);

        Assert.Equal(300m, await Paiements.CalculerSoldeRestantAsync(reservation.Id));
        Assert.Equal(StatutReservation.EnAttente, (await Reservations.ConsulterReservationAsync(reservation.Id))!.Statut);

        await Paiements.ValiderPaiementAsync(virement.Id);

        Assert.Equal(0m, await Paiements.CalculerSoldeRestantAsync(reservation.Id));
        Assert.Equal(StatutReservation.Confirmee, (await Reservations.ConsulterReservationAsync(reservation.Id))!.Statut);
    }

    [Fact]
    public async Task PaiementEchoue_CreeUneAlerteEtNeComptePas()
    {
        var reservation = await ReservationDe300Async();
        var paiement = await Paiements.EnregistrerPaiementAsync(reservation.Id, 300m, ModePaiement.CarteBancaire, StatutPaiement.EnAttente);

        await Paiements.MarquerPaiementEchoueAsync(paiement.Id);

        Assert.Equal(300m, await Paiements.CalculerSoldeRestantAsync(reservation.Id));
        Assert.Contains(await Alertes.ConsulterAlertesAsync(), a => a.Type == TypesAlerte.PaiementEchoue);
        await Assert.ThrowsAsync<RegleMetierException>(() => Paiements.ValiderPaiementAsync(paiement.Id));
    }
}
