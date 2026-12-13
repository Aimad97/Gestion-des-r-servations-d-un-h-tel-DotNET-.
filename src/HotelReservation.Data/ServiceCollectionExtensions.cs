using HotelReservation.Data.Context;
using Microsoft.EntityFrameworkCore;
using MySql.EntityFrameworkCore.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HotelReservation.Data;

public static class ServiceCollectionExtensions
{
    /// <summary>Enregistre HotelDbContext (MySQL) avec la chaîne de connexion « HotelReservationDb ».</summary>
    public static IServiceCollection AddHotelData(this IServiceCollection services, IConfiguration configuration)
    {
        var connexion = configuration.GetConnectionString("HotelReservationDb")
            ?? throw new InvalidOperationException("La chaîne de connexion 'HotelReservationDb' est introuvable.");

        services.AddDbContext<HotelDbContext>(options => options.UseMySQL(connexion));
        return services;
    }
}
