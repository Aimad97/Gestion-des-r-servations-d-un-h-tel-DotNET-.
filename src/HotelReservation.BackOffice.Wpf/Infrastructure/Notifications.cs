using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace HotelReservation.BackOffice.Wpf.Infrastructure;

/// <summary>Bandeau de message en haut de la fenêtre (succès en vert, erreur en rouge), comme les messages TempData du web.</summary>
public partial class Notifications : ObservableObject
{
    private readonly DispatcherTimer _minuterie = new();

    [ObservableProperty] private string? _message;
    [ObservableProperty] private bool _estErreur;
    [ObservableProperty] private bool _visible;

    public Notifications()
    {
        _minuterie.Tick += (_, _) => Fermer();
    }

    public void Succes(string message) => Afficher(message, false, TimeSpan.FromSeconds(7));

    public void Erreur(string message) => Afficher(message, true, TimeSpan.FromSeconds(12));

    [RelayCommand]
    private void Fermer()
    {
        _minuterie.Stop();
        Visible = false;
    }

    private void Afficher(string message, bool erreur, TimeSpan duree)
    {
        Message = message;
        EstErreur = erreur;
        Visible = true;
        _minuterie.Stop();
        _minuterie.Interval = duree;
        _minuterie.Start();
    }
}
