using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Services.Exceptions;
using Microsoft.Extensions.Logging;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>
/// Base des écrans de la fenêtre principale (l'équivalent d'un contrôleur + sa vue dans la version web).
/// </summary>
public abstract partial class PageBase : ObservableObject
{
    protected PageBase(Contexte contexte)
    {
        Contexte = contexte;
        Logger = contexte.Journaux.CreateLogger(GetType());
    }

    protected Contexte Contexte { get; }
    protected ILogger Logger { get; }
    protected Metier Metier => Contexte.Metier;
    protected Navigation Navigation => Contexte.Navigation;
    protected Notifications Notifications => Contexte.Notifications;
    protected IDialogues Dialogues => Contexte.Dialogues;
    protected SessionUtilisateur Session => Contexte.Session;
    protected DateTime Aujourdhui => Contexte.Aujourdhui;

    /// <summary>Titre affiché en haut de l'écran.</summary>
    public abstract string Titre { get; }

    /// <summary>Rubrique du menu à mettre en surbrillance (un écran de détail renvoie la liste dont il dépend).</summary>
    public virtual Type Rubrique => GetType();

    public bool EstAdministrateur => Session.EstAdministrateur;

    [ObservableProperty]
    private bool _occupe;

    /// <summary>Charge (ou recharge) les données de l'écran.</summary>
    public virtual Task ChargerAsync() => Task.CompletedTask;

    [RelayCommand]
    private Task Revenir() => Navigation.RevenirAsync();

    [RelayCommand]
    private Task Actualiser() => ChargerAsync();

    /// <summary>
    /// Exécute une action en affichant les erreurs : règle métier violée ou élément introuvable = message rouge ;
    /// autre erreur = message générique et détail dans le fichier log. Renvoie vrai si l'action a réussi.
    /// </summary>
    protected async Task<bool> ExecuterAsync(Func<Task> action, string? messageSucces = null)
    {
        Occupe = true;
        try
        {
            await action();
            if (messageSucces is not null)
                Notifications.Succes(messageSucces);
            return true;
        }
        catch (RegleMetierException ex)
        {
            Notifications.Erreur(ex.Message);
        }
        catch (EntiteIntrouvableException ex)
        {
            Notifications.Erreur(ex.Message);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Erreur dans l'écran {Ecran}.", GetType().Name);
            Notifications.Erreur("Une erreur inattendue est survenue : " + ex.GetBaseException().Message + " (détails dans le fichier log).");
        }
        finally
        {
            Occupe = false;
        }
        return false;
    }

    /// <summary>Même chose que <see cref="ExecuterAsync"/>, pour les actions partagées entre deux écrans.</summary>
    internal Task<bool> ExecuterPublicAsync(Func<Task> action) => ExecuterAsync(action);

    /// <summary>Action réservée aux administrateurs (le bouton est déjà masqué pour les réceptionnistes).</summary>
    protected bool VerifierAdministrateur()
    {
        if (Session.EstAdministrateur)
            return true;
        Notifications.Erreur("Cette action est réservée aux administrateurs.");
        return false;
    }

    /// <summary>Génère un fichier (PDF ou Excel), demande où l'enregistrer puis l'ouvre.</summary>
    protected Task ExporterAsync(string nomFichier, Func<ServicesMetier, Task<byte[]>> generer)
    {
        var excel = nomFichier.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase);
        var chemin = Dialogues.ChoisirFichier(nomFichier, excel ? "Classeur Excel (*.xlsx)|*.xlsx" : "Document PDF (*.pdf)|*.pdf");
        if (chemin is null)
            return Task.CompletedTask;
        return ExecuterAsync(async () =>
        {
            var octets = await Metier.ExecuterAsync(generer);
            await System.IO.File.WriteAllBytesAsync(chemin, octets);
            Logger.LogInformation("{Utilisateur} a exporté {Fichier}.", Session.Email, System.IO.Path.GetFileName(chemin));
            Dialogues.OuvrirAvecWindows(chemin);
        }, $"Fichier enregistré : {chemin}");
    }
}
