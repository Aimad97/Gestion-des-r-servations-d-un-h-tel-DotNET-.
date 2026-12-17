using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Entities;
using HotelReservation.Services.Models;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>
/// Réception : retrouver une réservation en scannant son QR code (un lecteur de codes-barres « tape » le texte
/// dans le champ puis Entrée) ou en saisissant son numéro (« 42 » ou « RES-000042 »).
/// </summary>
public partial class ReceptionViewModel(Contexte contexte) : PageBase(contexte)
{
    public override string Titre => "Réception";

    [ObservableProperty] private string? _code;
    [ObservableProperty] private TableauDeBord? _tableau;

    /// <summary>Demande à la vue de remettre le curseur dans le champ (pour le scan suivant).</summary>
    public event Action? FocusDemande;

    public override Task ChargerAsync() => ExecuterAsync(async () =>
    {
        Tableau = await Metier.ExecuterAsync(s => s.TableauDeBord.ObtenirTableauDeBordAsync(1));
        FocusDemande?.Invoke();
    });

    [RelayCommand]
    private async Task Rechercher()
    {
        var code = Code?.Trim();
        if (string.IsNullOrEmpty(code))
            return;
        Reservation? trouvee = null;
        if (!await ExecuterAsync(async () => trouvee = await Metier.ExecuterAsync(s => s.Reservations.TrouverParCodeAsync(code))))
            return;
        if (trouvee is null)
        {
            Notifications.Erreur("Aucune réservation ne correspond à ce QR code ou à ce numéro.");
            FocusDemande?.Invoke();
            return;
        }
        Code = null;
        await Navigation.AllerAsync<ReservationDetailsViewModel>(p => p.Id = trouvee.Id);
    }

    [RelayCommand]
    private Task OuvrirReservation(Reservation? reservation)
        => reservation is null ? Task.CompletedTask : Navigation.AllerAsync<ReservationDetailsViewModel>(p => p.Id = reservation.Id);
}
