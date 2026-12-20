using System.Diagnostics;
using System.IO;
using System.Windows;
using HotelReservation.BackOffice.Wpf.ViewModels;
using HotelReservation.BackOffice.Wpf.Views;
using Microsoft.Win32;

namespace HotelReservation.BackOffice.Wpf.Infrastructure;

/// <summary>Fenêtres modales : confirmations, formulaires, choix du fichier d'export.</summary>
public interface IDialogues
{
    bool Confirmer(string message, string titre = "Confirmation");
    void Informer(string message, string titre = "Information");

    /// <summary>Ouvre un formulaire dans une fenêtre modale ; vrai si l'utilisateur a enregistré.</summary>
    bool Ouvrir(FormulaireBase formulaire);

    /// <summary>Demande où enregistrer un fichier ; null si l'utilisateur annule.</summary>
    string? ChoisirFichier(string nomParDefaut, string filtre);

    /// <summary>Demande quel fichier ouvrir (import) ; null si l'utilisateur annule.</summary>
    string? ChoisirFichierAOuvrir(string filtre);

    /// <summary>Ouvre un fichier ou un dossier avec l'application par défaut de Windows.</summary>
    void OuvrirAvecWindows(string chemin);
}

public class Dialogues : IDialogues
{
    private static Window? Proprietaire => Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? Application.Current?.MainWindow;

    public bool Confirmer(string message, string titre = "Confirmation")
        => Afficher(message, titre, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public void Informer(string message, string titre = "Information")
        => Afficher(message, titre, MessageBoxButton.OK, MessageBoxImage.Information);

    private static MessageBoxResult Afficher(string message, string titre, MessageBoxButton boutons, MessageBoxImage image)
        => Proprietaire is { } fenetre
            ? MessageBox.Show(fenetre, message, titre, boutons, image, MessageBoxResult.No)
            : MessageBox.Show(message, titre, boutons, image, MessageBoxResult.No);

    public bool Ouvrir(FormulaireBase formulaire)
    {
        var fenetre = new FenetreFormulaire { DataContext = formulaire, Owner = Proprietaire, Title = formulaire.Titre };
        void Fermer(bool resultat)
        {
            if (fenetre.IsVisible)
                fenetre.DialogResult = resultat;
        }
        formulaire.FermetureDemandee += Fermer;
        try
        {
            return fenetre.ShowDialog() == true;
        }
        finally
        {
            formulaire.FermetureDemandee -= Fermer;
        }
    }

    public string? ChoisirFichier(string nomParDefaut, string filtre)
    {
        var dialogue = new SaveFileDialog
        {
            FileName = nomParDefaut,
            Filter = filtre,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            AddExtension = true,
            OverwritePrompt = true,
        };
        return dialogue.ShowDialog(Proprietaire) == true ? dialogue.FileName : null;
    }

    public string? ChoisirFichierAOuvrir(string filtre)
    {
        var dialogue = new OpenFileDialog
        {
            Filter = filtre,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            CheckFileExists = true,
        };
        return dialogue.ShowDialog(Proprietaire) == true ? dialogue.FileName : null;
    }

    public void OuvrirAvecWindows(string chemin)
    {
        if (File.Exists(chemin) || Directory.Exists(chemin))
            Process.Start(new ProcessStartInfo(chemin) { UseShellExecute = true });
    }
}
