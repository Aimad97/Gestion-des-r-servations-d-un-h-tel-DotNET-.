using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Models;
using HotelReservation.Services.Tests.Outils;

namespace HotelReservation.Services.Tests;

/// <summary>Recherche des réservations, arrivée (check-in) et départ (check-out) à la réception.</summary>
public class ReceptionTests : BaseDeTest
{
    private async Task<(Client Yassine, Client Mohamed, Chambre C101, Chambre C102)> PreparerAsync()
    {
        var type = await AjouterTypeAsync();
        var c101 = await AjouterChambreAsync("101", type);
        var c102 = await AjouterChambreAsync("102", type);
        var yassine = await AjouterClientAsync("yassine@exemple.fr");
        var mohamed = new Client { Nom = "Youssouf", Prenom = "Mohamed Amine", Email = "mohamed@exemple.fr", MotDePasseHash = "x" };
        Db.Clients.Add(mohamed);
        await Db.SaveChangesAsync();
        return (yassine, mohamed, c101, c102);
    }

    [Fact]
    public async Task Rechercher_ParNomNumeroChambreStatutEtPeriode()
    {
        var (yassine, mohamed, c101, c102) = await PreparerAsync();
        var r1 = await Reservations.CreerReservationAsync(new DemandeReservation(yassine.Id, c101.Id, Jour(1), Jour(3)));
        var r2 = await Reservations.CreerReservationAsync(new DemandeReservation(mohamed.Id, c102.Id, Jour(10), Jour(12)));
        await Reservations.ConfirmerReservationAsync(r2.Id);

        Assert.Equal([r2.Id], (await Reservations.RechercherReservationsAsync(new FiltreReservations("youssouf"))).Select(r => r.Id));
        Assert.Equal([r1.Id], (await Reservations.RechercherReservationsAsync(new FiltreReservations("YASSINE@exemple.fr"))).Select(r => r.Id));
        Assert.Equal([r2.Id], (await Reservations.RechercherReservationsAsync(new FiltreReservations("102"))).Select(r => r.Id));
        Assert.Equal([r1.Id], (await Reservations.RechercherReservationsAsync(new FiltreReservations($"RES-{r1.Id:D6}"))).Select(r => r.Id));
        Assert.Equal([r2.Id], (await Reservations.RechercherReservationsAsync(new FiltreReservations(Statut: StatutReservation.Confirmee))).Select(r => r.Id));
        Assert.Equal([r1.Id], (await Reservations.RechercherReservationsAsync(new FiltreReservations(Du: Jour(0), Au: Jour(5)))).Select(r => r.Id));
        Assert.Equal([r2.Id, r1.Id], (await Reservations.RechercherReservationsAsync(new FiltreReservations())).Select(r => r.Id));
    }

    [Fact]
    public async Task TrouverParCode_AccepteLeQrCodeCompletOuLeNumero()
    {
        var (yassine, _, c101, _) = await PreparerAsync();
        var reservation = await Reservations.CreerReservationAsync(new DemandeReservation(yassine.Id, c101.Id, Jour(0), Jour(2)));
        var confirmee = await Reservations.ConfirmerReservationAsync(reservation.Id);

        Assert.Equal(reservation.Id, (await Reservations.TrouverParCodeAsync(confirmee.QrCodeData!))!.Id);
        Assert.Equal(reservation.Id, (await Reservations.TrouverParCodeAsync($"RES-{reservation.Id:D6}"))!.Id);
        Assert.Equal(reservation.Id, (await Reservations.TrouverParCodeAsync(reservation.Id.ToString()))!.Id);

        // Un QR code falsifié (mauvais jeton) n'est pas reconnu.
        var falsifie = confirmee.QrCodeData![..^3] + "zzz";
        Assert.Null(await Reservations.TrouverParCodeAsync(falsifie));
        Assert.Null(await Reservations.TrouverParCodeAsync("inconnu"));
    }

