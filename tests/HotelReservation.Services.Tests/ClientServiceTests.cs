using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Models;
using HotelReservation.Services.Tests.Outils;

namespace HotelReservation.Services.Tests;

public class ClientServiceTests : BaseDeTest
{
    private static InscriptionClient Inscription(string email = "Yassine.AitElGazzar@Exemple.fr", string motDePasse = "Secret123")
        => new("Ait El Gazzar", "Yassine", email, "0600000000", motDePasse);

    [Fact]
    public async Task CreerCompte_HacheLeMotDePasseEtNormaliseLEmail()
    {
        var client = await Clients.CreerCompteAsync(Inscription());

        Assert.Equal("yassine.aitelgazzar@exemple.fr", client.Email);
        Assert.NotEqual("Secret123", client.MotDePasseHash);
        Assert.StartsWith("$2", client.MotDePasseHash); // format BCrypt
        Assert.True(BCrypt.Net.BCrypt.Verify("Secret123", client.MotDePasseHash));
    }

    [Fact]
    public async Task CreerCompte_RefuseUnEmailDejaUtilise_SansTenirCompteDesMajuscules()
    {
        await Clients.CreerCompteAsync(Inscription("yassine@exemple.fr"));

        var erreur = await Assert.ThrowsAsync<RegleMetierException>(() => Clients.CreerCompteAsync(Inscription(" YASSINE@exemple.fr ")));
        Assert.Contains("existe déjà", erreur.Message);
    }

    [Theory]
    [InlineData("court1")]       // moins de 8 caractères
    [InlineData("sanschiffre")]  // pas de chiffre
    [InlineData("12345678")]     // pas de lettre
    public async Task CreerCompte_RefuseUnMotDePasseFaible(string motDePasse)
    {
        await Assert.ThrowsAsync<RegleMetierException>(() => Clients.CreerCompteAsync(Inscription(motDePasse: motDePasse)));
    }

    [Theory]
    [InlineData("pas-un-email")]
    [InlineData("")]
    public async Task CreerCompte_RefuseUnEmailInvalide(string email)
    {
        await Assert.ThrowsAsync<RegleMetierException>(() => Clients.CreerCompteAsync(Inscription(email)));
    }

    [Fact]
    public async Task SeConnecter_VerifieLeMotDePasse()
    {
        var client = await Clients.CreerCompteAsync(Inscription());

        Assert.Equal(client.Id, (await Clients.SeConnecterAsync("YASSINE.AITELGAZZAR@exemple.fr", "Secret123"))?.Id);
        Assert.Null(await Clients.SeConnecterAsync("yassine.aitelgazzar@exemple.fr", "Mauvais123"));
        Assert.Null(await Clients.SeConnecterAsync("inconnu@exemple.fr", "Secret123"));
    }

    [Fact]
    public async Task ModifierMotDePasse_ExigeLAncienMotDePasse()
    {
        var client = await Clients.CreerCompteAsync(Inscription());

        await Assert.ThrowsAsync<RegleMetierException>(() => Clients.ModifierMotDePasseAsync(client.Id, "Mauvais123", "Nouveau456"));

        await Clients.ModifierMotDePasseAsync(client.Id, "Secret123", "Nouveau456");
        Assert.NotNull(await Clients.SeConnecterAsync(client.Email, "Nouveau456"));
        Assert.Null(await Clients.SeConnecterAsync(client.Email, "Secret123"));
    }

    [Fact]
    public async Task ConsulterReservations_NeRenvoieQueCellesDuClient()
    {
        var type = await AjouterTypeAsync();
        var chambre = await AjouterChambreAsync("101", type);
        var yassine = await AjouterClientAsync("yassine@exemple.fr");
        var mohamed = await AjouterClientAsync("mohamed@exemple.fr");
        await Reservations.CreerReservationAsync(new DemandeReservation(yassine.Id, chambre.Id, Jour(1), Jour(2)));
        await Reservations.CreerReservationAsync(new DemandeReservation(mohamed.Id, chambre.Id, Jour(5), Jour(6)));
        await Reservations.CreerReservationAsync(new DemandeReservation(yassine.Id, chambre.Id, Jour(8), Jour(9)));

        var reservations = await Clients.ConsulterReservationsAsync(yassine.Id);

        Assert.Equal([Jour(8), Jour(1)], reservations.Select(r => r.DateDebut));
    }

    [Fact]
    public async Task SupprimerClient_RefuseUnClientQuiADesReservations()
    {
        var chambre = await AjouterChambreAsync("101", await AjouterTypeAsync());
        var client = await AjouterClientAsync();
        await Reservations.CreerReservationAsync(new DemandeReservation(client.Id, chambre.Id, Jour(1), Jour(2)));

        await Assert.ThrowsAsync<RegleMetierException>(() => Clients.SupprimerClientAsync(client.Id));
    }
}
