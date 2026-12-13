using Microsoft.EntityFrameworkCore;
using MySql.EntityFrameworkCore.Extensions;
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
        "Server=localhost;Port=3306;Database=hotel_reservation;User=root;Password=VotreMotDePasse;";

    public HotelDbContext CreateDbContext(string[] args)
    {
        var connexion = Environment.GetEnvironmentVariable("HOTEL_DB_CONNECTION") ?? ConnexionParDefaut;
        var options = new DbContextOptionsBuilder<HotelDbContext>()
            .UseMySQL(connexion)
            .Options;
        return new HotelDbContext(options);
    }
}
