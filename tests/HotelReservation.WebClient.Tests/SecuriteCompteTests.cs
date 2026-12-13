using System.Net;
using HotelReservation.Services.Implementations;
using HotelReservation.WebClient.Tests.Outils;

namespace HotelReservation.WebClient.Tests;

/// <summary>Blocage après trop d'échecs et déconnexion des autres appareils après un changement de mot de passe.</summary>
public class SecuriteCompteTests
{
    private static Task<HttpResponseMessage> ConnecterAsync(HttpClient client, string motDePasse)
        => client.EnvoyerFormulaireAsync("/Compte/Connexion", new Dictionary<string, string>
        {
            ["Email"] = "yassine@exemple.fr",
            ["MotDePasse"] = motDePasse,
        });

    [Fact]
    public async Task Connexion_EstBloqueeApresTropDEchecs()
    {
        using var site = new SiteDeTest();
        await site.PreparerBaseAsync();
        await site.InscrireAsync();
        var visiteur = site.NouveauNavigateur();
        for (var i = 0; i < LimiteurConnexion.TentativesMax; i++)
            Assert.Equal(HttpStatusCode.OK, (await ConnecterAsync(visiteur, "Mauvais1234")).StatusCode);

        // Même le bon mot de passe est refusé pendant le blocage.
        var reponse = await ConnecterAsync(visiteur, "Client1234");

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.Contains("Trop de tentatives", await reponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ChangerLeMotDePasse_DeconnecteLesAutresAppareils()
    {
        using var site = new SiteDeTest();
        await site.PreparerBaseAsync();
        var ordinateur = await site.InscrireAsync();
        var telephone = site.NouveauNavigateur();
        Assert.Equal(HttpStatusCode.Redirect, (await ConnecterAsync(telephone, "Client1234")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await telephone.GetAsync("/Reservations")).StatusCode);

        var reponse = await ordinateur.EnvoyerFormulaireAsync("/Compte/MotDePasse", new Dictionary<string, string>
        {
            ["AncienMotDePasse"] = "Client1234",
            ["NouveauMotDePasse"] = "Nouveau1234",
            ["Confirmation"] = "Nouveau1234",
        });

        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ordinateur.GetAsync("/Reservations")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await telephone.GetAsync("/Reservations")).StatusCode);
    }
}
