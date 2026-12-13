using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Implementations;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Options;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace HotelReservation.Services.Tests.Outils;

/// <summary>
/// Base SQLite en mémoire (vraie base relationnelle : index uniques, transactions) recréée pour chaque test,
/// avec les services branchés comme dans l'application.
/// </summary>
public abstract class BaseDeTest : IDisposable
{
    /// <summary>« Aujourd'hui » pour tous les tests : 1er juin 2026.</summary>
    protected static readonly DateTime Aujourdhui = new(2026, 6, 1);

    private readonly SqliteConnection _connexion;

    protected BaseDeTest()
    {
        _connexion = new SqliteConnection("DataSource=:memory:");
        _connexion.Open();
        Db = NouveauContexte();
        Db.Database.EnsureCreated();

        Alertes = new AlerteService(Db, Horloge);
        Reservations = new ReservationService(Db, Alertes, Emails, Horloge, NullLogger<ReservationService>.Instance);
        Paiements = new PaiementService(Db, Reservations, Alertes, Horloge);
        Chambres = new ChambreService(Db, Horloge);
        TypesChambre = new TypeChambreService(Db);
        Clients = new ClientService(Db, Hachage, Horloge);
        Utilisateurs = new UtilisateurService(Db, Hachage);
        TableauDeBord = new TableauDeBordService(Db, Horloge);
        QrCodes = new QrCodeService();
        DocumentsPdf = new DocumentPdfService(Db, QrCodes, Microsoft.Extensions.Options.Options.Create(new HotelOptions { Nom = "Hôtel de test" }), Horloge);
        ExportsExcel = new ExportExcelService(Db, Reservations, Horloge);
    }

    protected HotelDbContext Db { get; }
    protected HorlogeFixe Horloge { get; } = new(new DateTimeOffset(Aujourdhui.AddHours(10), TimeSpan.Zero));
    protected FauxEmailService Emails { get; } = new();

    /// <summary>Facteur de travail minimal pour que les tests restent rapides.</summary>
    protected IHachageMotDePasse Hachage { get; } = new BCryptHachageMotDePasse(facteurTravail: 4);

    protected IAlerteService Alertes { get; }
    protected IReservationService Reservations { get; }
    protected IPaiementService Paiements { get; }
    protected IChambreService Chambres { get; }
    protected ITypeChambreService TypesChambre { get; }
    protected IClientService Clients { get; }
    protected IUtilisateurService Utilisateurs { get; }
    protected ITableauDeBordService TableauDeBord { get; }
    protected IQrCodeService QrCodes { get; }
    protected IDocumentPdfService DocumentsPdf { get; }
    protected IExportExcelService ExportsExcel { get; }

    /// <summary>Second contexte sur la même base, pour relire ce qui a vraiment été enregistré.</summary>
    protected HotelDbContext NouveauContexte()
        => new(new DbContextOptionsBuilder<HotelDbContext>().UseSqlite(_connexion).Options);

    protected static DateTime Jour(int decalage) => Aujourdhui.AddDays(decalage);

    protected async Task<TypeChambre> AjouterTypeAsync(string nom = "Double", decimal prixParNuit = 100m, int capacite = 2)
    {
        var type = new TypeChambre { Nom = nom, PrixParNuit = prixParNuit, Capacite = capacite };
        Db.TypesChambre.Add(type);
        await Db.SaveChangesAsync();
        return type;
    }

    protected async Task<Chambre> AjouterChambreAsync(string numero, TypeChambre type, bool estDisponible = true)
    {
        var chambre = new Chambre { Numero = numero, Etage = 1, TypeChambreId = type.Id, EstDisponible = estDisponible };
        Db.Chambres.Add(chambre);
        await Db.SaveChangesAsync();
        return chambre;
    }

    protected async Task<Client> AjouterClientAsync(string email = "yassine@exemple.fr")
    {
        var client = new Client { Nom = "Ait El Gazzar", Prenom = "Yassine", Email = email, MotDePasseHash = Hachage.Hacher("motdepasse1") };
        Db.Clients.Add(client);
        await Db.SaveChangesAsync();
        return client;
    }

    protected async Task<Utilisateur> AjouterUtilisateurAsync(string email, RoleUtilisateur role)
    {
        var utilisateur = new Utilisateur { Nom = "Zahir", Prenom = "Abderrahman", Email = email, Role = role, MotDePasseHash = Hachage.Hacher("motdepasse1") };
        Db.Utilisateurs.Add(utilisateur);
        await Db.SaveChangesAsync();
        return utilisateur;
    }

    public void Dispose()
    {
        Db.Dispose();
        _connexion.Dispose();
        GC.SuppressFinalize(this);
    }
}
