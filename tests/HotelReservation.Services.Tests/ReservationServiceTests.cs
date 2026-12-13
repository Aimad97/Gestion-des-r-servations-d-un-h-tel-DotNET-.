using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Models;
using HotelReservation.Services.Tests.Outils;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Services.Tests;

public class ReservationServiceTests : BaseDeTest
{
    private async Task<(Client Client, Chambre Chambre)> PreparerAsync(decimal prixParNuit = 100m)
    {
        var type = await AjouterTypeAsync(prixParNuit: prixParNuit);
        var chambre = await AjouterChambreAsync("101", type);
        var client = await AjouterClientAsync();
        return (client, chambre);
    }

    [Fact]
    public async Task CreerReservation_EnregistreUneReservationEnAttenteEtUneAlerte()
    {
        var (client, chambre) = await PreparerAsync();

        var reservation = await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(10), Jour(13)));

        using var relecture = NouveauContexte();
        var enBase = await relecture.Reservations.SingleAsync();
        Assert.Equal(reservation.Id, enBase.Id);
        Assert.Equal(StatutReservation.EnAttente, enBase.Statut);
        Assert.Equal(Jour(10), enBase.DateDebut);
        Assert.Equal(Jour(13), enBase.DateFin);

        var alerte = Assert.Single(await Alertes.ConsulterAlertesAsync());
        Assert.Equal(TypesAlerte.NouvelleReservation, alerte.Type);
    }

    [Theory]
    [InlineData(10, 13)] // mêmes dates
    [InlineData(8, 11)]  // commence avant, finit pendant
    [InlineData(12, 15)] // commence pendant, finit après
    [InlineData(11, 12)] // entièrement incluse
    [InlineData(9, 14)]  // englobe la réservation existante
    public async Task CreerReservation_RefuseUnChevauchement(int debut, int fin)
    {
        var (client, chambre) = await PreparerAsync();
        await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(10), Jour(13)));

        var erreur = await Assert.ThrowsAsync<RegleMetierException>(() =>
            Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(debut), Jour(fin))));
        Assert.Contains("déjà réservée", erreur.Message);
    }

    [Fact]
    public async Task CreerReservation_AccepteUneArriveeLeJourDuDepartPrecedent()
    {
        var (client, chambre) = await PreparerAsync();
        await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(10), Jour(13)));

        await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(13), Jour(15)));
        await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(8), Jour(10)));

        Assert.Equal(3, await Db.Reservations.CountAsync());
    }

    [Fact]
    public async Task CreerReservation_UneReservationAnnuleeLibereLaChambre()
    {
        var (client, chambre) = await PreparerAsync();
        var premiere = await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(10), Jour(13)));
        await Reservations.AnnulerReservationAsync(premiere.Id);

        var seconde = await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(10), Jour(13)));

        Assert.Equal(StatutReservation.EnAttente, seconde.Statut);
    }

    [Fact]
    public async Task CreerReservation_RefuseUneChambreHorsService()
    {
        var type = await AjouterTypeAsync();
        var chambre = await AjouterChambreAsync("102", type, estDisponible: false);
        var client = await AjouterClientAsync();

        var erreur = await Assert.ThrowsAsync<RegleMetierException>(() =>
            Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(1), Jour(2))));
        Assert.Contains("hors service", erreur.Message);
    }

    [Fact]
    public async Task CreerReservation_RefuseUneDateDansLePasse()
    {
        var (client, chambre) = await PreparerAsync();

        await Assert.ThrowsAsync<RegleMetierException>(() =>
            Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(-2), Jour(1))));
    }

    [Fact]
    public async Task CreerReservation_RefuseUnClientInconnu()
    {
        var (_, chambre) = await PreparerAsync();

        await Assert.ThrowsAsync<EntiteIntrouvableException>(() =>
            Reservations.CreerReservationAsync(new DemandeReservation(999, chambre.Id, Jour(1), Jour(2))));
    }

    [Fact]
    public async Task CalculerPrixTotal_UtiliseLePrixDuTypeDeChambre()
    {
        var (client, chambre) = await PreparerAsync(prixParNuit: 120m);
        var reservation = await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(10), Jour(14)));

        Assert.Equal(480m, await Reservations.CalculerPrixTotalAsync(reservation.Id));
    }

    [Fact]
    public async Task ModifierReservation_PeutDecalerSesPropresDates()
    {
        var (client, chambre) = await PreparerAsync();
        var reservation = await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(10), Jour(13)));

        // La nouvelle période chevauche l'ancienne : ce n'est pas un conflit avec elle-même.
        var modifiee = await Reservations.ModifierReservationAsync(reservation.Id, Jour(11), Jour(15));

        Assert.Equal(Jour(11), modifiee.DateDebut);
        Assert.Equal(Jour(15), modifiee.DateFin);
    }

    [Fact]
    public async Task ModifierReservation_RefuseUnConflitAvecUneAutreReservation()
    {
        var (client, chambre) = await PreparerAsync();
        await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(10), Jour(13)));
        var autre = await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(20), Jour(22)));

        await Assert.ThrowsAsync<RegleMetierException>(() => Reservations.ModifierReservationAsync(autre.Id, Jour(12), Jour(14)));
    }

    [Fact]
    public async Task ModifierReservation_PeutChangerDeChambre()
    {
        var (client, chambre) = await PreparerAsync();
        var autreChambre = await AjouterChambreAsync("202", await Db.TypesChambre.SingleAsync());
        var reservation = await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(10), Jour(13)));

        var modifiee = await Reservations.ModifierReservationAsync(reservation.Id, Jour(10), Jour(13), autreChambre.Id);

        Assert.Equal(autreChambre.Id, modifiee.ChambreId);
    }

    [Fact]
    public async Task ConfirmerReservation_GenereLeQrCodeEtEnvoieLEmail()
    {
        var (client, chambre) = await PreparerAsync();
        var reservation = await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(10), Jour(13)));

        var confirmee = await Reservations.ConfirmerReservationAsync(reservation.Id);

        Assert.Equal(StatutReservation.Confirmee, confirmee.Statut);
        Assert.StartsWith($"RES-{reservation.Id:D6}|CH-101|2026-06-11|2026-06-14|", confirmee.QrCodeData);
        var email = Assert.Single(Emails.Envoyes);
        Assert.Equal(client.Email, email.Destinataire);
        Assert.Contains($"n°{reservation.Id}", email.Sujet);
        Assert.Contains("300,00", email.Corps);
    }

    [Fact]
    public async Task ConfirmerReservation_UnePanneSmtpNeBloquePasLaConfirmation()
    {
        var (client, chambre) = await PreparerAsync();
        var reservation = await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(10), Jour(13)));
        Emails.SimulerPanne = true;

        var confirmee = await Reservations.ConfirmerReservationAsync(reservation.Id);

        Assert.Equal(StatutReservation.Confirmee, confirmee.Statut);
        Assert.Contains(await Alertes.ConsulterAlertesAsync(), a => a.Type == TypesAlerte.EchecEmail);
    }

    [Fact]
    public async Task ConfirmerReservation_RefuseUneReservationAnnulee()
    {
        var (client, chambre) = await PreparerAsync();
        var reservation = await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(10), Jour(13)));
        await Reservations.AnnulerReservationAsync(reservation.Id);

        await Assert.ThrowsAsync<RegleMetierException>(() => Reservations.ConfirmerReservationAsync(reservation.Id));
    }

    [Fact]
    public async Task AnnulerReservation_RembourseLesPaiementsEtPrevientLeClient()
    {
        var (client, chambre) = await PreparerAsync();
        var reservation = await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(10), Jour(13)));
        await Paiements.EnregistrerPaiementAsync(reservation.Id, 100m, ModePaiement.CarteBancaire);

        var annulee = await Reservations.AnnulerReservationAsync(reservation.Id, client.Id);

        Assert.Equal(StatutReservation.Annulee, annulee.Statut);
        using var relecture = NouveauContexte();
        Assert.Equal(StatutPaiement.Rembourse, (await relecture.Paiements.SingleAsync()).Statut);
        Assert.Contains(Emails.Envoyes, e => e.Sujet.StartsWith("Annulation"));
        Assert.Contains(await Alertes.ConsulterAlertesAsync(), a => a.Type == TypesAlerte.ReservationAnnulee);
    }

    [Fact]
    public async Task AnnulerReservation_UnClientNePeutPasAnnulerLaReservationDUnAutre()
    {
        var (client, chambre) = await PreparerAsync();
        var autreClient = await AjouterClientAsync("mohamed@exemple.fr");
        var reservation = await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(10), Jour(13)));

        await Assert.ThrowsAsync<RegleMetierException>(() => Reservations.AnnulerReservationAsync(reservation.Id, autreClient.Id));
    }

    [Fact]
    public async Task AnnulerReservation_UnClientNePeutPlusAnnulerLeJourDeLArrivee()
    {
        var (client, chambre) = await PreparerAsync();
        var reservation = await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(0), Jour(2)));

        await Assert.ThrowsAsync<RegleMetierException>(() => Reservations.AnnulerReservationAsync(reservation.Id, client.Id));

        // La réception, elle, peut encore annuler.
        var annulee = await Reservations.AnnulerReservationAsync(reservation.Id);
        Assert.Equal(StatutReservation.Annulee, annulee.Statut);
    }

    [Fact]
    public async Task TerminerReservation_NecessiteUneReservationConfirmee()
    {
        var (client, chambre) = await PreparerAsync();
        var reservation = await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(0), Jour(2)));

        await Assert.ThrowsAsync<RegleMetierException>(() => Reservations.TerminerReservationAsync(reservation.Id));

        await Reservations.ConfirmerReservationAsync(reservation.Id);
        var terminee = await Reservations.TerminerReservationAsync(reservation.Id);
        Assert.Equal(StatutReservation.Terminee, terminee.Statut);
        await Assert.ThrowsAsync<RegleMetierException>(() => Reservations.AnnulerReservationAsync(reservation.Id));
    }
}
