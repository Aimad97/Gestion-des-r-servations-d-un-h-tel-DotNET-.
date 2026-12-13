using System.Net;
using HotelReservation.Data.Enums;
using HotelReservation.WebClient.Tests.Outils;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.WebClient.Tests;

/// <summary>Parcours complets du site client, de la recherche à l'annulation, à travers les vraies pages.</summary>
public sealed class SiteClientTests : IAsyncLifetime
{
    private static readonly DateTime Arrivee = DateTime.Today.AddDays(10);
    private static readonly DateTime Depart = DateTime.Today.AddDays(13);

    private readonly SiteDeTest _site = new();
    private DonneesDeTest _donnees = null!;

    public async Task InitializeAsync() => _donnees = await _site.PreparerBaseAsync();

    public Task DisposeAsync()
    {
        _site.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Accueil_PresenteLesTypesDeChambres()
    {
        var html = await _site.NouveauNavigateur().GetStringAsync("/");

        Assert.Contains("Simple", html);
        Assert.Contains("Double", html);
        Assert.Contains("Voir les disponibilités", html);
    }

    [Theory]
    [InlineData("/Chambres")]
    [InlineData("/Chambres/Recherche")]
    [InlineData("/Home/Privacy")]
    [InlineData("/Compte/Connexion")]
    [InlineData("/Compte/Inscription")]
    public async Task PagesPubliques_SAffichentSansCompte(string url)
        => Assert.Equal(HttpStatusCode.OK, (await _site.NouveauNavigateur().GetAsync(url)).StatusCode);

    [Fact]
    public async Task PageInexistante_Renvoie404AvecLaPageDuSite()
    {
        var reponse = await _site.NouveauNavigateur().GetAsync("/Nulle/Part");
        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
        Assert.Contains("Retour à l'accueil", WebUtility.HtmlDecode(await reponse.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task Recherche_AfficheLesTypesLibres_AvecLePrixDuSejour()
    {
        var html = await _site.NouveauNavigateur()
            .GetStringAsync($"/Chambres/Recherche?arrivee={Arrivee:yyyy-MM-dd}&depart={Depart:yyyy-MM-dd}&personnes=2");

        // 2 personnes : seule la Double convient (capacité 2), 3 nuits à 90 DH.
        Assert.Contains("1 type de chambre disponible", html);
        Assert.Contains("270,00", html);
        Assert.DoesNotContain("60 DH / nuit", html);
    }

    [Fact]
    public async Task Recherche_DepartAvantArrivee_AfficheLeMessageDuService()
    {
        var html = await _site.NouveauNavigateur()
            .GetStringAsync($"/Chambres/Recherche?arrivee={Depart:yyyy-MM-dd}&depart={Arrivee:yyyy-MM-dd}");

        Assert.Contains("La date de départ doit être postérieure à la date d'arrivée.", WebUtility.HtmlDecode(html));
    }

    [Fact]
    public async Task Reserver_SansEtreConnecte_RedirigeVersLaConnexion()
    {
        var reponse = await _site.NouveauNavigateur()
            .GetAsync($"/Reservations/Nouvelle?typeChambreId={_donnees.TypeDoubleId}&arrivee={Arrivee:yyyy-MM-dd}&depart={Depart:yyyy-MM-dd}");

        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        Assert.Contains("/Compte/Connexion", reponse.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Connexion_MauvaisMotDePasse_EstRefusee()
    {
        await _site.InscrireAsync();
        var reponse = await _site.NouveauNavigateur().EnvoyerFormulaireAsync("/Compte/Connexion", new Dictionary<string, string>
        {
            ["Email"] = "yassine@exemple.fr",
            ["MotDePasse"] = "MauvaisMdp1",
        });

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.Contains("Adresse e-mail ou mot de passe incorrect.", await reponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Inscription_EmailDejaUtilise_AfficheLErreur()
    {
        await _site.InscrireAsync();
        var reponse = await _site.NouveauNavigateur().EnvoyerFormulaireAsync("/Compte/Inscription", new Dictionary<string, string>
        {
            ["Prenom"] = "Autre", ["Nom"] = "Personne", ["Email"] = "YASSINE@exemple.fr",
            ["MotDePasse"] = "Client1234", ["Confirmation"] = "Client1234",
        });

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.Contains("Un compte existe déjà avec cette adresse e-mail.", WebUtility.HtmlDecode(await reponse.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task ParcoursComplet_ReserverPuisPayerParCarte_ConfirmeAvecQrCodeEtBonPdf()
    {
        var client = await _site.InscrireAsync();

        var id = await client.ReserverAsync(_donnees.TypeDoubleId, Arrivee, Depart, personnes: 2);
        Assert.Equal(StatutReservation.EnAttente, await StatutAsync(id));

        var paiement = await client.EnvoyerFormulaireAsync($"/Reservations/Paiement/{id}", new Dictionary<string, string>
        {
            ["ReservationId"] = id.ToString(),
            ["Mode"] = "CarteEnLigne",
            ["Titulaire"] = "Yassine Ait El Gazzar",
            ["NumeroCarte"] = "4242 4242 4242 4242",
            ["Expiration"] = $"12/{(DateTime.Today.Year + 2) % 100:D2}",
            ["Cryptogramme"] = "123",
        });
        Assert.Equal(HttpStatusCode.Redirect, paiement.StatusCode);
        Assert.Equal($"/Reservations/Details/{id}", paiement.Headers.Location!.OriginalString);

        // Payée en totalité : confirmée automatiquement, avec le paiement de 270 DH et l'e-mail de confirmation.
        Assert.Equal(StatutReservation.Confirmee, await StatutAsync(id));
        var montant = await _site.AvecBaseAsync(db => db.Paiements.Where(p => p.ReservationId == id).Select(p => p.Montant).SingleAsync());
        Assert.Equal(270m, montant);
        Assert.Contains(_site.Emails.Envoyes, e => e.Destinataire == "yassine@exemple.fr");

        var details = await client.GetStringAsync($"/Reservations/Details/{id}");
        Assert.Contains("Réservation confirmée", details);
        Assert.Contains("Télécharger le bon (PDF)", details);

        var qr = await client.GetAsync($"/Reservations/QrCode/{id}");
        Assert.Equal("image/png", qr.Content.Headers.ContentType!.MediaType);

        var bon = await client.GetAsync($"/Reservations/Bon/{id}");
        Assert.Equal("application/pdf", bon.Content.Headers.ContentType!.MediaType);
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(await bon.Content.ReadAsByteArrayAsync(), 0, 4));
    }

    [Fact]
    public async Task Paiement_CarteInvalide_EstRefuse_EtLaReservationResteEnAttente()
    {
        var client = await _site.InscrireAsync();
        var id = await client.ReserverAsync(_donnees.TypeSimpleId, Arrivee, Depart);

        var reponse = await client.EnvoyerFormulaireAsync($"/Reservations/Paiement/{id}", new Dictionary<string, string>
        {
            ["ReservationId"] = id.ToString(),
            ["Mode"] = "CarteEnLigne",
            ["Titulaire"] = "Yassine Ait El Gazzar",
            ["NumeroCarte"] = "4242 4242 4242 4241",
            ["Expiration"] = "01/20",
            ["Cryptogramme"] = "12",
        });

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        var html = WebUtility.HtmlDecode(await reponse.Content.ReadAsStringAsync());
        Assert.Contains("Le numéro de carte n'est pas valide.", html);
        Assert.Contains("la carte est expirée", html);
        Assert.DoesNotContain("4242 4242 4242 4241", html); // le numéro saisi n'est pas réaffiché
        Assert.Equal(StatutReservation.EnAttente, await StatutAsync(id));
        Assert.Equal(0, await _site.AvecBaseAsync(db => db.Paiements.CountAsync()));
    }

    [Fact]
    public async Task ReglementALArrivee_LaReservationResteEnAttenteSansPaiement()
    {
        var client = await _site.InscrireAsync();
        var id = await client.ReserverAsync(_donnees.TypeSimpleId, Arrivee, Depart);

        var reponse = await client.EnvoyerFormulaireAsync($"/Reservations/Paiement/{id}", new Dictionary<string, string>
        {
            ["ReservationId"] = id.ToString(),
            ["Mode"] = "SurPlace",
        });

        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        Assert.Equal(StatutReservation.EnAttente, await StatutAsync(id));
        Assert.Contains("En attente", await client.GetStringAsync("/Reservations"));
    }

    [Fact]
    public async Task DerniereChambreDuType_UnDeuxiemeClientNePeutPlusLaReserver()
    {
        var yassine = await _site.InscrireAsync();
        await yassine.ReserverAsync(_donnees.TypeSimpleId, Arrivee, Depart);

        var mohamed = await _site.InscrireAsync("mohamed@exemple.fr", "Mohamed");
        var reponse = await mohamed.GetAsync($"/Reservations/Nouvelle?typeChambreId={_donnees.TypeSimpleId}&arrivee={Arrivee:yyyy-MM-dd}&depart={Depart:yyyy-MM-dd}");

        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        Assert.StartsWith("/Chambres/Recherche", reponse.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task UnClient_NePeutPasVoirNiAnnulerLaReservationDUnAutre()
    {
        var yassine = await _site.InscrireAsync();
        var id = await yassine.ReserverAsync(_donnees.TypeDoubleId, Arrivee, Depart);

        var mohamed = await _site.InscrireAsync("mohamed@exemple.fr", "Mohamed");
        Assert.Equal(HttpStatusCode.NotFound, (await mohamed.GetAsync($"/Reservations/Details/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await mohamed.GetAsync($"/Reservations/QrCode/{id}")).StatusCode);

        var annulation = await mohamed.EnvoyerFormulaireAsync("/Reservations", new Dictionary<string, string>(), $"/Reservations/Annuler/{id}");
        Assert.Equal(HttpStatusCode.NotFound, annulation.StatusCode);
        Assert.Equal(StatutReservation.EnAttente, await StatutAsync(id));
    }

    [Fact]
    public async Task Annulation_ApresPaiement_RembourseLeClient()
    {
        var client = await _site.InscrireAsync();
        var id = await client.ReserverAsync(_donnees.TypeSimpleId, Arrivee, Depart);
        await client.EnvoyerFormulaireAsync($"/Reservations/Paiement/{id}", new Dictionary<string, string>
        {
            ["ReservationId"] = id.ToString(), ["Mode"] = "CarteEnLigne", ["Titulaire"] = "Yassine Ait El Gazzar",
            ["NumeroCarte"] = "4242424242424242", ["Expiration"] = $"12/{(DateTime.Today.Year + 1) % 100:D2}", ["Cryptogramme"] = "123",
        });

        var reponse = await client.EnvoyerFormulaireAsync($"/Reservations/Details/{id}", new Dictionary<string, string>(), $"/Reservations/Annuler/{id}");

        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        Assert.Equal(StatutReservation.Annulee, await StatutAsync(id));
        var statutPaiement = await _site.AvecBaseAsync(db => db.Paiements.Where(p => p.ReservationId == id).Select(p => p.Statut).SingleAsync());
        Assert.Equal(StatutPaiement.Rembourse, statutPaiement);
    }

    [Fact]
    public async Task Profil_ModificationDuNom_EstEnregistree()
    {
        var client = await _site.InscrireAsync();
        var reponse = await client.EnvoyerFormulaireAsync("/Compte/Profil", new Dictionary<string, string>
        {
            ["Prenom"] = "Yassin", ["Nom"] = "Ait El Gazzar", ["Email"] = "yassine@exemple.fr", ["Telephone"] = "",
        });

        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        Assert.Contains("Yassin Ait El Gazzar", await client.GetStringAsync("/Compte/Profil"));
    }

    private Task<StatutReservation> StatutAsync(int id)
        => _site.AvecBaseAsync(db => db.Reservations.Where(r => r.Id == id).Select(r => r.Statut).SingleAsync());
}
