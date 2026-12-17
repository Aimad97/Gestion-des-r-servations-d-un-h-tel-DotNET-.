using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using HotelReservation.BackOffice.Wpf.Infrastructure;
using HotelReservation.Data.Entities;
using HotelReservation.Services.Implementations;

namespace HotelReservation.BackOffice.Wpf.ViewModels;

/// <summary>Changer les dates ou la chambre d'une réservation en attente ou confirmée.</summary>
public partial class ModifierReservationViewModel(Metier metier, Reservation reservation) : FormulaireBase(metier)
{
    public override string Titre => $"Modifier la réservation n°{reservation.Id}";

    public string Client => $"{reservation.Client.Prenom} {reservation.Client.Nom}";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Indiquez la date d'arrivée.")]
    private DateTime? _dateDebut = reservation.DateDebut;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Indiquez la date de départ.")]
    private DateTime? _dateFin = reservation.DateFin;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Choisissez une chambre.")]
    private int? _chambreId = reservation.ChambreId;

    public List<Option<int?>> Chambres { get; private set; } = [];

    /// <summary>Charge les chambres en service (et la chambre actuelle même si elle est hors service).</summary>
    public async Task<bool> PreparerAsync()
    {
        var chambres = await Metier.ExecuterAsync(s => s.Chambres.ListerChambresAsync());
        Chambres = chambres
            .Where(c => c.EstDisponible || c.Id == reservation.ChambreId)
            .Select(c => new Option<int?>($"{c.Numero} — {c.TypeChambre.Nom}, {Affichage.Prix(c.TypeChambre.PrixParNuit)} / nuit", c.Id))
            .ToList();
        return true;
    }

    protected override string? Verifier()
        => DateFin <= DateDebut ? "La date de départ doit être postérieure à la date d'arrivée." : null;

    protected override async Task EnregistrerAsync()
    {
        var dejaRembourse = CalculSejour.TotalRembourse(reservation);
        var modifiee = await Metier.ExecuterAsync(s => s.Reservations.ModifierReservationAsync(reservation.Id, DateDebut!.Value, DateFin!.Value, ChambreId));
        var aRembourser = CalculSejour.TotalRembourse(modifiee) - dejaRembourse;
        MessageSucces = $"Réservation n°{reservation.Id} modifiée."
                        + (aRembourser > 0 ? $" Le séjour coûte moins cher : {Affichage.Prix(aRembourser)} à rembourser au client." : string.Empty);
    }
}
