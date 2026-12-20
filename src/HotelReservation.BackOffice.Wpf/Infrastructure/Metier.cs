using HotelReservation.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace HotelReservation.BackOffice.Wpf.Infrastructure;

/// <summary>
/// Accès à la couche Services depuis les écrans. Chaque appel ouvre une portée (scope) avec son propre
/// HotelDbContext, comme une requête HTTP dans le back-office web : les données sont toujours relues
/// depuis MySQL et deux opérations ne partagent jamais le même contexte.
/// </summary>
public class Metier(IServiceScopeFactory fabrique)
{
    public async Task<T> ExecuterAsync<T>(Func<ServicesMetier, Task<T>> action)
    {
        await using var portee = fabrique.CreateAsyncScope();
        return await action(new ServicesMetier(portee.ServiceProvider));
    }

    public async Task ExecuterAsync(Func<ServicesMetier, Task> action)
    {
        await using var portee = fabrique.CreateAsyncScope();
        await action(new ServicesMetier(portee.ServiceProvider));
    }
}

/// <summary>Les services métier d'une portée (projet HotelReservation.Services, réutilisé tel quel).</summary>
public class ServicesMetier(IServiceProvider fournisseur)
{
    public IReservationService Reservations => fournisseur.GetRequiredService<IReservationService>();
    public IChambreService Chambres => fournisseur.GetRequiredService<IChambreService>();
    public ITypeChambreService TypesChambre => fournisseur.GetRequiredService<ITypeChambreService>();
    public IClientService Clients => fournisseur.GetRequiredService<IClientService>();
    public IPaiementService Paiements => fournisseur.GetRequiredService<IPaiementService>();
    public IUtilisateurService Utilisateurs => fournisseur.GetRequiredService<IUtilisateurService>();
    public IAlerteService Alertes => fournisseur.GetRequiredService<IAlerteService>();
    public ITableauDeBordService TableauDeBord => fournisseur.GetRequiredService<ITableauDeBordService>();
    public IDocumentPdfService Documents => fournisseur.GetRequiredService<IDocumentPdfService>();
    public IExportExcelService Exports => fournisseur.GetRequiredService<IExportExcelService>();
    public IImportService Imports => fournisseur.GetRequiredService<IImportService>();
    public IQrCodeService QrCodes => fournisseur.GetRequiredService<IQrCodeService>();
}
