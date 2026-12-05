using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace HotelReservation.Data.Context;

/// <summary>
/// Utilisée uniquement par les commandes « dotnet ef » (migrations) pour créer le contexte
/// sans démarrer une application web. La chaîne peut être remplacée par la variable
/// d'environnement HOTEL_DB_CONNECTION.
/// </summary>
public class HotelDbContextFactory : IDesignTimeDbContextFactory<HotelDbContext>
{
    public const string ConnexionParDefaut =
        "Server=(localdb)\\mssqllocaldb;Database=HotelReservationDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

    public HotelDbContext CreateDbContext(string[] args)
    {
        var connexion = Environment.GetEnvironmentVariable("HOTEL_DB_CONNECTION") ?? ConnexionParDefaut;
        var options = new DbContextOptionsBuilder<HotelDbContext>()
            .UseSqlServer(connexion)
            .Options;
        return new HotelDbContext(options);
    }
}
