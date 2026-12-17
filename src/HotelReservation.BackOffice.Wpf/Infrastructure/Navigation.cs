using CommunityToolkit.Mvvm.ComponentModel;
using HotelReservation.BackOffice.Wpf.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HotelReservation.BackOffice.Wpf.Infrastructure;

/// <summary>
/// Navigation entre les écrans de la fenêtre principale (l'équivalent des URL du web) avec un historique
/// pour le bouton « Retour ». Chaque écran est un ViewModel affiché par son DataTemplate (voir App.xaml).
/// </summary>
public partial class Navigation(IServiceProvider services, SessionUtilisateur session, Metier metier, ILogger<Navigation> logger) : ObservableObject
{
    private const int TailleHistorique = 30;
    private readonly LinkedList<PageBase> _historique = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutRevenir))]
    private PageBase? _pageCourante;

    public bool PeutRevenir => _historique.Count > 0;

    /// <summary>Ouvre un écran. <paramref name="racine"/> = vrai depuis le menu : l'historique repart de zéro.</summary>
    public async Task AllerAsync<T>(Action<T>? preparer = null, bool racine = false) where T : PageBase
    {
        if (!await SessionValideAsync())
            return;

        var page = services.GetRequiredService<T>();
        preparer?.Invoke(page);

        if (racine)
            _historique.Clear();
        else if (PageCourante is not null)
        {
            _historique.AddLast(PageCourante);
            if (_historique.Count > TailleHistorique)
                _historique.RemoveFirst();
        }

        PageCourante = page;
        OnPropertyChanged(nameof(PeutRevenir));
        logger.LogDebug("Écran ouvert : {Ecran}", typeof(T).Name);
        await page.ChargerAsync();
    }

    /// <summary>Revient à l'écran précédent et recharge ses données (elles ont pu changer).</summary>
    public async Task RevenirAsync()
    {
        if (_historique.Last is not { } precedent)
            return;
        if (!await SessionValideAsync())
            return;
        _historique.RemoveLast();
        PageCourante = precedent.Value;
        OnPropertyChanged(nameof(PeutRevenir));
        await precedent.Value.ChargerAsync();
    }

    /// <summary>Recharge l'écran courant.</summary>
    public Task ActualiserAsync() => PageCourante?.ChargerAsync() ?? Task.CompletedTask;

    public void Vider()
    {
        _historique.Clear();
        PageCourante = null;
    }

    private async Task<bool> SessionValideAsync()
    {
        try
        {
            return await session.VerifierAsync(metier);
        }
        catch (Exception ex)
        {
            // Base momentanément injoignable : on laisse naviguer, l'écran affichera l'erreur.
            logger.LogWarning(ex, "Vérification de la session impossible.");
            return true;
        }
    }
}
