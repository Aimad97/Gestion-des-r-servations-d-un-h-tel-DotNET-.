using HotelReservation.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.WebClient.Infrastructure;

/// <summary>
/// Au démarrage du site, crée la base MySQL ou applique les migrations manquantes, pour que le site fonctionne
/// même s'il est lancé avant le back office. Les comptes du personnel et les données de démonstration restent
/// créés par le back office.
/// </summary>
public static class InitialisationBase
{
    /// <summary>Clé de configuration ; mettez-la à false pour ne jamais modifier la base depuis le site.</summary>
    public const string CleAppliquerMigrations = "Initialisation:AppliquerMigrations";

    public static async Task InitialiserAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        if (!configuration.GetValue(CleAppliquerMigrations, true))
            return;

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelDbContext>();

        try
        {
            await db.Database.MigrateAsync();
        }
        catch (Exception ex) when (TrouverErreurMySql(ex) is { } erreur)
        {
            logger.LogCritical(ex, "{Message}", erreur.Number switch
            {
                1045 => "MySQL refuse la connexion (utilisateur ou mot de passe incorrect). Corrigez « User » et « Password » dans "
                        + "la chaîne « ConnectionStrings:HotelReservationDb » de src/HotelReservation.WebClient/appsettings.json.",
                1050 => $"La base MySQL contient déjà des tables créées en dehors de l'application : {erreur.Message}. "
                        + "Supprimez l'ancienne base (DROP DATABASE) ou changez « Database= » dans la chaîne de connexion.",
                _ => $"Erreur MySQL {erreur.Number} : {erreur.Message}. Vérifiez que le service MySQL (MySQL80) est démarré, puis l'utilisateur "
                     + "et le mot de passe de la chaîne « ConnectionStrings:HotelReservationDb » dans appsettings.json.",
            });
            throw;
        }
    }

    private static MySql.Data.MySqlClient.MySqlException? TrouverErreurMySql(Exception? ex)
    {
        for (; ex is not null; ex = ex.InnerException)
            if (ex is MySql.Data.MySqlClient.MySqlException mysql)
                return mysql;
        return null;
    }
}
