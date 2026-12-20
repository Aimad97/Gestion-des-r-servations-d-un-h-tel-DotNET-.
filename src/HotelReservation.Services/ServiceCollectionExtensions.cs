using HotelReservation.Services.Implementations;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HotelReservation.Services;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Enregistre la couche métier. À appeler après <c>AddHotelData</c> dans Program.cs :
    /// <code>builder.Services.AddHotelServices(builder.Configuration);</code>
    /// </summary>
    public static IServiceCollection AddHotelServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.Section));
        services.Configure<HotelOptions>(configuration.GetSection(HotelOptions.Section));

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IHachageMotDePasse>(new BCryptHachageMotDePasse());
        services.AddSingleton<ILimiteurConnexion, LimiteurConnexion>();
        services.AddTransient<IEmailService, MailKitEmailService>();

        services.AddScoped<IAlerteService, AlerteService>();
        services.AddScoped<ITypeChambreService, TypeChambreService>();
        services.AddScoped<IChambreService, ChambreService>();
        services.AddScoped<IClientService, ClientService>();
        services.AddScoped<IUtilisateurService, UtilisateurService>();
        services.AddScoped<IReservationService, ReservationService>();
        services.AddScoped<IPaiementService, PaiementService>();
        services.AddScoped<ITableauDeBordService, TableauDeBordService>();

        services.AddSingleton<IQrCodeService, QrCodeService>();
        services.AddScoped<IDocumentPdfService, DocumentPdfService>();
        services.AddScoped<IExportExcelService, ExportExcelService>();
        services.AddScoped<IImportService, ImportService>();

        return services;
    }
}