    [Fact]
    public async Task EnregistrerArrivee_ReservationConfirmeeLeJourDuSejour()
    {
        var (yassine, _, c101, _) = await PreparerAsync();
        var employe = await AjouterUtilisateurAsync("reception@hotel.fr", RoleUtilisateur.Employe);
        var reservation = await Reservations.CreerReservationAsync(new DemandeReservation(yassine.Id, c101.Id, Jour(1), Jour(3)));

        // En attente : refusée.
        await Assert.ThrowsAsync<RegleMetierException>(() => Reservations.EnregistrerArriveeAsync(reservation.Id, employe.Id));

        await Reservations.ConfirmerReservationAsync(reservation.Id);
        // Avant la date d'arrivée : refusée.
        await Assert.ThrowsAsync<RegleMetierException>(() => Reservations.EnregistrerArriveeAsync(reservation.Id, employe.Id));

        Horloge.Maintenant = Horloge.Maintenant.AddDays(1);
        var arrivee = await Reservations.EnregistrerArriveeAsync(reservation.Id, employe.Id);

        Assert.Equal(employe.Id, arrivee.EmployeId);
        var alerte = (await Alertes.ConsulterAlertesAsync()).First();
        Assert.Equal(TypesAlerte.ArriveeClient, alerte.Type);
        Assert.Contains("chambre 101", alerte.Message);
    }

    [Fact]
    public async Task TerminerReservation_CreeUneAlerteDeDepart()
    {
        var (yassine, _, c101, _) = await PreparerAsync();
        var reservation = await Reservations.CreerReservationAsync(new DemandeReservation(yassine.Id, c101.Id, Jour(0), Jour(2)));
        await Reservations.ConfirmerReservationAsync(reservation.Id);

        await Reservations.TerminerReservationAsync(reservation.Id);

        Assert.Equal(TypesAlerte.DepartClient, (await Alertes.ConsulterAlertesAsync()).First().Type);
    }

    [Fact]
    public async Task TableauDeBord_CalculeOccupationArriveesDepartsEtChiffreAffaires()
    {
        var (yassine, mohamed, c101, c102) = await PreparerAsync();
        var type = await AjouterTypeAsync("Suite", 300m, 4);
        await AjouterChambreAsync("201", type, estDisponible: false); // hors service : ne compte pas

        // Yassine : séjour du jour 0 au jour 2, payé (200) donc confirmé.
        var r1 = await Reservations.CreerReservationAsync(new DemandeReservation(yassine.Id, c101.Id, Jour(0), Jour(2)));
        await Paiements.EnregistrerPaiementAsync(r1.Id, 200m, ModePaiement.CarteBancaire);
        // Mohamed : arrive au jour 1, en attente.
        await Reservations.CreerReservationAsync(new DemandeReservation(mohamed.Id, c102.Id, Jour(1), Jour(4)));
        // Réservation annulée : ignorée.
        var annulee = await Reservations.CreerReservationAsync(new DemandeReservation(mohamed.Id, c102.Id, Jour(5), Jour(6)));
        await Reservations.AnnulerReservationAsync(annulee.Id);

        var jour0 = await TableauDeBord.ObtenirTableauDeBordAsync(joursAVenir: 7);
        Assert.Equal(3, jour0.NombreChambres);
        Assert.Equal(2, jour0.ChambresEnService);
        Assert.Equal(1, jour0.ChambresOccupees);
        Assert.Equal(0.5, jour0.TauxOccupation);
        Assert.Equal(1, jour0.ReservationsEnAttente);
        Assert.Equal(200m, jour0.ChiffreAffairesDuMois);
        Assert.Equal([r1.Id], jour0.ArriveesDuJour.Select(r => r.Id));
        Assert.Empty(jour0.DepartsDuJour);
        Assert.Equal([1, 2, 1, 1, 0, 0, 0], jour0.OccupationAVenir.Select(o => o.ChambresOccupees));

        Horloge.Maintenant = Horloge.Maintenant.AddDays(2);
        var jour2 = await TableauDeBord.ObtenirTableauDeBordAsync();
        Assert.Equal([r1.Id], jour2.DepartsDuJour.Select(r => r.Id));
        Assert.Empty(jour2.SejoursEnCours); // Mohamed est encore en attente
        Assert.Equal(1, jour2.ChambresOccupees);
    }
}
