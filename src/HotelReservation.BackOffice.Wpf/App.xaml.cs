using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.BackOffice.Wpf.ViewModels;
using HotelReservation.BackOffice.Wpf.Views;
using HotelReservation.Data;
using HotelReservation.Services;
using HotelReservation.Services.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;

namespace HotelReservation.BackOffice.Wpf;

/// <summary>
/// Démarrage du back-office de bureau : configuration (appsettings.json), journalisation dans des fichiers
/// (Serilog), injection de dépendances, création de la base MySQL, puis fenêtre de connexion.
/// </summary>
public partial class App : Application
{
    private IHost? _hote;
    private ILogger<App>? _logger;
    private FenetrePrincipale? _fenetrePrincipale;

    /// <summary>Dossier des fichiers log : « logs » à côté de l'exécutable.</summary>
    public static string DossierLogs => Path.Combine(AppContext.BaseDirectory, "logs");

    public static IServiceProvider Services => ((App)Current)._hote!.Services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        // Affichage à la française : dates jj/mm/aaaa, nombres avec virgule.
        var francais = new CultureInfo("fr-FR");
        CultureInfo.DefaultThreadCurrentCulture = francais;
        CultureInfo.DefaultThreadCurrentUICulture = francais;
        Thread.CurrentThread.CurrentCulture = francais;
        Thread.CurrentThread.CurrentUICulture = francais;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(francais.IetfLanguageTag)));

        DispatcherUnhandledException += ErreurNonGeree;

        try
        {
            _hote = ConstruireHote(e.Args);
            await _hote.StartAsync();
            _logger = Services.GetRequiredService<ILogger<App>>();
            _logger.LogInformation("Démarrage du back-office WPF (environnement {Environnement}).", Services.GetRequiredService<IHostEnvironment>().EnvironmentName);

            var configuration = Services.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();
            await InitialisationBase.InitialiserAsync(Services, configuration, _logger);
        }
        catch (Exception ex)
        {
            _logger?.LogCritical(ex, "Démarrage impossible.");
            MessageBox.Show(
                "Le back-office ne peut pas démarrer.\n\n" + ex.GetBaseException().Message
                + "\n\nVérifiez que le service MySQL (MySQL80) est démarré, puis l'utilisateur et le mot de passe de "
                + "« ConnectionStrings:HotelReservationDb » dans appsettings.json.\n\nDétails dans : " + DossierLogs,
                "Hôtel - Back-office", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        Services.GetRequiredService<SessionUtilisateur>().Deconnecte += raison => Dispatcher.Invoke(() => RetourConnexion(raison));
        AfficherConnexion(null);
    }

    private static IHost ConstruireHote(string[] arguments)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = arguments,
            ContentRootPath = AppContext.BaseDirectory,
        });

        builder.Services.AddSerilog((_, journal) => journal
            .ReadFrom.Configuration(builder.Configuration)
            .Enrich.FromLogContext()
            .WriteTo.File(
                Path.Combine(DossierLogs, "backoffice-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 31,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}"));

        // Projets Data et Services réutilisés tels quels (même base MySQL que le site client).
        builder.Services.AddHotelData(builder.Configuration);
        builder.Services.AddHotelServices(builder.Configuration);

        // Outils de l'application.
        builder.Services.AddSingleton<Metier>();
        builder.Services.AddSingleton<SessionUtilisateur>();
        builder.Services.AddSingleton<Navigation>();
        builder.Services.AddSingleton<Notifications>();
        builder.Services.AddSingleton<IDialogues, Dialogues>();
        builder.Services.AddSingleton<Contexte>();

        // Écrans (un nouvel objet à chaque ouverture).
        builder.Services.AddTransient<ConnexionViewModel>();
        builder.Services.AddTransient<PrincipalViewModel>();
        builder.Services.AddTransient<TableauDeBordViewModel>();
        builder.Services.AddTransient<ReservationsViewModel>();
        builder.Services.AddTransient<ReservationDetailsViewModel>();
        builder.Services.AddTransient<NouvelleReservationViewModel>();
        builder.Services.AddTransient<ReceptionViewModel>();
        builder.Services.AddTransient<ClientsViewModel>();
        builder.Services.AddTransient<ClientDetailsViewModel>();
        builder.Services.AddTransient<PaiementsViewModel>();
        builder.Services.AddTransient<ChambresViewModel>();
        builder.Services.AddTransient<ChambreDetailsViewModel>();
        builder.Services.AddTransient<TypesChambreViewModel>();
        builder.Services.AddTransient<UtilisateursViewModel>();
        builder.Services.AddTransient<AlertesViewModel>();

        return builder.Build();
    }

    private void AfficherConnexion(string? message)
    {
        var modele = Services.GetRequiredService<ConnexionViewModel>();
        modele.AfficherMessage(message);
        var fenetre = new FenetreConnexion { DataContext = modele };
        var connecte = false;

        modele.Connecte += async () =>
        {
            connecte = true;
            var principal = Services.GetRequiredService<PrincipalViewModel>();
            _fenetrePrincipale = new FenetrePrincipale { DataContext = principal };
            _fenetrePrincipale.Closed += (_, _) =>
            {
                principal.Arreter();
                // Fenêtre fermée par l'utilisateur (et non par une déconnexion) : on quitte l'application.
                if (_fenetrePrincipale is not null)
                    Shutdown();
            };
            MainWindow = _fenetrePrincipale;
            _fenetrePrincipale.Show();
            fenetre.Close();
            await principal.DemarrerAsync();
        };
        fenetre.Closed += (_, _) =>
        {
            if (!connecte)
                Shutdown();
        };

        MainWindow = fenetre;
        fenetre.Show();
    }

    private void RetourConnexion(string? raison)
    {
        Services.GetRequiredService<Navigation>().Vider();
        var fenetre = _fenetrePrincipale;
        _fenetrePrincipale = null;
        AfficherConnexion(raison);
        // Ferme les fenêtres modales éventuellement ouvertes, puis la fenêtre principale.
        foreach (var autre in Windows.OfType<Window>().Where(w => w != MainWindow && w != fenetre).ToList())
            autre.Close();
        fenetre?.Close();
    }

    /// <summary>Dernier filet de sécurité : l'erreur est écrite dans le fichier log et l'application continue.</summary>
    private void ErreurNonGeree(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        if (e.Exception is RegleMetierException or EntiteIntrouvableException)
        {
            MessageBox.Show(e.Exception.Message, "Hôtel - Back-office", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        _logger?.LogError(e.Exception, "Erreur non gérée.");
        MessageBox.Show("Une erreur inattendue est survenue :\n" + e.Exception.GetBaseException().Message + "\n\nDétails dans : " + DossierLogs,
            "Hôtel - Back-office", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        _logger?.LogInformation("Fermeture du back-office WPF.");
        if (_hote is not null)
        {
            await _hote.StopAsync(TimeSpan.FromSeconds(2));
            _hote.Dispose();
        }
        await Log.CloseAndFlushAsync();
        base.OnExit(e);
    }
}
