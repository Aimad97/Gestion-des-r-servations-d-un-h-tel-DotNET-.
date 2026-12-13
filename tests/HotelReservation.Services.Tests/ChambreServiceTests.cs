using HotelReservation.Data.Entities;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Models;
using HotelReservation.Services.Tests.Outils;

namespace HotelReservation.Services.Tests;

public class ChambreServiceTests : BaseDeTest
{
    [Fact]
    public async Task Recherche_ExclutLesChambresReserveesEtHorsService()
    {
        var type = await AjouterTypeAsync();
        var libre = await AjouterChambreAsync("101", type);
        var reservee = await AjouterChambreAsync("102", type);
        await AjouterChambreAsync("103", type, estDisponible: false);
        var client = await AjouterClientAsync();
        await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, reservee.Id, Jour(10), Jour(13)));

        var resultats = await Chambres.RechercherChambresDisponiblesAsync(new CritereRechercheChambres(Jour(12), Jour(14)));

        var resultat = Assert.Single(resultats);
        Assert.Equal(libre.Id, resultat.Chambre.Id);
        Assert.Equal(2, resultat.NombreNuits);
        Assert.Equal(200m, resultat.PrixTotal);
    }

    [Fact]
    public async Task Recherche_FiltreParTypeCapaciteEtPrix()
    {
        var simple = await AjouterTypeAsync("Simple", 60m, 1);
        var double_ = await AjouterTypeAsync("Double", 100m, 2);
        var suite = await AjouterTypeAsync("Suite", 250m, 4);
        await AjouterChambreAsync("101", simple);
        await AjouterChambreAsync("201", double_);
        await AjouterChambreAsync("301", suite);

        var parType = await Chambres.RechercherChambresDisponiblesAsync(new CritereRechercheChambres(Jour(1), Jour(2), TypeChambreId: suite.Id));
        Assert.Equal(["301"], parType.Select(r => r.Chambre.Numero));

        var pourTrois = await Chambres.RechercherChambresDisponiblesAsync(new CritereRechercheChambres(Jour(1), Jour(2), NombrePersonnes: 3));
        Assert.Equal(["301"], pourTrois.Select(r => r.Chambre.Numero));

        var budget = await Chambres.RechercherChambresDisponiblesAsync(new CritereRechercheChambres(Jour(1), Jour(2), PrixMaxParNuit: 100m));
        Assert.Equal(["101", "201"], budget.Select(r => r.Chambre.Numero));
    }

    [Fact]
    public async Task Recherche_TrieSelonLeCritere()
    {
        await AjouterChambreAsync("101", await AjouterTypeAsync("Double", 100m, 2));
        await AjouterChambreAsync("102", await AjouterTypeAsync("Simple", 60m, 1));
        await AjouterChambreAsync("103", await AjouterTypeAsync("Suite", 250m, 4));

        var croissant = await Chambres.RechercherChambresDisponiblesAsync(new CritereRechercheChambres(Jour(1), Jour(2)));
        Assert.Equal(["102", "101", "103"], croissant.Select(r => r.Chambre.Numero));

        var decroissant = await Chambres.RechercherChambresDisponiblesAsync(
            new CritereRechercheChambres(Jour(1), Jour(2), Tri: TriChambres.PrixDecroissant));
        Assert.Equal(["103", "101", "102"], decroissant.Select(r => r.Chambre.Numero));
    }

    [Fact]
    public async Task VerifierDisponibilite_TientCompteDesReservationsEtDeLEtatDeLaChambre()
    {
        var type = await AjouterTypeAsync();
        var chambre = await AjouterChambreAsync("101", type);
        var client = await AjouterClientAsync();
        await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(10), Jour(13)));

        Assert.False(await Chambres.VerifierDisponibiliteAsync(chambre.Id, Jour(12), Jour(15)));
        Assert.True(await Chambres.VerifierDisponibiliteAsync(chambre.Id, Jour(13), Jour(15)));

        await Chambres.ModifierDisponibiliteAsync(chambre.Id, estDisponible: false);
        Assert.False(await Chambres.VerifierDisponibiliteAsync(chambre.Id, Jour(13), Jour(15)));
    }

    [Fact]
    public async Task AjouterChambre_RefuseUnNumeroEnDouble()
    {
        var type = await AjouterTypeAsync();
        await Chambres.AjouterChambreAsync(new Chambre { Numero = "101", TypeChambreId = type.Id });

        await Assert.ThrowsAsync<RegleMetierException>(() =>
            Chambres.AjouterChambreAsync(new Chambre { Numero = " 101 ", TypeChambreId = type.Id }));
    }

    [Fact]
    public async Task SupprimerChambre_RefuseUneChambreQuiADesReservations()
    {
        var type = await AjouterTypeAsync();
        var chambre = await AjouterChambreAsync("101", type);
        var client = await AjouterClientAsync();
        await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(1), Jour(2)));

        await Assert.ThrowsAsync<RegleMetierException>(() => Chambres.SupprimerChambreAsync(chambre.Id));
    }

    [Fact]
    public async Task SupprimerType_RefuseUnTypeUtiliseParDesChambres()
    {
        var type = await AjouterTypeAsync();
        await AjouterChambreAsync("101", type);

        await Assert.ThrowsAsync<RegleMetierException>(() => TypesChambre.SupprimerTypeAsync(type.Id));
    }

    [Fact]
    public async Task AjouterType_RefuseUnPrixNegatifOuUnNomEnDouble()
    {
        await TypesChambre.AjouterTypeAsync(new TypeChambre { Nom = "Suite", PrixParNuit = 200m, Capacite = 4 });

        await Assert.ThrowsAsync<RegleMetierException>(() =>
            TypesChambre.AjouterTypeAsync(new TypeChambre { Nom = "Familiale", PrixParNuit = -1m, Capacite = 4 }));
        await Assert.ThrowsAsync<RegleMetierException>(() =>
            TypesChambre.AjouterTypeAsync(new TypeChambre { Nom = "Suite", PrixParNuit = 300m, Capacite = 4 }));
    }
}
