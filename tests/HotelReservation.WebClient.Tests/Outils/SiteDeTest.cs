using System.Net;
using System.Text.RegularExpressions;
using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using HotelReservation.Services.Implementations;
using HotelReservation.Services.Interfaces;
using HotelReservation.WebClient.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HotelReservation.WebClient.Tests.Outils;

/// <summary>
/// Le vrai site (Program.cs, contrôleurs, vues, cookies, anti-CSRF) servi en mémoire, branché sur une base
/// SQLite en mémoire à la place de MySQL, et sans envoi d'e-mail réel. Une base neuve par test.
/// </summary>
public sealed class SiteDeTest : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connexion = new("DataSource=:memory:");

    public FauxEmailService Emails { get; } = new();

    public SiteDeTest()
    {
        _connexion.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting(InitialisationBase.CleAppliquerMigrations, "false");
        builder.ConfigureServices(services =>
        {
            // Remplace la configuration MySQL d'AddHotelData par SQLite.
            services.RemoveAll<DbContextOptions<HotelDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<HotelDbContext>));
            services.AddDbContext<HotelDbContext>(options => options.UseSqlite(_connexion));

            services.RemoveAll<IEmailService>();
            services.AddSingleton<IEmailService>(Emails);
            services.RemoveAll<IHachageMotDePasse>();
            services.AddSingleton<IHachageMotDePasse>(new BCryptHachageMotDePasse(facteurTravail: 4));
        });
    }

    /// <summary>Client HTTP qui garde les cookies mais ne suit pas les redirections (pour pouvoir les vérifier).</summary>
    public HttpClient NouveauNavigateur()
        => CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

    /// <summary>Crée les tables et ajoute 2 types de chambres (Simple 60 DH, Double 90 DH) et 3 chambres.</summary>
    public async Task<DonneesDeTest> PreparerBaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelDbContext>();
        await db.Database.EnsureCreatedAsync();

        var simple = new TypeChambre { Nom = "Simple", Description = "Lit simple.", PrixParNuit = 60m, Capacite = 1 };
        var double_ = new TypeChambre { Nom = "Double", Description = "Lit queen size.", PrixParNuit = 90m, Capacite = 2 };
        db.TypesChambre.AddRange(simple, double_);
        db.Chambres.AddRange(
            new Chambre { Numero = "101", Etage = 1, TypeChambre = simple },
            new Chambre { Numero = "201", Etage = 2, TypeChambre = double_ },
            new Chambre { Numero = "202", Etage = 2, TypeChambre = double_ });
        await db.SaveChangesAsync();
        return new DonneesDeTest(simple.Id, double_.Id);
    }

    public async Task<T> AvecBaseAsync<T>(Func<HotelDbContext, Task<T>> requete)
    {
        using var scope = Services.CreateScope();
        return await requete(scope.ServiceProvider.GetRequiredService<HotelDbContext>());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connexion.Dispose();
    }
}

public record DonneesDeTest(int TypeSimpleId, int TypeDoubleId);

/// <summary>Remplace le serveur SMTP : garde les e-mails en mémoire.</summary>
public sealed class FauxEmailService : IEmailService
{
    public List<(string Destinataire, string Sujet)> Envoyes { get; } = [];

    public Task EnvoyerAsync(string destinataireEmail, string destinataireNom, string sujet, string corpsHtml)
    {
        lock (Envoyes)
            Envoyes.Add((destinataireEmail, sujet));
        return Task.CompletedTask;
    }
}

/// <summary>Petites aides pour remplir les formulaires comme un navigateur.</summary>
public static partial class Navigation
{
    /// <summary>Ouvre la page, lit le jeton anti-CSRF du formulaire puis envoie les champs.</summary>
    public static async Task<HttpResponseMessage> EnvoyerFormulaireAsync(
        this HttpClient client, string urlPage, IDictionary<string, string> champs, string? urlAction = null)
    {
        var page = await client.GetAsync(urlPage);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var html = await page.Content.ReadAsStringAsync();
        var jeton = JetonAntiCsrf().Match(html);
        Assert.True(jeton.Success, $"Aucun jeton anti-CSRF trouvé sur {urlPage}.");

        var donnees = new Dictionary<string, string>(champs) { ["__RequestVerificationToken"] = WebUtility.HtmlDecode(jeton.Groups[1].Value) };
        return await client.PostAsync(urlAction ?? urlPage, new FormUrlEncodedContent(donnees));
    }

    public static async Task<HttpClient> InscrireAsync(this SiteDeTest site, string email = "yassine@exemple.fr", string prenom = "Yassine")
    {
        var client = site.NouveauNavigateur();
        var reponse = await client.EnvoyerFormulaireAsync("/Compte/Inscription", new Dictionary<string, string>
        {
            ["Prenom"] = prenom,
            ["Nom"] = "Ait El Gazzar",
            ["Email"] = email,
            ["Telephone"] = "0612345678",
            ["MotDePasse"] = "Client1234",
            ["Confirmation"] = "Client1234",
        });
        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        return client;
    }

    /// <summary>Réserve une chambre du type donné et renvoie le numéro de la réservation (lu dans la redirection vers le paiement).</summary>
    public static async Task<int> ReserverAsync(this HttpClient client, int typeChambreId, DateTime arrivee, DateTime depart, int personnes = 1)
    {
        var url = $"/Reservations/Nouvelle?typeChambreId={typeChambreId}&arrivee={arrivee:yyyy-MM-dd}&depart={depart:yyyy-MM-dd}&personnes={personnes}";
        var reponse = await client.EnvoyerFormulaireAsync(url, new Dictionary<string, string>
        {
            ["TypeChambreId"] = typeChambreId.ToString(),
            ["Arrivee"] = arrivee.ToString("yyyy-MM-dd"),
            ["Depart"] = depart.ToString("yyyy-MM-dd"),
            ["Personnes"] = personnes.ToString(),
            ["AccepteConditions"] = "true",
        }, "/Reservations/Nouvelle");

        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        var location = reponse.Headers.Location!.OriginalString;
        Assert.StartsWith("/Reservations/Paiement/", location);
        return int.Parse(location["/Reservations/Paiement/".Length..]);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex JetonAntiCsrf();
}
