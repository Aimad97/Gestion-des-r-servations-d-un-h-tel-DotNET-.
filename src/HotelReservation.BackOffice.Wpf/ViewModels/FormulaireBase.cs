using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Services.Exceptions;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>
/// Formulaire affiché dans une fenêtre modale (création ou modification). Les champs sont validés avec les
/// attributs DataAnnotations ([Required], [EmailAddress]...) : WPF entoure de rouge les champs en erreur.
/// </summary>
public abstract partial class FormulaireBase(Metier metier) : ObservableValidator
{
    protected Metier Metier { get; } = metier;

    public abstract string Titre { get; }

    public virtual string TexteBouton => "Enregistrer";

    /// <summary>Message affiché après l'enregistrement.</summary>
    public string? MessageSucces { get; protected set; }

    [ObservableProperty]
    private string? _erreurGlobale;

    [ObservableProperty]
    private bool _occupe;

    /// <summary>Demande à la fenêtre de se fermer (vrai = enregistré).</summary>
    public event Action<bool>? FermetureDemandee;

    /// <summary>Vérifications en plus des attributs (renvoie un message d'erreur ou null).</summary>
    protected virtual string? Verifier() => null;

    protected abstract Task EnregistrerAsync();

    [RelayCommand]
    private async Task Enregistrer()
    {
        ErreurGlobale = null;
        ValidateAllProperties();
        if (HasErrors)
        {
            ErreurGlobale = "Corrigez les champs signalés en rouge.";
            return;
        }
        if (Verifier() is { } erreur)
        {
            ErreurGlobale = erreur;
            return;
        }

        Occupe = true;
        try
        {
            await EnregistrerAsync();
            FermetureDemandee?.Invoke(true);
        }
        catch (RegleMetierException ex)
        {
            ErreurGlobale = ex.Message;
        }
        catch (EntiteIntrouvableException ex)
        {
            ErreurGlobale = ex.Message;
        }
        finally
        {
            Occupe = false;
        }
    }

    [RelayCommand]
    private void Annuler() => FermetureDemandee?.Invoke(false);
}
