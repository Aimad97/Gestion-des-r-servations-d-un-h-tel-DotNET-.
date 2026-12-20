using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.BackOffice.Wpf.Infrastructure;

/// <summary>Paramètres de la section « Initialisation » de appsettings.json.</summary>
public class InitialisationOptions
{
    public const string Section = "Initialisation";

    /// <summary>Compte administrateur créé au premier démarrage, quand la base ne contient aucun utilisateur.</summary>
    public string AdminEmail { get; set; } = "admin@hotel.local";
    public string AdminMotDePasse { get; set; } = string.Empty;

    /// <summary>Vrai : ajoute des types de chambres, des chambres, des clients et des réservations d'exemple dans une base vide.</summary>
    public bool DonneesDemo { get; set; }
}

/// <summary>Applique les migrations puis crée le premier administrateur (et les données de démonstration si demandé).</summary>
public static class InitialisationBase
{
    public static async Task InitialiserAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        using var scope = services.CreateScope();
        var fournisseur = scope.ServiceProvider;
        var db = fournisseur.GetRequiredService<HotelDbContext>();
        var options = configuration.GetSection(InitialisationOptions.Section).Get<InitialisationOptions>() ?? new();

        try
        {
            await db.Database.MigrateAsync();
        }
        catch (Exception ex) when (ex is MySql.Data.MySqlClient.MySqlException || ex.InnerException is MySql.Data.MySqlClient.MySqlException)
        {
            logger.LogCritical(ex,
                "Connexion à MySQL impossible. Vérifiez que le service MySQL (MySQL80) est démarré, puis l'utilisateur et le mot de passe "
                + "de la chaîne « ConnectionStrings:HotelReservationDb » dans appsettings.json.");
            throw;
        }

        if (!await db.Utilisateurs.AnyAsync())
        {
            if (string.IsNullOrWhiteSpace(options.AdminMotDePasse))
            {
                logger.LogWarning("Aucun utilisateur en base et Initialisation:AdminMotDePasse est vide : aucun administrateur n'a été créé.");
            }
            else
            {
                await fournisseur.GetRequiredService<IUtilisateurService>().CreerUtilisateurAsync(
                    new NouvelUtilisateur("Administrateur", "Compte", options.AdminEmail, options.AdminMotDePasse, RoleUtilisateur.Administrateur));
                logger.LogWarning("Compte administrateur initial créé : {Email}. Changez son mot de passe après la première connexion.", options.AdminEmail);
            }
        }

        if (options.DonneesDemo && !await db.TypesChambre.AnyAsync())
        {
            await AjouterDonneesDemoAsync(fournisseur);
            logger.LogInformation("Données de démonstration ajoutées.");
        }
    }

    private static async Task AjouterDonneesDemoAsync(IServiceProvider fournisseur)
    {
        var types = fournisseur.GetRequiredService<ITypeChambreService>();
        var chambres = fournisseur.GetRequiredService<IChambreService>();
        var clients = fournisseur.GetRequiredService<IClientService>();
        var utilisateurs = fournisseur.GetRequiredService<IUtilisateurService>();
        var reservations = fournisseur.GetRequiredService<IReservationService>();
        var paiements = fournisseur.GetRequiredService<IPaiementService>();
        var aujourdhui = fournisseur.GetRequiredService<TimeProvider>().GetLocalNow().Date;

        var simple = await types.AjouterTypeAsync(new TypeChambre { Nom = "Simple", Description = "Chambre pour une personne avec lit simple.", PrixParNuit = 450m, Capacite = 1 });
        var double_ = await types.AjouterTypeAsync(new TypeChambre { Nom = "Double", Description = "Chambre double avec lit queen size.", PrixParNuit = 650m, Capacite = 2 });
        var familiale = await types.AjouterTypeAsync(new TypeChambre { Nom = "Familiale", Description = "Deux lits doubles, idéale pour les familles.", PrixParNuit = 950m, Capacite = 4 });
        var suite = await types.AjouterTypeAsync(new TypeChambre { Nom = "Suite", Description = "Suite avec salon séparé et vue.", PrixParNuit = 1500m, Capacite = 3 });

        var liste = new List<Chambre>();
        foreach (var (numero, etage, type) in new[]
        {
            ("101", 1, simple), ("102", 1, simple), ("103", 1, double_), ("104", 1, double_),
            ("201", 2, double_), ("202", 2, double_), ("203", 2, familiale), ("204", 2, familiale),
            ("301", 3, suite), ("302", 3, suite),
        })
        {
            liste.Add(await chambres.AjouterChambreAsync(new Chambre { Numero = numero, Etage = etage, TypeChambreId = type.Id }));
        }
        await chambres.ModifierDisponibiliteAsync(liste[^1].Id, false); // 302 en travaux

        await utilisateurs.CreerUtilisateurAsync(new NouvelUtilisateur("Zahir", "Abderrahman", "reception@hotel.local", "Reception123", RoleUtilisateur.Employe));

        var yassine = await clients.CreerCompteAsync(new InscriptionClient("Ait El Gazzar", "Yassine", "yassine.aitelgazzar@exemple.fr", "0612345678", "Client1234"));
        var mohamed = await clients.CreerCompteAsync(new InscriptionClient("Youssouf", "Mohamed Amine", "mohamed.youssouf@exemple.fr", "0698765432", "Client1234"));
        var bader = await clients.CreerCompteAsync(new InscriptionClient("Choukri", "Bader", "bader.choukri@exemple.fr", null, "Client1234"));
        var abderrahman = await clients.CreerCompteAsync(new InscriptionClient("Zahir", "Abderrahman", "abderrahman.zahir@exemple.fr", null, "Client1234"));

        // Yassine arrive aujourd'hui (payée, donc confirmée), Mohamed est en séjour... à partir d'aujourd'hui aussi mais en attente,
        // Bader a une réservation future avec un acompte, Abderrahman une réservation future confirmée.
        var r1 = await reservations.CreerReservationAsync(new DemandeReservation(yassine.Id, liste[2].Id, aujourdhui, aujourdhui.AddDays(3)));
        await paiements.EnregistrerPaiementAsync(r1.Id, 1950m, ModePaiement.CarteBancaire);

        await reservations.CreerReservationAsync(new DemandeReservation(mohamed.Id, liste[6].Id, aujourdhui, aujourdhui.AddDays(2)));

        var r3 = await reservations.CreerReservationAsync(new DemandeReservation(bader.Id, liste[8].Id, aujourdhui.AddDays(5), aujourdhui.AddDays(8)));
        await paiements.EnregistrerPaiementAsync(r3.Id, 1500m, ModePaiement.Virement);

        var r4 = await reservations.CreerReservationAsync(new DemandeReservation(abderrahman.Id, liste[4].Id, aujourdhui.AddDays(10), aujourdhui.AddDays(12)));
        await reservations.ConfirmerReservationAsync(r4.Id);
    }
}
