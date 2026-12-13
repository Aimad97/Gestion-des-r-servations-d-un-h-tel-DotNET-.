using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Implementations;
using HotelReservation.Services.Models;
using HotelReservation.Services.Tests.Outils;

namespace HotelReservation.Services.Tests;

/// <summary>Un test par erreur trouvée pendant les tests du backend, pour qu'elle ne revienne pas.</summary>
public class CorrectionsTests : BaseDeTest
{
    private async Task<(Client Client, TypeChambre Type, Chambre Chambre)> PreparerAsync(decimal prix = 90m)
    {
        var type = await AjouterTypeAsync(prixParNuit: prix);
        return (await AjouterClientAsync(), type, await AjouterChambreAsync("101", type));
    }

    private Task<Reservation> ReserverAsync(Client client, Chambre chambre, int debut, int fin, bool enLigne = false)
        => Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(debut), Jour(fin), EnLigne: enLigne));

    // ----- Prix et paiements -----

    [Fact]
    public async Task ChangerLeTarif_NeChangePasUneReservationExistante()
    {
        var (client, type, chambre) = await PreparerAsync();
        var reservation = await ReserverAsync(client, chambre, 10, 12);
        await Paiements.EnregistrerPaiementAsync(reservation.Id, 180m, ModePaiement.CarteBancaire);

        await TypesChambre.ModifierTypeAsync(new TypeChambre { Id = type.Id, Nom = type.Nom, PrixParNuit = 150m, Capacite = 2 });

        Assert.Equal(180m, await Reservations.CalculerPrixTotalAsync(reservation.Id));
        Assert.Equal(0m, await Paiements.CalculerSoldeRestantAsync(reservation.Id));
        // Une nouvelle réservation utilise bien le nouveau tarif.
        Assert.Equal(300m, await Reservations.CalculerPrixTotalAsync((await ReserverAsync(client, chambre, 20, 22)).Id));
    }

    [Fact]
    public async Task ChangerDeTypeDeChambre_AppliqueLePrixDuNouveauType()
    {
        var (client, _, chambre) = await PreparerAsync();
        var suite = await AjouterChambreAsync("301", await AjouterTypeAsync("Suite", 220m));
        var reservation = await ReserverAsync(client, chambre, 10, 12);

        await Reservations.ModifierReservationAsync(reservation.Id, Jour(10), Jour(12), suite.Id);

        Assert.Equal(440m, await Reservations.CalculerPrixTotalAsync(reservation.Id));
    }

    [Fact]
    public async Task Payer_DeuxFoisLeMemeSejour_EstRefuse()
    {
        var (client, _, chambre) = await PreparerAsync();
        var reservation = await ReserverAsync(client, chambre, 10, 12);
        await Paiements.EnregistrerPaiementAsync(reservation.Id, 180m, ModePaiement.CarteBancaire);

        await Assert.ThrowsAsync<RegleMetierException>(
            () => Paiements.EnregistrerPaiementAsync(reservation.Id, 180m, ModePaiement.CarteBancaire));
        Assert.Single(await Paiements.ListerPaiementsAsync(reservation.Id));
    }

    [Fact]
    public async Task Payer_AvecPlusDeDeuxDecimales_EstRefuse()
    {
        var (client, _, chambre) = await PreparerAsync();
        var reservation = await ReserverAsync(client, chambre, 10, 13);

        await Assert.ThrowsAsync<RegleMetierException>(
            () => Paiements.EnregistrerPaiementAsync(reservation.Id, 269.999m, ModePaiement.Especes));
        Assert.Empty(await Paiements.ListerPaiementsAsync(reservation.Id));
    }

    [Fact]
    public async Task RaccourcirUnSejourPaye_RembourseLaDifference()
    {
        var (client, _, chambre) = await PreparerAsync();
        var reservation = await ReserverAsync(client, chambre, 10, 13);
        await Paiements.EnregistrerPaiementAsync(reservation.Id, 270m, ModePaiement.CarteBancaire);

        await Reservations.ModifierReservationAsync(reservation.Id, Jour(10), Jour(11));

        var paiements = await Paiements.ListerPaiementsAsync(reservation.Id);
        Assert.Equal(90m, paiements.Where(p => p.Statut == StatutPaiement.Paye).Sum(p => p.Montant));
        Assert.Equal(180m, paiements.Where(p => p.Statut == StatutPaiement.Rembourse).Sum(p => p.Montant));
        Assert.Equal(0m, await Paiements.CalculerSoldeRestantAsync(reservation.Id));
        Assert.Contains(await Alertes.ConsulterAlertesAsync(), a => a.Type == TypesAlerte.Remboursement && a.Message.Contains("180,00"));
    }

    [Fact]
    public async Task RaccourcirUnSejourPayeEnPlusieursFois_RembourseLesDerniersPaiements()
    {
        var (client, _, chambre) = await PreparerAsync(100m);
        var reservation = await ReserverAsync(client, chambre, 10, 14);
        foreach (var montant in new[] { 150m, 150m, 100m })
            await Paiements.EnregistrerPaiementAsync(reservation.Id, montant, ModePaiement.Especes);

        await Reservations.ModifierReservationAsync(reservation.Id, Jour(10), Jour(12));

        var paiements = await Paiements.ListerPaiementsAsync(reservation.Id);
        Assert.Equal(200m, paiements.Where(p => p.Statut == StatutPaiement.Paye).Sum(p => p.Montant));
        Assert.Equal(400m, paiements.Sum(p => p.Montant));
    }

    [Fact]
    public async Task Annuler_AbandonneLeVirementEnAttente()
    {
        var (client, _, chambre) = await PreparerAsync();
        var reservation = await ReserverAsync(client, chambre, 10, 12);
        await Paiements.EnregistrerPaiementAsync(reservation.Id, 180m, ModePaiement.Virement, StatutPaiement.EnAttente);

        await Reservations.AnnulerReservationAsync(reservation.Id);

        Assert.Equal(StatutPaiement.Echoue, Assert.Single(await Paiements.ListerPaiementsAsync(reservation.Id)).Statut);
    }

    // ----- Réservations en ligne non réglées -----

    [Fact]
    public async Task ReservationEnLigneAbandonnee_LibereLaChambreApresLeDelai()
    {
        var (client, _, chambre) = await PreparerAsync();
        var reservation = await ReserverAsync(client, chambre, 10, 12, enLigne: true);
        Assert.False(await Chambres.VerifierDisponibiliteAsync(chambre.Id, Jour(10), Jour(12)));

        Horloge.Maintenant += ReservationService.DelaiReglementEnLigne;

        Assert.True(await Chambres.VerifierDisponibiliteAsync(chambre.Id, Jour(10), Jour(12)));
        await using var relecture = NouveauContexte();
        Assert.Equal(StatutReservation.Annulee, (await relecture.Reservations.FindAsync(reservation.Id))!.Statut);
        // Trop tard pour payer : l'argent ne doit pas être pris pour une chambre déjà libérée.
        await Assert.ThrowsAsync<RegleMetierException>(
            () => Paiements.EnregistrerPaiementAsync(reservation.Id, 180m, ModePaiement.CarteBancaire));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReservationEnLigne_AvecReglementChoisi_NExpirePas(bool surPlace)
    {
        var (client, _, chambre) = await PreparerAsync();
        var reservation = await ReserverAsync(client, chambre, 10, 12, enLigne: true);
        if (surPlace)
            await Reservations.ChoisirReglementSurPlaceAsync(reservation.Id, client.Id);
        else
            await Paiements.EnregistrerPaiementAsync(reservation.Id, 180m, ModePaiement.Virement, StatutPaiement.EnAttente);

        Horloge.Maintenant += TimeSpan.FromHours(5);

        Assert.False(await Chambres.VerifierDisponibiliteAsync(chambre.Id, Jour(10), Jour(12)));
    }

    [Fact]
    public async Task ReservationsEnLigne_SontLimiteesTantQuEllesNeSontPasReglees()
    {
        var (client, _, chambre) = await PreparerAsync();
        Reservation? derniere = null;
        for (var i = 0; i < ReservationService.ReservationsImpayeesMax; i++)
            derniere = await ReserverAsync(client, chambre, 10 + i, 11 + i, enLigne: true);

        await Assert.ThrowsAsync<LimiteReservationsException>(() => ReserverAsync(client, chambre, 20, 21, enLigne: true));

        await Paiements.EnregistrerPaiementAsync(derniere!.Id, 90m, ModePaiement.CarteBancaire);
        await ReserverAsync(client, chambre, 20, 21, enLigne: true);
    }

    [Theory]
    [InlineData(1, 1 + CalculSejour.NuitsMax + 1)]
    [InlineData(800, 801)]
    public async Task SejourTropLongOuTropLointain_EstRefuse(int debut, int fin)
    {
        var (client, _, chambre) = await PreparerAsync();
        await Assert.ThrowsAsync<RegleMetierException>(() => ReserverAsync(client, chambre, debut, fin));
        await ReserverAsync(client, chambre, 1, 1 + CalculSejour.NuitsMax); // la limite exacte est acceptée
    }

    // ----- Arrivée et départ -----

    [Fact]
    public async Task Arrivee_EstEnregistreeUneSeuleFoisEtEmpecheLAnnulation()
    {
        var (client, _, chambre) = await PreparerAsync();
        var reservation = await ReserverAsync(client, chambre, 0, 2);
        await Reservations.ConfirmerReservationAsync(reservation.Id);

        await Reservations.EnregistrerArriveeAsync(reservation.Id);

        await using (var relecture = NouveauContexte())
            Assert.NotNull((await relecture.Reservations.FindAsync(reservation.Id))!.DateArrivee);
        await Assert.ThrowsAsync<RegleMetierException>(() => Reservations.EnregistrerArriveeAsync(reservation.Id));
        await Assert.ThrowsAsync<RegleMetierException>(() => Reservations.AnnulerReservationAsync(reservation.Id));
    }

    [Fact]
    public async Task Cloturer_UnSejourFutur_EstRefuse()
    {
        var (client, _, chambre) = await PreparerAsync();
        var reservation = await ReserverAsync(client, chambre, 5, 7);
        await Reservations.ConfirmerReservationAsync(reservation.Id);

        await Assert.ThrowsAsync<RegleMetierException>(() => Reservations.TerminerReservationAsync(reservation.Id));
    }

    [Fact]
    public async Task DepartAnticipe_LibereLesNuitsRestantes()
    {
        var (client, _, chambre) = await PreparerAsync();
        var reservation = await ReserverAsync(client, chambre, 0, 5);
        await Reservations.ConfirmerReservationAsync(reservation.Id);

        await Reservations.TerminerReservationAsync(reservation.Id);

        Assert.True(await Chambres.VerifierDisponibiliteAsync(chambre.Id, Jour(1), Jour(5)));
    }

    // ----- Recherche, chambres et comptes -----

    [Theory]
    [InlineData("Yassine Ait El Gazzar")]
    [InlineData("ait el gazzar  yassine")]
    public async Task Rechercher_ParNomComplet(string recherche)
    {
        var (client, _, chambre) = await PreparerAsync();
        var reservation = await ReserverAsync(client, chambre, 10, 12);

        Assert.Equal([reservation.Id], (await Reservations.RechercherReservationsAsync(new FiltreReservations(recherche))).Select(r => r.Id));
        Assert.Equal([client.Id], (await Clients.ListerClientsAsync(recherche)).Select(c => c.Id));
        Assert.Empty(await Clients.ListerClientsAsync("Yassine Youssouf"));
    }

    [Fact]
    public async Task CompterSejoursPrevus_IgnoreLesReservationsAnnulees()
    {
        var (client, _, chambre) = await PreparerAsync();
        await ReserverAsync(client, chambre, 10, 12);
        await Reservations.AnnulerReservationAsync((await ReserverAsync(client, chambre, 20, 22)).Id);

        Assert.Equal(1, await Chambres.CompterSejoursPrevusAsync(chambre.Id));
    }

    [Fact]
    public async Task ModifierCompte_RoleRefuse_NEnregistrePasLeNouveauNom()
    {
        var admin = await AjouterUtilisateurAsync("admin@hotel.fr", RoleUtilisateur.Administrateur);

        await Assert.ThrowsAsync<RegleMetierException>(
            () => Utilisateurs.ModifierCompteAsync(admin.Id, "Nouveau", "Nom", admin.Email, RoleUtilisateur.Employe));

        Assert.Equal("Zahir", (await Utilisateurs.ObtenirUtilisateurAsync(admin.Id))!.Nom);
    }

    [Fact]
    public async Task ModifierCompte_EmailDejaPris_NEnregistrePasLeNouveauRole()
    {
        await AjouterUtilisateurAsync("admin@hotel.fr", RoleUtilisateur.Administrateur);
        var employe = await AjouterUtilisateurAsync("reception@hotel.fr", RoleUtilisateur.Employe);

        await Assert.ThrowsAsync<RegleMetierException>(
            () => Utilisateurs.ModifierCompteAsync(employe.Id, "A", "B", "admin@hotel.fr", RoleUtilisateur.Administrateur));

        Assert.Equal(RoleUtilisateur.Employe, (await Utilisateurs.ObtenirUtilisateurAsync(employe.Id))!.Role);
    }

    [Fact]
    public void LimiteurConnexion_BloqueApresCinqEchecsPuisSeDebloque()
    {
        var limiteur = new LimiteurConnexion(Horloge);
        for (var i = 0; i < LimiteurConnexion.TentativesMax; i++)
            Assert.True(limiteur.Autoriser("yassine@exemple.fr", "1.2.3.4"));

        Assert.False(limiteur.Autoriser(" YASSINE@exemple.fr", "1.2.3.4"));
        Assert.True(limiteur.Autoriser("yassine@exemple.fr", "5.6.7.8"));

        Horloge.Maintenant += LimiteurConnexion.DureeBlocage;
        Assert.True(limiteur.Autoriser("yassine@exemple.fr", "1.2.3.4"));
    }

    [Fact]
    public void Montants_SontAffichesEnDirhams()
    {
        Assert.Equal("90,00 DH", Monnaie.Formater(90m).Replace(' ', ' '));
        Assert.Equal("90 DH", Monnaie.FormaterCourt(90m).Replace(' ', ' '));
    }
}
